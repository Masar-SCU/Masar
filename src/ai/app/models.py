"""Immutable CPU artifacts used both by Docker builds and the service."""

from dataclasses import dataclass


@dataclass(frozen=True)
class Model:
    repository: str
    revision: str
    graph: str


MODELS = {
    "minilm": Model(
        "sentence-transformers/all-MiniLM-L6-v2",
        "1110a243fdf4706b3f48f1d95db1a4f5529b4d41",
        "onnx/model.onnx",
    ),
    "qwen-int8": Model(
        "onnx-community/Qwen3-Embedding-0.6B-ONNX",
        "c25a394dd583836952667c12f008335071b3f43d",
        "onnx/model_int8.onnx",
    ),
}
