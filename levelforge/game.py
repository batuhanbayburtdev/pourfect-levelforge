"""Core rules for a colour-sort puzzle.

A state is a tuple of tubes; a tube is a tuple of colour ids, bottom -> top.
Move (i, j): pour the whole top run of tube i onto tube j (as much as fits).
Legal if i is non-empty, j is not full, and j is empty or its top colour matches.
Solved: every tube is empty or completely full of one colour.
"""
from __future__ import annotations

State = tuple  # tuple[tuple[int, ...], ...]


def top_run(tube):
    """Return (colour, run_length) of the top run, or (None, 0) if empty."""
    if not tube:
        return None, 0
    c = tube[-1]
    n = 1
    while n < len(tube) and tube[-1 - n] == c:
        n += 1
    return c, n


def is_solved(state: State, cap: int) -> bool:
    return all(not t or (len(t) == cap and t.count(t[0]) == cap) for t in state)


def legal_moves(state: State, cap: int):
    """Yield (i, j) pairs, pruning pointless moves."""
    n = len(state)
    for i in range(n):
        src = state[i]
        if not src:
            continue
        c, run = top_run(src)
        if len(src) == cap and run == cap:
            continue  # already finished tube
        for j in range(n):
            if i == j:
                continue
            dst = state[j]
            if len(dst) >= cap:
                continue
            if dst:
                if dst[-1] != c:
                    continue
            elif run == len(src):
                continue  # moving a whole single-colour tube into an empty one is pointless
            yield i, j


def apply_move(state: State, i: int, j: int, cap: int) -> State:
    src, dst = state[i], state[j]
    c, run = top_run(src)
    k = min(run, cap - len(dst))
    s = list(state)
    s[i] = src[:-k]
    s[j] = dst + (c,) * k
    return tuple(s)


def canonical(state: State) -> State:
    """Tubes are interchangeable for solving -> sort for dedupe."""
    return tuple(sorted(state))


def run_count(state: State) -> int:
    n = 0
    for t in state:
        prev = None
        for b in t:
            if b != prev:
                n += 1
                prev = b
    return n
