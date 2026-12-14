from pathlib import Path

import numpy as np
import onnxruntime as ort
from tokenizers import Tokenizer

from .models import MODELS


class Embedder:
    def __init__(self, root: Path):
        self.name = (root / "name").read_text(encoding="utf-8").strip()
        model = MODELS[self.name]
        # Earlier images stored only the name. Their revisions are the original pinned ones.
        revision = root / "revision"
        if (
            revision.exists()
            and revision.read_text(encoding="utf-8").strip() != model.revision
        ):
            raise ValueError(
                "Model revision changed. Fetch the model into a new directory."
            )
        self.model = model.repository
        self.version = f"{model.revision}:{Path(model.graph).stem}:384"
        self.tokenizer = Tokenizer.from_file(str(root / "tokenizer.json"))
        self.tokenizer.enable_truncation(max_length=256)
        self.tokenizer.no_padding()
        options = ort.SessionOptions()
        options.intra_op_num_threads = 1
        options.inter_op_num_threads = 1
        self.session = ort.InferenceSession(
            str(root / "model.onnx"), options, providers=["CPUExecutionProvider"]
        )
        inputs = self.session.get_inputs()
        # Each embedding starts a fresh sequence. Qwen's ONNX decoder takes
        # one empty key and value per layer, shaped [batch, heads, past, width].
        self.empty_cache = {
            item.name: np.empty((1, item.shape[1], 0, item.shape[3]), dtype=np.float32)
            for item in inputs
            if item.name.startswith("past_key_values.")
        }
        self.inputs = [
            item.name for item in inputs if item.name not in self.empty_cache
        ]
        self.output = self.session.get_outputs()[0].name
        # Exercise tokenization, pooling and inference before advertising readiness.
        self.encode("software engineering")

    def encode(self, text: str) -> list[float]:
        ids = self.tokenizer.encode(text).ids
        input_ids = np.asarray([ids], dtype=np.int64)
        tensors = {
            "input_ids": input_ids,
            "attention_mask": np.ones_like(input_ids),
            "token_type_ids": np.zeros_like(input_ids),
            "position_ids": np.arange(len(ids), dtype=np.int64)[None, :],
        }
        inputs = {name: tensors[name] for name in self.inputs}
        hidden = self.session.run([self.output], inputs | self.empty_cache)[0]
        # Each call has one unpadded sequence. MiniLM uses mean pooling.
        # Qwen uses the last token and supports truncation before L2 normalization.
        pooled = hidden[0].mean(axis=0) if self.name == "minilm" else hidden[0, -1]
        vector = pooled[:384]
        norm = np.linalg.norm(vector)
        if vector.shape != (384,) or not np.isfinite(norm) or norm == 0:
            raise ValueError("Invalid embedding output")
        return (vector / norm).tolist()
