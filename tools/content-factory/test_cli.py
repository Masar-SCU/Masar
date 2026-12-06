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
        ("estimatedMinutes", 2),
        ("estimatedMinutes", 9),
        ("contentMd", " ".join(["word"] * 151)),
    ],
)
def test_atom_schema_rejects_out_of_bounds_fields(catalogue, field, value):
    edit_first_atom(catalogue, **{field: value})
    with pytest.raises(cli.ContentError, match=re.escape(f"$.{field}")):
        cli.load_catalogue(catalogue)


@pytest.mark.parametrize("minutes", [3, 8])
def test_accepts_documented_limits(catalogue, minutes):
    limit = "\n".join(["word"] * 150)
    edit_first_atom(catalogue, title="T" * 60, summary=limit, contentMd=limit, estimatedMinutes=minutes)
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


@pytest.mark.parametrize(
    ("exercise_type", "fields", "valid"),
    [
        ("fill_blank_tokens", {"codeTemplate": "no blanks", "answerKey": [0]}, False),
        ("fill_blank_tokens", {"codeTemplate": "___ and ___", "answerKey": [1]}, False),
        ("fill_blank_tokens", {"codeTemplate": "___", "answerKey": [0, 1]}, False),
        ("fill_blank_tokens", {"codeTemplate": "___", "answerKey": [3]}, False),
        ("fill_blank_tokens", {"codeTemplate": "___ and ___", "answerKey": [1, 1]}, True),
        ("spot_defect", {"answerKey": 0}, False),
        ("spot_defect", {"answerKey": 5}, False),
        ("spot_defect", {"answerKey": 1}, True),
        ("spot_defect", {"answerKey": 4}, True),
        ("spot_defect", {"codeLines": ["a"] * 3}, False),
        ("spot_defect", {"codeLines": ["a"] * 8, "answerKey": 8}, True),
        ("spot_defect", {"codeLines": ["a"] * 9}, False),
        ("spot_defect", {"codeLines": ["a", "b", "  ", "d"]}, False),
        ("spot_defect", {"codeLines": ["a", "b", "c\nd", "e"]}, False),
        ("reorder_tokens", {"answerKey": ["columns", "source", "sort", "sort"]}, False),
        ("reorder_tokens", {"answerKey": ["SELECT title", "FROM books", "ORDER BY title", "ASC"]}, False),
        ("reorder_tokens", {"answerKey": ["columns", "source", "sort", "unknown"]}, False),
    ],
)
def test_pilot_exercise_rules(catalogue, exercise_type, fields, valid):
    folder = catalogue / "sql-fundamentals/atoms"
    for path in folder.iterdir():
        atom = cli.read_data(path)
        for exercise in atom["exercises"]:
            if exercise["type"] == exercise_type:
                exercise.update(fields)
                # JSON is accepted by both the JSON and YAML loaders.
                path.write_text(json.dumps(atom), encoding="utf-8")
                if valid:
                    cli.load_catalogue(catalogue)
                else:
                    with pytest.raises(cli.ContentError):
                        cli.load_catalogue(catalogue)
                return
    pytest.fail(f"pilot has no {exercise_type} fixture")


@pytest.mark.parametrize(("count", "duplicate_id", "valid"), [
    (3, False, False), (4, False, True), (6, False, True), (7, False, False), (4, True, False),
])
def test_reorder_uses_ids_even_when_labels_repeat(catalogue, count, duplicate_id, valid):
    path = catalogue / "sql-fundamentals/atoms/sql-sort-results.yaml"
    atom = cli.read_data(path)
    exercise = next(item for item in atom["exercises"] if item["type"] == "reorder_tokens")
    ids = [f"t{i}" for i in range(count)]
    exercise["tokens"] = [{"tokenId": token_id, "text": "repeat"} for token_id in ids]
    exercise["answerKey"] = ids[::-1]
    if duplicate_id:
        exercise["tokens"][0]["tokenId"] = ids[1]
    path.write_text(json.dumps(atom), encoding="utf-8")
    if valid:
        cli.load_catalogue(catalogue)
    else:
        with pytest.raises(cli.ContentError):
            cli.load_catalogue(catalogue)


def test_bundle_contract_and_hash(catalogue, tmp_path, capsys):
    public_content = tmp_path / "public" / "content"
    units, atoms = cli.load_catalogue(catalogue)
    cli.build_bundles(units, atoms, public_content)
    manifest = public_content / "v1/manifest.json"
    url = cli.read_data(manifest)["sql-fundamentals"]
    assert capsys.readouterr().out.strip() == url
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
    new_url = cli.read_data(manifest)["sql-fundamentals"]
    assert new_url != url
    assert (public_content.parent / new_url.lstrip("/")).is_file()
    assert capsys.readouterr().out.strip() == new_url
    assert bundle_path.read_bytes() == data


def test_manifests_separate_versions_and_remove_unpublished_units(tmp_path):
    units, atoms = cli.load_catalogue(PILOT_DIR)
    pilot = units[0]
    other = {**pilot, "version": 2, "slug": "other"}
    entries = [(other["slug"], objective, atom) for _, objective, atom in atoms]
    cli.build_bundles([pilot, other], atoms + entries, tmp_path)
    assert set(cli.read_data(tmp_path / "v1/manifest.json")) == {pilot["slug"]}
    assert set(cli.read_data(tmp_path / "v2/manifest.json")) == {"other"}
    cli.build_bundles([pilot, other], atoms, tmp_path)
    assert cli.read_data(tmp_path / "v2/manifest.json") == {}


def test_bundle_never_overwrites_a_conflicting_file(tmp_path, capsys):
    units, atoms = cli.load_catalogue(PILOT_DIR)
    cli.build_bundles(units, atoms, tmp_path)
    url = capsys.readouterr().out.strip()
    bundle = tmp_path / url.removeprefix("/content/")
    bundle.write_bytes(b"existing bytes")

    with pytest.raises(cli.ContentError, match="hash collision"):
        cli.build_bundles(units, atoms, tmp_path)
    assert bundle.read_bytes() == b"existing bytes"
