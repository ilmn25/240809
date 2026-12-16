import re
import sys
from pathlib import Path

TYPE_RE = re.compile(r"^\s*(?:(?:public|private|protected|internal|static|abstract|sealed|partial|readonly|ref|new)\s+)*(class|struct|interface|enum|record)\s+(\w+)")
MEMBER_RE = re.compile(r"^\s*(?:(?:public|private|protected|internal|static|virtual|override|abstract|async|sealed|new|partial|extern|unsafe)\s+)+[\w<>\[\],.?]+\s+(\w+)\s*\(")


def build(root: Path, extensions: list[str]) -> list[str]:
    lines = ["# Symbol index (generated). Grep this instead of scanning files.", "# format: file:type_line Type | member:line, member:line"]
    files = sorted(p for ext in extensions for p in root.rglob(f"*{ext}") if ".meta" not in p.name)
    for path in files:
        try:
            text = path.read_text(encoding="utf-8", errors="ignore")
        except OSError:
            continue
        entries: list[tuple[int, str, list[str]]] = []
        for number, line in enumerate(text.splitlines(), 1):
            type_match = TYPE_RE.match(line)
            if type_match:
                entries.append((number, type_match.group(2), []))
                continue
            member_match = MEMBER_RE.match(line)
            if member_match and entries:
                name = member_match.group(1)
                if name not in {"if", "for", "foreach", "while", "switch", "using", "lock", "catch"}:
                    entries[-1][2].append(f"{name}:{number}")
        if not entries:
            continue
        rel = path.relative_to(root).as_posix()
        for number, name, members in entries:
            suffix = " | " + ", ".join(members) if members else ""
            lines.append(f"{rel}:{number} {name}{suffix}")
    return lines


def main() -> int:
    if len(sys.argv) < 3:
        print("usage: build_index.py <root> <output> [ext ...]")
        return 1
    root = Path(sys.argv[1]).resolve()
    output = Path(sys.argv[2])
    extensions = sys.argv[3:] or [".cs"]
    output.write_text("\n".join(build(root, extensions)) + "\n", encoding="utf-8")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
