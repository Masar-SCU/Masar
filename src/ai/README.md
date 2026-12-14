# Masar AI Service

FastAPI serves 384-dimensional embeddings with a pinned CPU model. MiniLM is the default.
The image fetches the model at build time and runs a warm-up query on startup.

## Local Docker Compose

Run these commands from the repository root. Choose the services you need.

| Mode | Command |
|---|---|
| PostgreSQL, API and web | `docker compose up -d --build` |
| Add local AI to the full stack | `docker compose -f docker-compose.yml -f docker-compose.ai.yml up -d --build` |
| AI alone | `docker compose -f docker-compose.ai.yml up -d --build` |

Compose keeps port 8000 on the private bridge. Check readiness inside the container.

```bash
docker compose -f docker-compose.ai.yml exec ai python -c "from urllib.request import urlopen; print(urlopen('http://127.0.0.1:8000/ready').read().decode())"
```

Use `docker compose -f docker-compose.ai.yml stop ai` to stop only AI.
For a remote service, configure `AI_SERVICE_URL` and a matching `AI_SERVICE_KEY`
in the local environment and recreate the API container. The URL must be reachable
from that container. The Azure deployment uses the internal HTTPS hostname in
the same Container Apps environment and passes the key by secret reference.

## Run on the host

From `src/ai`, activate a Python 3.12 virtual environment and run the following.
The model directory lives inside the ignored virtual environment. Each model
revision needs its own directory.

```bash
python -m pip install -r requirements-dev.txt
python fetch_model.py minilm .venv/minilm
```

Set the environment variables in the same shell as Uvicorn. These examples
generate a temporary local key. Use the backend's configured key for integration.

**PowerShell**

```powershell
$env:MODEL_DIR = (Resolve-Path .venv/minilm).Path
$env:AI_SERVICE_KEY = python -c "import secrets; print(secrets.token_hex(32))"
```

**Bash**

```bash
export MODEL_DIR="$PWD/.venv/minilm"
export AI_SERVICE_KEY="$(python -c 'import secrets; print(secrets.token_hex(32))')"
```

```bash
python -m uvicorn app.main:app --host 127.0.0.1 --port 8000
```

## Verify the service

- `GET /health` checks that the process responds.
- `GET /ready` returns HTTP 200 with the model and version after warm-up
  when the service key is configured. A missing key returns HTTP 503.
- Other routes, including `/docs`, require the `X-Masar-Service-Key` header.
  `POST /embed` accepts `{"texts":["SQL","Python"]}` and returns ordered unit-length
  vectors, model and version. Send 1–16 nonblank texts of up to 4096 characters
  each. The tokenizer keeps up to 256 tokens per text. Split larger inputs into
  batches of at most 16 texts to stay within the request limit. The limit reflects
  the [five-second timeout](../../docs/06-ai-engines.md) on a warm 0.25 CPU replica.
  Cold starts and concurrent requests can still exceed that timeout.

From `src/ai`, run `python -m pytest` for API and model preparation tests.

## Compare CPU images

From the repository root, build each image and run the benchmark separately.
The script creates a temporary container with a loopback-only port, 0.25 CPU,
512 MiB of memory and a random key. Each run reports time to readiness,
median and p95 request latency, peak process RSS and peak container memory.
Container memory measurement uses cgroup v2.

```bash
docker build -t masar-ai:minilm ./src/ai
docker build --build-arg EMBEDDER=qwen-int8 -t masar-ai:qwen ./src/ai
python scripts/benchmark-embedder.py masar-ai:minilm
python scripts/benchmark-embedder.py masar-ai:minilm --memory 1g --cpus 0.5
python scripts/benchmark-embedder.py masar-ai:qwen --memory 1g --cpus 0.5
```

The first measurement checks the current deployment budget. In a local Docker
run, Qwen INT8 exceeded the 512 MiB limit during startup. The last two commands
use the same larger limits for comparison. MiniLM remains the deployment default.

Use the same `--labels path/to/labels.json` for both images to measure
[condition B of RQ1](../../docs/09-evaluation.md#rq1). Supply synthetic profiles
with a relevance grade from 0 to 5 for each career. Higher grades indicate a
better match. This small example exercises the file format.

```json
{
  "careers": {"api": "Backend development", "web": "Frontend development", "data": "Data science"},
  "profiles": [
    {"text": "SQL and ASP.NET Core", "relevance": {"api": 5, "web": 1, "data": 2}}
  ]
}
```

Use the team's expert-labelled dataset for model selection and keep the
resource limits identical across runs. Record the model and version with
each set of embeddings. Regenerate the stored vectors when either changes.
