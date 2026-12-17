"""Embed levels.json into the web template -> single-file playable build."""
import json
import sys
from pathlib import Path


def main(levels="out/levels.json", template="web/template.html", out="web/index.html"):
    pack = json.loads(Path(levels).read_text())
    # the web build does not need the solution paths; keep file small
    for lv in pack["levels"]:
        lv.pop("solution", None)
    html = Path(template).read_text().replace("/*LEVELS_JSON*/null", json.dumps(pack, separators=(",", ":")))
    Path(out).write_text(html)
    print(f"wrote {out} ({len(html)//1024} KB)")


if __name__ == "__main__":
    main(*sys.argv[1:])
