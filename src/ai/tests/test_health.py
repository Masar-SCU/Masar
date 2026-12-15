from types import SimpleNamespace

from app.main import app
from fastapi.testclient import TestClient

client = TestClient(app)


def test_probes_and_model_readiness(monkeypatch):
    monkeypatch.setenv("AI_SERVICE_KEY", "test-key")
    assert client.get("/health").json() == {"status": "ok"}
    assert client.get("/ready").status_code == 503
    monkeypatch.setattr(
        app.state, "encoder", SimpleNamespace(model="test", version="v1"), raising=False
    )
    assert client.get("/ready").json() == {
        "status": "ready",
        "model": "test",
        "version": "v1",
    }


def test_service_key_is_required_on_all_non_probe_routes(monkeypatch):
    monkeypatch.setattr(
        app.state, "encoder", SimpleNamespace(model="test", version="v1"), raising=False
    )
    monkeypatch.delenv("AI_SERVICE_KEY", raising=False)
    assert client.get("/health").status_code == 200
    assert client.get("/ready").status_code == 503
    assert client.post("/embed").status_code == 503
    monkeypatch.setenv("AI_SERVICE_KEY", "  ")
    assert client.get("/ready").status_code == 503
    assert client.post("/embed").status_code == 503
    monkeypatch.setenv("AI_SERVICE_KEY", "test-key")
    assert client.post("/embed").status_code == 401
    assert client.get("/docs").status_code == 401
    assert (
        client.post("/embed", headers={"X-Masar-Service-Key": "wrong"}).status_code
        == 401
    )


def test_embed_returns_503_before_model_is_ready(monkeypatch):
    monkeypatch.setenv("AI_SERVICE_KEY", "test-key")
    monkeypatch.delattr(app.state, "encoder", raising=False)

    response = client.post(
        "/embed", json={"texts": ["SQL"]}, headers={"X-Masar-Service-Key": "test-key"}
    )

    assert response.status_code == 503
    assert response.json() == {"detail": "Model not ready"}


def test_authorized_embedding_contract(monkeypatch):
    monkeypatch.setenv("AI_SERVICE_KEY", "test-key")
    encoder = SimpleNamespace(
        model="model", version="v1", encode=lambda text: [1.0] * 384
    )
    monkeypatch.setattr(app.state, "encoder", encoder, raising=False)
    headers = {"X-Masar-Service-Key": "test-key"}
    response = client.post("/embed", json={"texts": ["A", "B"]}, headers=headers)
    assert response.status_code == 200
    assert response.json() == {
        "model": "model",
        "version": "v1",
        "vectors": [[1.0] * 384] * 2,
    }
    largest = client.post("/embed", json={"texts": ["x" * 4096] * 16}, headers=headers)
    assert largest.status_code == 200
    assert len(largest.json()["vectors"]) == 16
    for texts in ([], ["  "], ["x"] * 17, ["x" * 4097]):
        assert (
            client.post("/embed", json={"texts": texts}, headers=headers).status_code
            == 422
        )
