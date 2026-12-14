from pathlib import Path

import fetch_model
import pytest
from app.models import MODELS


def test_interrupted_download_can_be_retried(tmp_path, monkeypatch):
    root = tmp_path / "minilm"
    files = []

    def download(url, target):
        files.append(url)
        if len(files) == 2:
            raise OSError("interrupted")
        Path(target).write_text("fixture", encoding="utf-8")

    monkeypatch.setattr(fetch_model, "urlretrieve", download)
    with pytest.raises(OSError, match="interrupted"):
        fetch_model.fetch_model("minilm", root)
    assert not root.exists()

    fetch_model.fetch_model("minilm", root)
    assert (root / "name").read_text() == "minilm"
    assert (root / "revision").read_text() == MODELS["minilm"].revision
    fetch_model.fetch_model("minilm", root)
    assert len(files) == 4
    with pytest.raises(SystemExit, match="mixing versions"):
        fetch_model.fetch_model("qwen-int8", root)
    assert (root / "name").read_text() == "minilm"
