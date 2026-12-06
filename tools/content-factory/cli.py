"""Validate offline authoring files and build Masar's public lesson bundles."""

import argparse
import hashlib
import json
import re
import sys
from collections import defaultdict
from heapq import heapify, heappop, heappush
from html import unescape
from pathlib import Path
from tempfile import TemporaryDirectory

import yaml
from jsonschema import Draft202012Validator
from jsonschema.exceptions import best_match

TOOL_DIR = Path(__file__).resolve().parent
REPO_ROOT = TOOL_DIR.parents[1]
DATA_SUFFIXES = {".json", ".yaml", ".yml"}
WEB_URL = re.compile(r"""https?://[^\s<>"'`]*""", re.IGNORECASE)


class ContentError(ValueError):
    """Invalid authoring data."""


def unique_mapping(pairs):
    mapping = {}
    for key, value in pairs:
        if not isinstance(key, str) or key in mapping:
            raise ContentError(f"duplicate or non-string key {key!r}")
        mapping[key] = value
    return mapping


class AuthoringLoader(yaml.SafeLoader):
    def compose_node(self, parent, index):
        if self.check_event(yaml.AliasEvent):
            raise ContentError("YAML aliases are not supported")
        return super().compose_node(parent, index)

    def construct_mapping(self, node, deep=False):
        return unique_mapping(self.construct_pairs(node, deep=deep))


def read_data(path):
    try:
        source = path.read_text(encoding="utf-8")
        if path.suffix == ".json":
            return json.loads(source, object_pairs_hook=unique_mapping)
        return yaml.load(source, Loader=AuthoringLoader)
    except (OSError, UnicodeError, ValueError, yaml.YAMLError) as error:
        raise ContentError(f"{path}: {error}") from error


def schema_validator(name):
    schema = read_data(TOOL_DIR / "schemas" / name)
    Draft202012Validator.check_schema(schema)
    return Draft202012Validator(schema)


def checked_data(path, validator):
    data = read_data(path)
    error = best_match(validator.iter_errors(data))
    if error is not None:
        raise ContentError(f"{path} {error.json_path}: {error.message}")
    return data


def validate_urls(value, allowed, location):
    if isinstance(value, str):
        for match in WEB_URL.finditer(unescape(value)):
            url = match.group()
            if url not in allowed and url.rstrip(").,;!") not in allowed:
                raise ContentError(f"{location}: URL is not allowlisted: {url}")
    elif isinstance(value, dict):
        for key, child in value.items():
            validate_urls(child, allowed, f"{location}.{key}")
    elif isinstance(value, list):
        for index, child in enumerate(value):
            validate_urls(child, allowed, f"{location}[{index}]")


def topological_order(graph, label):
    """Kahn's algorithm, preserving authored order among available nodes."""
    position = {node: index for index, node in enumerate(graph)}
    indegree = {node: len(prerequisites) for node, prerequisites in graph.items()}
    dependents = defaultdict(list)
    for node, prerequisites in graph.items():
        for prerequisite in prerequisites:
            if prerequisite not in graph:
                raise ContentError(f"{label} {node}: unknown prerequisite {prerequisite}")
            dependents[prerequisite].append(node)

    ready = [position[node] for node, degree in indegree.items() if degree == 0]
    heapify(ready)
    nodes = list(graph)
    ordered = []
    while ready:
        node = nodes[heappop(ready)]
        ordered.append(node)
        for dependent in dependents[node]:
            indegree[dependent] -= 1
            if indegree[dependent] == 0:
                heappush(ready, position[dependent])

    if len(ordered) != len(graph):
        blocked = ", ".join(node for node, degree in indegree.items() if degree)
        raise ContentError(f"{label} prerequisite cycle; blocked nodes: {blocked}")
    return ordered


def validate_answer(exercise, path):
    answer = exercise["answerKey"]
    match exercise["type"]:
        case "multiple_choice" | "predict_output":
            valid = answer < len(exercise["options"])
        case "multi_select":
            valid = max(answer) < len(exercise["options"])
        case "fill_blank_tokens":
            if exercise["codeTemplate"].count("___") != len(answer):
                raise ContentError(
                    f"{path}: exercise {exercise['exerciseId']} needs one answerKey index "
                    "per ___ blank in codeTemplate"
                )
            valid = max(answer) < len(exercise["tokens"])
        case "true_false_code":
            valid = True
        case "reorder_tokens":
            token_ids = [token["tokenId"] for token in exercise["tokens"]]
            if len(set(token_ids)) != len(token_ids):
                raise ContentError(f"{path}: duplicate tokenId in exercise {exercise['exerciseId']}")
            valid = set(answer) == set(token_ids)
        case "spot_defect":
            valid = answer <= len(exercise["codeLines"])
        case "match_pairs":
            left_ids = {item["leftId"] for item in exercise["leftItems"]}
            right_ids = {item["rightId"] for item in exercise["rightItems"]}
            answer_left = {pair["leftId"] for pair in answer}
            answer_right = {pair["rightId"] for pair in answer}
            valid = (
                len(left_ids) == len(exercise["leftItems"])
                and len(right_ids) == len(exercise["rightItems"])
                and len(answer_left) == len(answer_right) == len(answer)
                and answer_left == left_ids
                and answer_right <= right_ids
            )
    if not valid:
        raise ContentError(f"{path}: invalid answerKey for exercise {exercise['exerciseId']}")


def remember_id(seen, value, description):
    if value in seen:
        raise ContentError(f"duplicate {description}: {value}")
    seen.add(value)


def load_catalogue(content_dir):
    unit_schema = schema_validator("unit.outline.schema.json")
    atom_schema = schema_validator("atom.draft.schema.json")
    allowed = set(read_data(TOOL_DIR / "official-urls.json"))
    units, atoms = {}, {}
    unit_ids, atom_ids, exercise_ids = set(), set(), set()

    for folder in sorted(path for path in content_dir.iterdir() if path.is_dir()):
        outlines = sorted(
            path for path in folder.glob("unit.outline.*") if path.suffix in DATA_SUFFIXES
        )
        if len(outlines) != 1:
            raise ContentError(f"{folder}: expected exactly one unit.outline JSON or YAML file")
        unit_path = outlines[0]
        unit = checked_data(unit_path, unit_schema)
        slug = unit["slug"]
        if folder.name != slug:
            raise ContentError(f"{unit_path}: directory name must match unit slug {slug}")
        remember_id(unit_ids, unit["unitId"], "unit ID")
        validate_urls(unit, allowed, unit_path)
        units[slug] = unit

        objectives = {}
        for entry in unit["objectives"]:
            atom_slug = entry["atomSlug"]
            if atom_slug in objectives:
                raise ContentError(f"{unit_path}: duplicate objective for {atom_slug}")
            objectives[atom_slug] = entry["objective"]

        drafts = {}
        for path in sorted((folder / "atoms").glob("*")):
            if not path.is_file() or path.suffix not in DATA_SUFFIXES:
                continue
            atom = checked_data(path, atom_schema)
            atom_slug = atom["slug"]
            if atom_slug not in objectives:
                raise ContentError(f"{path}: no outline objective for {atom_slug}")
            if atom_slug in drafts or atom_slug in atoms:
                raise ContentError(f"{path}: duplicate atom slug {atom_slug}")
            remember_id(atom_ids, atom["atomId"], "atom ID")
            validate_urls(atom, allowed, path)
            for exercise in atom["exercises"]:
                remember_id(exercise_ids, exercise["exerciseId"], "exercise ID")
                validate_answer(exercise, path)
            drafts[atom_slug] = atom

        for atom_slug, objective in objectives.items():
            if atom_slug in drafts:
                atoms[atom_slug] = (slug, objective, drafts[atom_slug])

    if not units:
        raise ContentError(f"{content_dir}: no unit outline directories found")

    unit_order = topological_order(
        {slug: unit["prerequisites"] for slug, unit in units.items()}, "unit"
    )
    atom_order = topological_order(
        {slug: atom["prerequisites"] for slug, (_, _, atom) in atoms.items()}, "atom"
    )
    for atom_slug in atom_order:
        _, _, atom = atoms[atom_slug]
        if atom["status"] != "approved":
            continue
        for prerequisite in atom["prerequisites"]:
            if atoms[prerequisite][2]["status"] != "approved":
                raise ContentError(f"{atom_slug}: prerequisite {prerequisite} is not approved")
    return [units[slug] for slug in unit_order], [atoms[slug] for slug in atom_order]


def build_bundles(units, atoms, output_dir):
    approved = defaultdict(list)
    for unit_slug, objective, atom in atoms:
        if atom["status"] == "approved":
            approved[unit_slug].append({
                "atomId": atom["atomId"],
                "slug": atom["slug"],
                "title": atom["title"],
                "objective": objective,
                "estimatedMinutes": atom["estimatedMinutes"],
                "contentMd": atom["contentMd"],
                "exercises": atom["exercises"],
            })

    manifests = {unit["version"]: {} for unit in units}
    for unit in units:
        slug = unit["slug"]
        if slug not in approved:
            continue
        version = int(unit["version"])
        bundle = {
            "unitId": unit["unitId"],
            "version": version,
            "title": unit["title"],
            "guidebook": unit["guidebook"],
            "atoms": approved[slug],
        }
        payload = json.dumps(bundle, ensure_ascii=False, sort_keys=True, separators=(",", ":"))
        data = (payload + "\n").encode("utf-8")
        digest = hashlib.sha256(data).hexdigest()[:8]
        relative_path = Path(f"v{version}") / "units" / f"{slug}.{digest}.json"
        destination = output_dir / relative_path
        destination.parent.mkdir(parents=True, exist_ok=True)
        if destination.is_file():
            if destination.read_bytes() != data:
                raise ContentError(f"{destination}: hash collision; increase the content version")
        else:
            with TemporaryDirectory(dir=destination.parent) as temporary:
                temp_path = Path(temporary) / destination.name
                temp_path.write_bytes(data)
                temp_path.replace(destination)
        url = f"/content/{relative_path.as_posix()}"
        manifests[version][slug] = url
        print(url)

    # Publish each index only after every referenced bundle exists.
    for version, entries in manifests.items():
        directory = output_dir / f"v{version}"
        directory.mkdir(parents=True, exist_ok=True)
        with TemporaryDirectory(dir=directory) as temporary:
            manifest = Path(temporary) / "manifest.json"
            manifest.write_text(
                json.dumps(entries, sort_keys=True, indent=2) + "\n", encoding="utf-8", newline="\n"
            )
            manifest.replace(directory / manifest.name)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=["validate", "build"])
    parser.add_argument("--content-dir", type=Path, default=REPO_ROOT / "content")
    parser.add_argument(
        "--output-dir", type=Path, default=REPO_ROOT / "src/frontend/public/content"
    )
    args = parser.parse_args()

    try:
        units, atoms = load_catalogue(args.content_dir)
        if args.command == "build":
            build_bundles(units, atoms, args.output_dir)
        else:
            print(f"Validated {len(units)} unit(s) and {len(atoms)} atom draft(s).")
    except (ContentError, OSError, UnicodeError) as error:
        print(error, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
