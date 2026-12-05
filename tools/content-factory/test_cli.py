import hashlib
import json
import re
import shutil

import cli
import pytest

PILOT_DIR = cli.REPO_ROOT / "content"
FIRST_ATOM = "sql-fundamentals/atoms/sql-select-where.json"


@pytest.fixture
def catalogue(tmp_path):
    return shutil.copytree(PILOT_DIR, tmp_path / "content")


def edit_first_atom(catalogue, **fields):
    path = catalogue / FIRST_ATOM
    data = json.loads(path.read_text(encoding="utf-8"))
    path.write_text(json.dumps({**data, **fields}), encoding="utf-8")


def test_pilot_formats_and_types():
    units, atoms = cli.load_catalogue(PILOT_DIR)
    assert [unit["slug"] for unit in units] == ["sql-fundamentals"]
    assert {
        exercise["type"] for _, _, atom in atoms for exercise in atom["exercises"]
    } == {
        "multiple_choice", "fill_blank_tokens", "true_false_code", "reorder_tokens",
        "match_pairs", "predict_output", "spot_defect", "multi_select",
    }


@pytest.mark.parametrize(
    ("field", "value"),
    [
        ("title", "T" * 61),
        ("summary", " ".join(["word"] * 151)),
        ("key_concepts", ["Only one concept"]),
        ("key_concepts", ["one", "two", "three", "four", "five"]),
        ("exercises", []),
    ],
)
def test_atom_schema_rejects_out_of_bounds_fields(catalogue, field, value):
    edit_first_atom(catalogue, **{field: value})
    with pytest.raises(cli.ContentError, match=re.escape(f"$.{field}")):
        cli.load_catalogue(catalogue)


def test_accepts_maximum_title_and_summary(catalogue):
    edit_first_atom(catalogue, title="T" * 60, summary="\n".join(["word"] * 150))
    cli.load_catalogue(catalogue)


@pytest.mark.parametrize(
    ("problem", "message"),
    [
        ({"type": "mcq"}, "is not one of"),
        ({"answerKey": 3}, "invalid answerKey"),
        ({"options": ["Valid", "https://example.org/unverified"]}, "URL is not allowlisted"),
        ({"purpose": "checkpoint"}, "Additional properties"),
    ],
)
def test_exercise_validation(catalogue, problem, message):
    atom = cli.read_data(catalogue / FIRST_ATOM)
    atom["exercises"][0].update(problem)
    edit_first_atom(catalogue, exercises=atom["exercises"])
    with pytest.raises(cli.ContentError, match=message):
        cli.load_catalogue(catalogue)


@pytest.mark.parametrize(
    "url",
    [
        "http://www.postgresql.org/docs/16/tutorial-select.html",
        "https://www.postgresql.org/docs/16/tutorial-select.html?next=1",
        "https://www.postgresql.org/docs/16/tutorial-select.html.evil.test",
        "https://www.postgresql.org.evil.test/docs/16/tutorial-select.html",
        "https&#58;//example.org/page",
    ],
)
def test_url_must_match_allowlist(catalogue, url):
    edit_first_atom(catalogue, contentMd=f"[Reference]({url})")
    with pytest.raises(cli.ContentError, match="URL is not allowlisted"):
        cli.load_catalogue(catalogue)


def test_atom_cycle_in_pilot(catalogue):
    edit_first_atom(catalogue, prerequisites=["sql-aggregations"])
    with pytest.raises(cli.ContentError, match="atom prerequisite cycle"):
        cli.load_catalogue(catalogue)


def test_unit_cycle_in_pilot(catalogue):
    path = catalogue / "sql-fundamentals/unit.outline.yaml"
    path.write_text(
        path.read_text(encoding="utf-8").replace(
            "prerequisites: []", "prerequisites: [sql-fundamentals]"
        ),
        encoding="utf-8",
    )
    with pytest.raises(cli.ContentError, match="unit prerequisite cycle"):
        cli.load_catalogue(catalogue)


def test_requires_existing_and_approved_atom_dependencies(catalogue):
    edit_first_atom(catalogue, prerequisites=["sql-unknown"])
    with pytest.raises(cli.ContentError, match="unknown prerequisite sql-unknown"):
        cli.load_catalogue(catalogue)

    edit_first_atom(catalogue, status="reviewed", prerequisites=[])
    with pytest.raises(cli.ContentError, match="prerequisite sql-select-where is not approved"):
        cli.load_catalogue(catalogue)


def test_graph_orders_prerequisites_before_dependents():
    graph = {"later": ["earlier"], "independent": [], "earlier": []}
    assert cli.topological_order(graph, "atom") == ["independent", "earlier", "later"]


@pytest.mark.parametrize(
    ("name", "text", "error"),
    [
        ("file.json", '{"a": 1, "a": 2}', "duplicate"),
        ("file.yaml", "a: 1\na: 2\n", "duplicate"),
        ("file.yaml", "a: &loop [*loop]\n", "aliases"),
    ],
)
def test_rejects_ambiguous_source_files(tmp_path, name, text, error):
    path = tmp_path / name
    path.write_text(text, encoding="utf-8")
    with pytest.raises(cli.ContentError, match=error):
        cli.read_data(path)


def test_bundle_contract_and_hash(catalogue, tmp_path, capsys):
    public_content = tmp_path / "public" / "content"
    units, atoms = cli.load_catalogue(catalogue)
    cli.build_bundles(units, atoms, public_content)
    url = capsys.readouterr().out.strip()
    assert re.fullmatch(r"/content/v1/units/sql-fundamentals\.[a-f0-9]{8}\.json", url)
    bundle_path = public_content.parent / url.lstrip("/")
    data = bundle_path.read_bytes()
    assert bundle_path.stem.endswith(hashlib.sha256(data).hexdigest()[:8])
    bundle = json.loads(data)
    assert set(bundle) == {"unitId", "version", "title", "guidebook", "atoms"}
    assert bundle["version"] == 1
    assert [atom["slug"] for atom in bundle["atoms"]] == [
        "sql-select-where", "sql-joins-inner", "sql-aggregations",
    ]
    assert set(bundle["atoms"][0]) == {
        "atomId", "slug", "title", "objective", "estimatedMinutes", "contentMd", "exercises",
    }
    assert bundle["atoms"][0]["exercises"][0]["answerKey"] == 1

    cli.build_bundles(units, atoms, public_content)
    assert capsys.readouterr().out.strip() == url
    assert bundle_path.read_bytes() == data

    edit_first_atom(catalogue, contentMd="Use WHERE to filter rows.")
    cli.build_bundles(*cli.load_catalogue(catalogue), public_content)
    assert capsys.readouterr().out.strip() != url
    assert bundle_path.read_bytes() == data


def test_bundle_never_overwrites_a_conflicting_file(tmp_path, capsys):
    units, atoms = cli.load_catalogue(PILOT_DIR)
    cli.build_bundles(units, atoms, tmp_path)
    url = capsys.readouterr().out.strip()
    bundle = tmp_path / url.removeprefix("/content/")
    bundle.write_bytes(b"existing bytes")

    with pytest.raises(cli.ContentError, match="hash collision"):
        cli.build_bundles(units, atoms, tmp_path)
    assert bundle.read_bytes() == b"existing bytes"
