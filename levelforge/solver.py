"""A* solver: optimal move count + difficulty metrics.

Heuristic: runs(state) - colours. One pour merges at most one pair of runs,
so this never overestimates -> A* returns the optimal solution length.
"""
from __future__ import annotations

import heapq
from dataclasses import dataclass

from .game import apply_move, canonical, is_solved, legal_moves, run_count


@dataclass
class SolveResult:
    solved: bool
    moves: int | None          # optimal length (None if node cap hit)
    nodes: int                 # states expanded
    path: list | None          # list of (i, j) on the original tube indices
    avg_branching: float       # mean legal moves along the optimal path
    capped: bool


def solve(start, cap: int, max_nodes: int = 200_000) -> SolveResult:
    colours = len({b for t in start for b in t})
    if is_solved(start, cap):
        return SolveResult(True, 0, 0, [], 0.0, False)

    h0 = run_count(start) - colours
    counter = 0
    # heap items: (f, g, counter, state)
    open_heap = [(h0, 0, counter, start)]
    best_g = {canonical(start): 0}
    parent = {}  # canonical(child) -> (state_parent_actual, move, child_actual)
    nodes = 0

    while open_heap:
        f, g, _, state = heapq.heappop(open_heap)
        key = canonical(state)
        if best_g.get(key, 1 << 30) < g:
            continue
        if is_solved(state, cap):
            path_states = []
            moves = []
            cur = state
            while canonical(cur) in parent:
                prev, mv = parent[canonical(cur)]
                moves.append(mv)
                path_states.append(prev)
                cur = prev
            moves.reverse()
            path_states.reverse()
            br = [sum(1 for _ in legal_moves(s, cap)) for s in path_states]
            avg_br = sum(br) / len(br) if br else 0.0
            return SolveResult(True, g, nodes, moves, avg_br, False)
        nodes += 1
        if nodes > max_nodes:
            return SolveResult(False, None, nodes, None, 0.0, True)
        for i, j in legal_moves(state, cap):
            nxt = apply_move(state, i, j, cap)
            nk = canonical(nxt)
            ng = g + 1
            if ng < best_g.get(nk, 1 << 30):
                best_g[nk] = ng
                parent[nk] = (state, (i, j))
                counter += 1
                heapq.heappush(open_heap, (ng + run_count(nxt) - colours, ng, counter, nxt))
    return SolveResult(False, None, nodes, None, 0.0, False)  # exhausted: unsolvable
