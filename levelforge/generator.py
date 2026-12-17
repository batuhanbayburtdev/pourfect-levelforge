"""Level generator: reverse-scramble from the solved state.

Every reverse step is the exact inverse of a legal forward pour, so every
generated level is solvable by construction. The solver then verifies it and
measures the optimal move count.
"""
from __future__ import annotations

import random

from .game import top_run


def solved_state(colours: int, cap: int, empties: int):
    return tuple([(c,) * cap for c in range(colours)] + [()] * empties)


def scramble(colours: int, cap: int, empties: int, steps: int, rng: random.Random):
    state = [list(t) for t in solved_state(colours, cap, empties)]
    n = len(state)
    done = 0
    attempts = 0
    while done < steps and attempts < steps * 50:
        attempts += 1
        j = rng.randrange(n)
        src = state[j]
        if not src:
            continue
        c, run = top_run(tuple(src))
        m = rng.randint(1, run)
        rest = src[:-m]
        # forward move would pour onto j: j must be empty or end in colour c afterwards
        if rest and rest[-1] != c:
            continue
        i = rng.randrange(n)
        if i == j:
            continue
        dst = state[i]
        if len(dst) + m > cap:
            continue
        if dst and dst[-1] == c:
            continue  # forward pour would move a longer run than m
        state[j] = rest
        state[i] = dst + [c] * m
        done += 1
    # shuffle tube order so the empties are not always at the end
    rng.shuffle(state)
    return tuple(tuple(t) for t in state)
