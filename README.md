# LevelForge + Pourfect

A small toolchain for generating, verifying and tuning puzzle levels, plus a playable mobile-web puzzle built on it.
The point of the project is the **pipeline**, not the game: generate layout variants, prove solvability, estimate difficulty, and pick levels along a designed curve.

**Play in the browser:** https://batuhanbayburtdev.github.io/pourfect-levelforge/ (single file, touch-friendly; also in `web/index.html`). The full version with fog levels, themes and sound is the Unity project in `unity/Pourfect`.

## The mechanic
Colour-sort puzzle. Pour the top run of one tube onto another tube whose top colour matches (or is empty). Win when every tube is empty or full of one colour. Capacity 4, 3-10 colours, 1-2 empty tubes. Stars are awarded against the solver's optimal move count ("par").

**Fog levels (Unity build):** from level 8, every third level hides all balls except the top one of each tube until they are exposed. The solver still reports perfect-information par; the bot playtester only reasons about visible balls, so its win rate captures the added difficulty. Fog levels allow +3 moves of slack for 3 stars because par is unreachable without information.

## Pipeline
| Step | File | What it does |
|---|---|---|
| Rules | `levelforge/game.py` | State, legal moves, pour logic (mirrored exactly in the web build) |
| Generate | `levelforge/generator.py` | Reverse-scrambles from the solved state; each step is the inverse of a legal pour, so levels are solvable by construction |
| Verify + measure | `levelforge/solver.py` | A* with an admissible heuristic (runs - colours) returns the **optimal** move count, nodes expanded and branching along the solution |
| Playtest | `levelforge/bot.py` | Simulated casual player (no undo, move budget, mostly-greedy); win rate over many runs |
| Score | `levelforge/build.py` | Difficulty 0-100 = 50% bot failure rate + 25% solution depth + 25% search effort |
| Curve | `levelforge/build.py` | Many candidates per slot, picks the one closest to a target curve (ramp, a spike every 5th level, a breather after) |
| Ship | `levelforge/pack_web.py` | Embeds `levels.json` into one HTML file |

```
python -m levelforge.build --levels 30 --out out --seed 7   # ~15 s
python -m levelforge.report                                 # difficulty chart
python -m levelforge.pack_web                               # web/index.html
python -m pytest tests
node tests_js_replay.js                                     # every solution replays in the JS rules
```

`out/levels.json` is engine-agnostic (tubes, par, solution, metrics) and can be imported into Unity with `JsonUtility`/Newtonsoft.

## Results (seed 7, 30 levels)
See `out/difficulty_curve.png` and `out/report.csv`. All 30 levels: solver-verified, solution replayed independently, no duplicates.

## AI workflow
Built with Claude as a pair-programmer: it wrote the first versions of the solver, generator and bot; I (a) chose the mechanic and the curve design, (b) reviewed the heuristic's admissibility, and (c) verified outputs with independent replay tests rather than trusting the generator.
<!-- TODO(you): rewrite this section in your own words and add what you changed. -->

## Known limitations (honest list)
- The difficulty score is a **heuristic, not calibrated** against real players. In production it should be re-fit on win rate, attempts and churn.
- The bot is one simple policy; real players differ. Several 1-empty-tube levels are very hard for the bot but may feel fine to humans.
- Fog is only implemented in the Unity build and the bot; the web build plays fog levels as classic. Other mechanics (locked tubes, mixed capacities) need solver rule extensions.
- Fog star slack (+3) is a guess; tune it against real play data.
- No Unity project yet; the web build is the playable reference.

## Development notes

Built with Claude (Anthropic) as the main coding tool. I directed the game design and playtested the builds, and Claude wrote the code. The LevelForge tooling (A* solver, level generator, bot and difficulty curve) exists so level solvability and difficulty are checked by code instead of assumed.
