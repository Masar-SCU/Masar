from types import SimpleNamespace
from unittest.mock import Mock

import numpy as np
from app import embedding


def test_qwen_starts_with_empty_history_and_normalizes_after_truncation(
    tmp_path, monkeypatch
):
    (tmp_path / "name").write_text("qwen-int8", encoding="utf-8")
    tokenizer = Mock()
    tokenizer.encode.return_value.ids = [1, 2]
    monkeypatch.setattr(embedding, "Tokenizer", Mock(from_file=lambda path: tokenizer))

    session = Mock()
    inputs = ["input_ids", "attention_mask", "position_ids"]
    cache = [
        f"past_key_values.{i}.{kind}" for i in range(28) for kind in ("key", "value")
    ]
    session.get_inputs.return_value = [
        SimpleNamespace(name=name) for name in inputs
    ] + [SimpleNamespace(name=name, shape=["batch", 8, "past", 128]) for name in cache]
    session.get_outputs.return_value = [SimpleNamespace(name="last_hidden_state")]
    hidden = np.zeros((1, 2, 1024), dtype=np.float32)
    hidden[0, -1, [0, 1, 384]] = [3, 4, 100]
    session.run.return_value = [hidden]
    monkeypatch.setattr(embedding.ort, "InferenceSession", Mock(return_value=session))

    encoder = embedding.Embedder(tmp_path)
    vector = encoder.encode("SQL")
    outputs, tensors = session.run.call_args.args
    assert outputs == ["last_hidden_state"]
    assert all(tensors[key].shape == (1, 8, 0, 128) for key in cache)
    assert tensors["position_ids"].tolist() == [[0, 1]]
    np.testing.assert_allclose(vector, [0.6, 0.8] + [0.0] * 382)
