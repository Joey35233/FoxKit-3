"""Search ordered TPP VFX property IDs. Emits candidates only, never updates the catalog."""
import argparse
import json
import os
from pathlib import Path
import re
import string
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parent
NAMES = ROOT / "property_names.txt"


def load_tables():
    known = {}
    for line in NAMES.read_text().splitlines():
        code, name = line.split()
        if (not re.fullmatch(r"0x(?:[0-9A-F]{8}|[0-9A-F]{12})", code)
                or not name.isascii() or not name.isidentifier() or code[-8:] in known):
            raise ValueError(line)
        known[code[-8:]] = (code[2:], name)
    tables = {}
    for line in (ROOT / "property_ids.txt").read_text().splitlines():
        node, *ids = line.split()
        if node in tables or len(ids) != len(set(ids)):
            raise ValueError(node)
        tables[node] = ids
    if known.keys() - set().union(*tables.values()):
        raise ValueError("Dictionary contains IDs outside the executable tables")
    return known, tables


def check_schema(known, tables):
    nodes = json.loads((ROOT / "nodes.json").read_text(encoding="utf-8"))
    actual = {n["name"]: [p["name"] for p in n["properties"]] for n in nodes}
    for node, ids in tables.items():
        expected = [known[k][1] if k in known else "0x" + k for k in ids]
        if actual.get(node) != expected:
            raise ValueError(f"{node} property names or order disagree with the executable in nodes.json")


def evidence(tables):
    # Require the full hash wherever the investigation has located one.
    codes = {}
    for line in (ROOT / "unresolved_properties.md").read_text().splitlines():
        if line.startswith("## "):
            node = line[3:]
        if not re.match(r"^\| [0-9]", line):
            continue
        slot, key, _, _, full, _ = map(str.strip, line.split("|")[1:-1])
        key = key.strip("`")[2:]
        code = key if full == "—" else full.strip("`")[2:]
        if (tables[node][int(slot)] != key or not code.endswith(key)
                or (full != "—" and not re.fullmatch("[0-9A-F]{12}", code))
                or codes.setdefault(key, code) != code):
            raise ValueError(line)
    return codes


def bounds(tables, known):
    result = {}
    for node, ids in tables.items():
        names = [known[k][1] if k in known else None for k in ids]
        lower = "-"
        for i, key in enumerate(ids):
            if names[i]:
                if names[i] <= lower:
                    raise ValueError(f"Unsorted names in {node} at {i}")
                lower = names[i]
                continue
            upper = next((s for s in names[i+1:] if s), "~")
            a, b = result.get(key, ("-", "~"))
            result[key] = max(a, lower), min(b, upper)
            if result[key][0] >= result[key][1]:
                raise ValueError(f"Disjoint bounds for {key}")
    return result


def split(name):
    return re.findall(r"[A-Z]+(?=[A-Z][a-z]|[^A-Za-z]|$)|[A-Z]?[a-z]+|[0-9]+", name)


def cap(word):
    return word[:1].upper() + word[1:]


def low(word):
    return word[:1].lower() + word[1:]


def spellings(name):
    """Try one insertion, deletion, substitution or adjacent transposition."""
    yield name
    for i in range(len(name) + 1):
        before, after = name[:i], name[i:]
        if after:
            yield before + after[1:]
        if len(after) >= 2:
            yield before + after[1] + after[0] + after[2:]
        for c in string.ascii_letters + string.digits + "_":
            yield before + c + after
            if after:
                yield before + c + after[1:]


def spelling_jobs(guesses):
    # Keep memory bounded even with a large input file.
    batch = set()
    for guess in guesses:
        if len(guess) > 64:
            continue
        batch.update(s for s in spellings(guess) if s.isidentifier() and len(s) <= 63)
        if len(batch) >= 100_000:
            yield "spellings", [batch, {""}]
            batch = set()
    if batch:
        yield "spellings", [batch, {""}]


def search_jobs(known, tables, extra, deep):
    names = {v[1] for v in known.values()}
    data = json.loads((ROOT.parent / "TppClassGeneration/TppClassDefinitions.json").read_text())
    entities = {p["name"] for c in data for p in c["properties"]}
    raw = names | entities | set(tables) | extra
    words = {cap(w) for name in names | set(tables) for w in split(name)}
    all_words = words | {cap(w) for name in entities | extra for w in split(name)}
    all_words.update(w.upper() for w in list(all_words) if len(w) <= 3)
    starts = {low(w) for w in words}
    prefixes = {name[:m.start()] for name in names for m in re.finditer("[A-Z0-9]", name)}
    suffixes = {name[m.start():] for name in names for m in re.finditer("[A-Z0-9]", name)}
    yield "direct", [raw | {low(s) for s in raw}, {""}]
    yield "fragments", [prefixes | starts, all_words | suffixes | {cap(n) for n in raw}]
    yield "triples", [starts | prefixes, words, words]
    # Try specific families without assuming an exact property spelling.
    stems = set()
    for line in (ROOT / "patterns.txt").read_text().splitlines():
        if not line or line.startswith("#"):
            continue
        label, first, middle, ending = line.split("|")
        stem = set(first.split())
        stems.update(stem)
        terms = {""} | set(middle.split())
        ends = {""} | set(ending.split())
        yield label, [stem, terms, terms, ends]
        yield label + "-suffix", [stem, terms, ends, terms]
        if deep:
            yield label + "-extended", [stem, terms, terms, terms, ends]
            yield label + "-vocabulary", [stem, words, terms, ends]
    if deep:
        yield "class-terms", [starts, all_words, words]
        yield "class-endings", [starts, words, all_words]
        yield "compounds", [starts | prefixes, words, suffixes]
        yield "long-prefix", [prefixes, words, words, words]
        if extra:
            yield "external-pairs", [starts | prefixes, all_words, all_words]
            yield "external-middle", [{low(w) for w in all_words}, all_words, words]
            yield "external-ending", [{low(w) for w in all_words}, words, all_words]
            for i in range(3):
                parts = [words] * 3
                parts[i] = all_words
                yield f"external-pattern-{i}", [stems, *parts]


def run(args, directory):
    known, tables = load_tables()
    if args.check:
        check_schema(known, tables)
    intervals = bounds(tables, known)
    codes = evidence(tables)
    if codes.keys() != intervals.keys():
        raise ValueError("Investigation and unresolved IDs disagree")
    worker = directory / "search"
    subprocess.run([os.environ.get("CXX", "c++"), "-std=c++17", "-O3", "-pthread",
                    str(ROOT / "search.cpp"), "-o", worker], check=True)
    subprocess.run([worker, NAMES], check=True)

    def scan(label, targets, limits, lists):
        paths = []
        for i, words in enumerate(lists):
            path = directory / str(i)
            path.write_text("".join(s + "\n" for s in sorted(words)))
            paths.append(path)
        ids = directory / "targets"
        ids.write_text("".join(f"{code} {limits[k][0]} {limits[k][1]}\n"
                               for k, code in targets.items()))
        print(label, file=sys.stderr, end=" ", flush=True)
        result = subprocess.run([worker, NAMES, ids, str(args.jobs), *paths],
                                check=True, stdout=subprocess.PIPE, text=True)
        return set(result.stdout.splitlines())

    # Exercise both hash widths, prefix pruning, inclusive prefixes and
    # split names. Exclude every fifth ID when deriving the test bounds.
    held = dict(list(known.items())[::5])
    limits = bounds(tables, {k: v for k, v in known.items() if k not in held})
    test = scan("holdout", {k: v[0] for k, v in held.items()}, limits,
                [{s[:2] for _, s in held.values()}, {s[2:] for _, s in held.values()}])
    if test != {f"{code} {name}" for code, name in held.values()}:
        raise ValueError("Holdout search failed")
    # An exact low word alone cannot override a different full hash or a
    # name outside the permitted interval.
    code, name = next(v for v in known.values() if len(v[0]) == 12)
    wrong = f"{int(code, 16) ^ (1 << 32):012X}"
    if scan("reject", {0: wrong, 1: code[-8:]}, {0: ("-", "~"), 1: (name, "~")},
            [{name[:1]}, {name[1:]}]):
        raise ValueError("Accepted a collision or out-of-order spelling")
    print(f"Recovered {len(held)} held-out names. {len(codes)} remaining IDs.", file=sys.stderr)
    if args.check:
        return
    if args.node:
        codes = {k: v for k, v in codes.items() if k in tables[args.node]}
    if args.full:
        codes = {k: v for k, v in codes.items() if len(v) == 12}
    if not codes:
        raise ValueError("No matching targets")
    extra = set()
    for path in args.words:
        extra.update(re.findall(r"[A-Za-z][A-Za-z0-9_]*", path.read_text(errors="ignore")))
    seen = set()
    jobs = spelling_jobs(args.spellings) if args.spellings else search_jobs(known, tables, extra, args.deep)
    for label, lists in jobs:
        for hit in sorted(scan(label, codes, intervals, lists) - seen):
            print(hit, flush=True)
            seen.add(hit)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="only run validation")
    parser.add_argument("--node", help="limit targets to a node class")
    parser.add_argument("--full", action="store_true", help="only search known 48-bit targets")
    parser.add_argument("--deep", action="store_true", help="also try expensive longer patterns")
    parser.add_argument("--jobs", type=int, default=min(os.cpu_count() or 1, 8))
    parser.add_argument("--words", type=Path, action="append", default=[], help="additional text corpus")
    parser.add_argument("--spellings", type=Path, help="only test single edits of names in a text file")
    args = parser.parse_args()
    if args.spellings:
        if args.words or args.deep or args.check:
            parser.error("--spellings is a separate search from --words, --deep and --check")
        args.spellings = args.spellings.read_text().split()
        if not args.spellings or any(not (s.isascii() and s.isidentifier()) for s in args.spellings):
            parser.error("expected whitespace-separated ASCII identifiers")
    if args.jobs < 1:
        parser.error("--jobs must be positive")
    with tempfile.TemporaryDirectory() as directory:
        run(args, Path(directory))
