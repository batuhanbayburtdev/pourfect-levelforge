"""Simulated casual player, with optional FOG (hidden balls).

Policy: with prob `skill` take a move that merges *known* runs (progress move);
otherwise any legal move. No undo, limited move budget, avoids immediately
reversing the previous move. Win rate over many runs is a cheap proxy for
how hard a level feels to a non-expert.

Fog: only the top ball of each tube is visible at the start; a ball becomes
visible once it is exposed on top. The bot may only reason about visible balls.
Legal moves depend on tops only, so they are always known.
"""
from __future__ import annotations

import random

from .game import apply_move, is_solved, legal_moves, run_count


def mask(state, lo):
    """Replace hidden balls by unique negative ids so they never form runs."""
    out, u = [], -1
    for t, l in zip(state, lo):
        row = []
        for p, b in enumerate(t):
            if p >= l:
                row.append(b)
            else:
                row.append(u)
                u -= 1
        out.append(tuple(row))
    return tuple(out)


def step(state, lo, i, j, cap):
    ns = apply_move(state, i, j, cap)
    nl = list(lo)
    nl[i] = 0 if not ns[i] else min(lo[i], len(ns[i]) - 1)
    if not state[j]:
        nl[j] = 0
    return ns, tuple(nl)


def initial_lo(state, fog):
    return tuple(max(len(t) - 1, 0) if fog else 0 for t in state)


def play_once(state, cap, budget, skill, rng, fog=False):
    lo = initial_lo(state, fog)
    last = None
    for _ in range(budget):
        if is_solved(state, cap):
            return True
        moves = [m for m in legal_moves(state, cap) if last is None or m != (last[1], last[0])]
        if not moves:
            return False
        base = run_count(mask(state, lo))
        good = []
        for m in moves:
            ns, nl = step(state, lo, m[0], m[1], cap)
            if run_count(mask(ns, nl)) < base:
                good.append(m)
        pool = good if (good and rng.random() < skill) else moves
        m = rng.choice(pool)
        state, lo = step(state, lo, m[0], m[1], cap)
        last = m
    return is_solved(state, cap)


def win_rate(state, cap, optimal, runs=150, skill=0.75, seed=0, fog=False):
    rng = random.Random(seed)
    budget = int(optimal * 3) + 15
    wins = sum(play_once(state, cap, budget, skill, rng, fog) for _ in range(runs))
    return wins / runs
