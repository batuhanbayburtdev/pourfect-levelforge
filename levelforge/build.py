"""Generate a solver-verified level pack along a target difficulty curve.

    python -m levelforge.build --levels 30 --out out --seed 7
"""
from __future__ import annotations

import argparse
import csv
import json
import math
import random
from multiprocessing import Pool
from pathlib import Path

from .bot import win_rate
from .game import apply_move, canonical, is_solved
from .generator import scramble
from .solver import solve

CAP = 4


def difficulty_score(opt, nodes, win):
    """0-100 heuristic. Uncalibrated: re-fit against live win-rate/churn data."""
    fail = 1.0 - win
    depth = min(max((opt - 5) / 30.0, 0.0), 1.0)
    search = min(math.log10(nodes + 1) / 4.0, 1.0)
    return round(100 * (0.5 * fail + 0.25 * depth + 0.25 * search), 1)


def target_curve(n):
    """Ramp with a 'spike' every 5th level followed by a breather."""
    out = []
    for lvl in range(1, n + 1):
        base = 8 + 52 * (lvl - 1) / max(n - 1, 1)
        if lvl % 5 == 0:
            base += 12          # spike level
        elif lvl % 5 == 1 and lvl > 1:
            base -= 8           # breather
        out.append(max(5.0, min(base, 90.0)))
    return out


def is_fog_level(lvl):
    """Fog (hidden balls) from level 8, every third level."""
    return lvl >= 8 and lvl % 3 == 2


def candidate_configs(lvl, n):
    colours = min(3 + (lvl - 1) // 4, 9)
    fog = is_fog_level(lvl)
    for dc in ((-2, -1, 0, 0) if fog else (-1, 0, 0, 1)):
        c = max(3, min(colours + dc, 10))
        for empties in ((2, 1) if c >= 5 else (2,)):
            yield c, empties, fog


def evaluate(args):
    colours, empties, steps, seed, fog = args
    rng = random.Random(seed)
    state = scramble(colours, CAP, empties, steps, rng)
    if is_solved(state, CAP):
        return None
    res = solve(state, CAP, max_nodes=150_000)
    if not res.solved or res.moves < 4:
        return None
    # replay solution to prove it (independent of the solver internals)
    s = state
    for i, j in res.path:
        s = apply_move(s, i, j, CAP)
    if not is_solved(s, CAP):
        return None
    wr = win_rate(state, CAP, res.moves, runs=60, seed=seed, fog=fog)
    return {
        "tubes": [list(t) for t in state],
        "colours": colours,
        "empties": empties,
        "fog": 1 if fog else 0,
        "par": res.moves,
        "nodes": res.nodes,
        "branching": round(res.avg_branching, 2),
        "bot_win": round(wr, 3),
        "difficulty": difficulty_score(res.moves, res.nodes, wr),
        "solution": [list(m) for m in res.path],
        "seed": seed,
    }


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--levels", type=int, default=30)
    ap.add_argument("--per-slot", type=int, default=24)
    ap.add_argument("--out", default="out")
    ap.add_argument("--seed", type=int, default=7)
    a = ap.parse_args()

    out = Path(a.out)
    out.mkdir(parents=True, exist_ok=True)
    targets = target_curve(a.levels)
    master = random.Random(a.seed)

    jobs = []
    for lvl in range(1, a.levels + 1):
        cfgs = list(candidate_configs(lvl, a.levels))
        for k in range(a.per_slot):
            c, e, fog = cfgs[k % len(cfgs)]
            steps = int(c * master.uniform(8, 16))
            jobs.append((lvl, (c, e, steps, master.randrange(10**9), fog)))

    with Pool(2) as pool:
        results = pool.map(evaluate, [j[1] for j in jobs], chunksize=4)

    by_slot = {}
    for (lvl, _), r in zip(jobs, results):
        if r:
            by_slot.setdefault(lvl, []).append(r)

    chosen, seen = [], set()
    for lvl in range(1, a.levels + 1):
        pool_ = sorted(by_slot.get(lvl, []), key=lambda r: abs(r["difficulty"] - targets[lvl - 1]))
        pick = None
        for r in pool_:
            key = canonical(tuple(tuple(t) for t in r["tubes"]))
            if key not in seen:
                seen.add(key)
                pick = r
                break
        if pick is None:
            raise SystemExit(f"no valid candidate for level {lvl}; raise --per-slot")
        pick = dict(pick, id=lvl, target=round(targets[lvl - 1], 1))
        chosen.append(pick)

    pack = {"capacity": CAP, "levels": chosen}
    (out / "levels.json").write_text(json.dumps(pack))
    with open(out / "report.csv", "w", newline="") as f:
        w = csv.writer(f)
        w.writerow(["level", "fog", "colours", "empties", "par", "nodes", "branching", "bot_win", "difficulty", "target"])
        for r in chosen:
            w.writerow([r["id"], r["fog"], r["colours"], r["empties"], r["par"], r["nodes"], r["branching"],
                        r["bot_win"], r["difficulty"], r["target"]])
    print(f"wrote {len(chosen)} levels to {out}")


if __name__ == "__main__":
    main()
