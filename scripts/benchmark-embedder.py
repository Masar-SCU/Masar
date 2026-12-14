"""Measure one prebuilt CPU image in a fresh, loopback-only Docker container."""

import argparse
import json
import math
import os
import secrets
import statistics
import subprocess
import time
from pathlib import Path
from urllib.error import URLError
from urllib.request import Request, urlopen


def docker(*args, **kwargs):
    return subprocess.check_output(["docker", *args], text=True, **kwargs).strip()


def discounted_gain(scores):
    return sum(
        (2**grade - 1) / math.log2(rank + 2) for rank, grade in enumerate(scores[:3])
    )


def load_labels(path):
    data = json.loads(path.read_text(encoding="utf-8"))
    if not isinstance(data, dict):
        raise TypeError("Expected a JSON object with careers and profiles")
    careers = data.get("careers")
    profiles = data.get("profiles")
    if not isinstance(careers, dict) or len(careers) < 3:
        raise ValueError("Provide at least three careers keyed by ID")
    if any(
        not key.strip() or not isinstance(text, str) or not text.strip()
        for key, text in careers.items()
    ):
        raise ValueError("Each career needs an ID and descriptive text")
    if not isinstance(profiles, list) or not profiles:
        raise ValueError("Provide at least one labelled profile")
    for index, profile in enumerate(profiles):
        if (
            not isinstance(profile, dict)
            or not isinstance(profile.get("text"), str)
            or not profile["text"].strip()
        ):
            raise ValueError(f"profiles[{index}] needs nonempty text")
        grades = profile.get("relevance")
        if (
            not isinstance(grades, dict)
            or grades.keys() != careers.keys()
            or any(type(g) != int or not 0 <= g <= 5 for g in grades.values())
        ):
            raise ValueError(
                f"profiles[{index}] needs a relevance grade (0-5) for every career"
            )
        if not any(grades.values()):
            raise ValueError(f"profiles[{index}] needs at least one relevant career")
    return data


def evaluate(dataset, encode, is_qwen):
    careers = dataset["careers"]
    profiles = dataset["profiles"]
    corpus = {key: encode(text) for key, text in careers.items()}
    scores = []
    for profile in profiles:
        grades = profile["relevance"]
        ideal = discounted_gain(sorted(grades.values(), reverse=True))
        query = profile["text"]
        if is_qwen:
            query = (
                "Instruct: Given a student's skills, retrieve relevant career paths.\nQuery: "
                + query
            )
        vector = encode(query)
        ordered = sorted(
            corpus,
            key=lambda key: (
                -math.fsum(x * y for x, y in zip(vector, corpus[key], strict=True)),
                key,
            ),
        )
        scores.append(discounted_gain([grades[key] for key in ordered]) / ideal)
    return {
        "condition": "B (embedding only)",
        "profiles": len(scores),
        "ndcg_at_3": statistics.mean(scores),
    }


def measure(args, report):
    dataset = load_labels(args.labels) if args.labels else None
    shared_key = secrets.token_hex(24)
    # Environment forwarding keeps the generated key out of the process arguments.
    container = docker(
        "create",
        "--cpus",
        str(args.cpus),
        "--memory",
        args.memory,
        "--memory-swap",
        args.memory,
        "--publish",
        "127.0.0.1::8000",
        "--env",
        "AI_SERVICE_KEY",
        args.image,
        env={**os.environ, "AI_SERVICE_KEY": shared_key},
    )
    try:
        started = time.perf_counter()
        docker("start", container)
        port = docker("port", container, "8000/tcp").rsplit(":", 1)[1]
        base = f"http://127.0.0.1:{port}"

        def call(path, payload=None):
            headers = {
                "Content-Type": "application/json",
                "X-Masar-Service-Key": shared_key,
            }
            data = None if payload is None else json.dumps(payload).encode()
            with urlopen(
                Request(base + path, data=data, headers=headers), timeout=10
            ) as response:
                return json.load(response)

        while True:
            try:
                ready = call("/ready")
                if ready["status"] == "ready":
                    break
            except (URLError, OSError):
                pass
            state = json.loads(
                docker("inspect", "--format", "{{json .State}}", container)
            )
            if not state["Running"]:
                raise RuntimeError(
                    f"Container exited {state['ExitCode']}, OOMKilled={state['OOMKilled']}"
                )
            if time.perf_counter() - started > 180:
                raise TimeoutError("Readiness deadline exceeded")
            time.sleep(0.1)

        report.update(ready)
        report["cold_to_ready_s"] = round(time.perf_counter() - started, 3)

        def encode(text):
            body = call("/embed", {"texts": [text]})
            if (
                body.get("model") != ready["model"]
                or body.get("version") != ready["version"]
            ):
                raise ValueError("Embedding model or version differs from /ready")
            (vector,) = body["vectors"]
            if len(vector) != 384 or not math.isclose(
                math.hypot(*vector), 1, abs_tol=1e-4
            ):
                raise ValueError("Expected a normalized 384-dimensional vector")
            return vector

        timings = []
        for _ in range(args.queries):
            begin = time.perf_counter()
            encode("Python, SQL, statistics and data analysis")
            timings.append(1000 * (time.perf_counter() - begin))
        report["query_count"] = len(timings)
        report["query_median_ms"] = round(statistics.median(timings), 1)
        report["query_p95_ms"] = round(
            sorted(timings)[math.ceil(len(timings) * 0.95) - 1], 1
        )
        if dataset:
            report.update(evaluate(dataset, encode, "qwen" in ready["model"].lower()))
        status = docker("exec", container, "cat", "/proc/1/status")
        hwm = next(line for line in status.splitlines() if line.startswith("VmHWM:"))
        report["process_peak_rss_mib"] = round(int(hwm.split()[1]) / 1024, 1)
        peak = docker("exec", container, "cat", "/sys/fs/cgroup/memory.peak")
        report["container_peak_mib"] = round(int(peak) / 1024**2, 1)
    finally:
        docker("rm", "-f", container)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("image")
    parser.add_argument("--cpus", type=float, default=0.25)
    parser.add_argument("--memory", default="512m")
    parser.add_argument("--queries", type=int, default=20)
    parser.add_argument("--labels", type=Path)
    args = parser.parse_args()
    if args.queries < 1 or not math.isfinite(args.cpus) or args.cpus <= 0:
        parser.error("--queries and --cpus must be positive")
    report = {"image": args.image, "cpus": args.cpus, "memory": args.memory}
    try:
        measure(args, report)
    except (
        RuntimeError,
        OSError,
        ValueError,
        TypeError,
        subprocess.CalledProcessError,
    ) as exc:
        report.update(status="failed", error=str(exc))
    print(json.dumps(report, indent=2))
    raise SystemExit(int(report.get("status") != "ready"))
