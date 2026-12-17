"""Export levels.json to a Unity JsonUtility-friendly file (no nested arrays).
tubes -> list of digit strings (bottom->top), solution -> flat [i,j,i,j,...]."""
import json, sys
from pathlib import Path

def main(src="out/levels.json", dst="unity/Assets/Resources/levels_unity.json"):
    pack = json.loads(Path(src).read_text())
    out = {"capacity": pack["capacity"], "levels": []}
    for L in pack["levels"]:
        out["levels"].append({
            "id": L["id"], "par": L["par"], "fog": L.get("fog", 0), "slack": 3 if L.get("fog") else 0, "difficulty": L["difficulty"],
            "tubes": ["".join(str(c) for c in t) for t in L["tubes"]],
            "solution": [x for m in L["solution"] for x in m],
        })
    Path(dst).write_text(json.dumps(out))
    print("wrote", dst)

if __name__ == "__main__":
    main(*sys.argv[1:])
