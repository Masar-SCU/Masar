"""Fetch only the pinned artifacts used by this image. Never runs at startup."""

import sys
from pathlib import Path
from tempfile import TemporaryDirectory
from urllib.request import urlretrieve

from app.models import MODELS


def fetch_model(name: str, root: Path) -> None:
    model = MODELS[name]
    root.parent.mkdir(parents=True, exist_ok=True)
    if all(
        (root / file).is_file()
        for file in ("name", "revision", "model.onnx", "tokenizer.json")
    ):
        current = (root / "name").read_text(encoding="utf-8").strip()
        revision = (root / "revision").read_text(encoding="utf-8").strip()
        if current == name and revision == model.revision:
            return
    if root.exists() and any(root.iterdir()):
        raise SystemExit(
            "Select a new, empty model directory to avoid mixing versions."
        )
    with TemporaryDirectory(dir=root.parent) as directory:
        # The image runs as a non-root user. Only the temporary parent is private.
        stage = Path(directory) / "model"
        stage.mkdir(mode=0o755)
        for remote, local in [
            (model.graph, "model.onnx"),
            ("tokenizer.json", "tokenizer.json"),
        ]:
            url = f"https://huggingface.co/{model.repository}/resolve/{model.revision}/{remote}"
            urlretrieve(url, stage / local)
        (stage / "name").write_text(name, encoding="utf-8")
        (stage / "revision").write_text(model.revision, encoding="utf-8")
        if root.exists():
            root.rmdir()
        stage.rename(root)


if __name__ == "__main__":
    fetch_model(sys.argv[1], Path(sys.argv[2]))
