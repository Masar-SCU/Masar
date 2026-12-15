import os
import secrets
from contextlib import asynccontextmanager
from pathlib import Path
from threading import Lock
from typing import Annotated

from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse
from pydantic import BaseModel, Field, StringConstraints


@asynccontextmanager
async def lifespan(app: FastAPI):
    from .embedding import Embedder

    app.state.encoder = Embedder(Path(os.environ.get("MODEL_DIR", "/opt/model")))
    yield


app = FastAPI(title="Masar AI Service", version="0.2.0", lifespan=lifespan)
inference_lock = Lock()
Text = Annotated[
    str, StringConstraints(strip_whitespace=True, min_length=1, max_length=4096)
]


class EmbedRequest(BaseModel):
    texts: list[Text] = Field(
        min_length=1, max_length=16, description="Texts to encode in input order"
    )


def service_key() -> str | None:
    value = os.environ.get("AI_SERVICE_KEY", "")
    return value if value.strip() else None


@app.middleware("http")
async def authenticate(request: Request, call_next):
    if request.method == "GET" and request.url.path in {"/health", "/ready"}:
        return await call_next(request)
    expected = service_key()
    supplied = request.headers.get("X-Masar-Service-Key", "")
    if expected is None:
        return JSONResponse({"detail": "Service key unavailable"}, status_code=503)
    if not secrets.compare_digest(supplied.encode(), expected.encode()):
        return JSONResponse({"detail": "Unauthorized"}, status_code=401)
    return await call_next(request)


@app.get("/health")
def health_check():
    return {"status": "ok"}


@app.get("/ready")
def readiness(request: Request):
    encoder = getattr(request.app.state, "encoder", None)
    if encoder is None or service_key() is None:
        return JSONResponse(
            {"status": "loading", "model": None, "version": None}, status_code=503
        )
    return {"status": "ready", "model": encoder.model, "version": encoder.version}


@app.post("/embed")
def embed(payload: EmbedRequest, request: Request):
    encoder = getattr(request.app.state, "encoder", None)
    if encoder is None:
        return JSONResponse({"detail": "Model not ready"}, status_code=503)

    with inference_lock:
        vectors = [encoder.encode(text) for text in payload.texts]
    return {"vectors": vectors, "model": encoder.model, "version": encoder.version}
