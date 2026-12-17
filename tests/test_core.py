import json, random
from levelforge.game import apply_move, is_solved
from levelforge.generator import scramble
from levelforge.solver import solve

def test_generated_levels_are_solvable_and_optimal_replay():
    for seed in range(25):
        s = scramble(5, 4, 2, 60, random.Random(seed))
        r = solve(s, 4)
        assert r.solved
        cur = s
        for i, j in r.path:
            cur = apply_move(cur, i, j, 4)
        assert is_solved(cur, 4) and len(r.path) == r.moves

def test_shipped_pack():
    pack = json.load(open("out/levels.json"))
    for L in pack["levels"]:
        s = tuple(tuple(t) for t in L["tubes"])
        assert solve(s, pack["capacity"]).moves == L["par"]
