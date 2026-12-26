# Connect 4

A Connect 4 game in C#: pure game logic with a five-level AI, covered by a unit
test suite, plus a Blazor WebAssembly UI that runs in the browser (tested in Firefox).

## Layout

| Project | What it is |
| --- | --- |
| `src/Connect4.Game` | Game logic: board, rules, game flow, and the AI (`AiPlayer`). Pure .NET, no UI dependencies. |
| `tests/Connect4.Game.Tests` | xUnit test suite for the rules, game flow, and AI behaviour. |
| `src/Connect4.Web` | Blazor WebAssembly app: plain clickable board, difficulty selector, New Game. |

## Requirements

- .NET SDK 11 or later (`src/Connect4.Web` targets `net11.0`; `src/Connect4.Game` targets `net10.0`).
- A browser with WebAssembly support (Firefox is verified; any modern browser works).

## Build and test

```sh
dotnet test          # runs the whole test suite
dotnet build         # builds everything
```

## Run the game

```sh
dotnet run --project src/Connect4.Web
```

Open the URL it prints (default `http://localhost:5118`) in your browser. The app
runs entirely client-side as WebAssembly; the dev server only hosts static files.

At difficulty level 5 the AI's search runs synchronously on the browser's main
thread, so expect a brief "AI is thinking…" pause per move (about a second or
two on the dev server). `dotnet run -c Release` is a little faster.

## How the game plays

- You are red (`Player.One`); the AI is yellow (`Player.Two`).
- The first player of each game alternates, so neither side always opens.
- Click a column to drop a disc. The winning line is highlighted.
- The difficulty selector applies from the AI's next move. The level recorded
  in the game code is the one in effect when the game's first move is played,
  and never changes afterwards:

| Level | Behaviour |
| --- | --- |
| 1 · Novice | Uniformly random valid column |
| 2 · Casual | Takes an immediate win, otherwise random |
| 3 · Balanced | Alpha-beta search, 3 plies |
| 4 · Strong | Alpha-beta search, 5 plies |
| 5 · Near-perfect | Iterative-deepening alpha-beta up to 11 plies with a node budget |

## Game log

Every game has a compact, transferable code. Two formats share the header
`L<level><H|A>`: `L3` is the AI difficulty level (1–5), and `H`/`A` marks who
moved first (Human / AI). Players alternate strictly, so the header alone is
enough to attribute every move.

**Decimal (version 1)** — no version marker; one digit per move, numbered
**1–7** (left to right, as on the board), so `0` is never a valid move:

```
L3H 453
```

**Bitstream (version 2)** — the `:2` marker selects the compact format. Moves
are packed as a bitstream in base36: each move takes three bits (the column
numbered 1–7), six moves are packed per group and written as four zero-padded
base36 characters, and groups are separated by spaces to keep the code easy to
read and retype. The final group is padded with zero bits (move value 0),
which can never be a real move. The code ends with a two-character **check
code** — a CRC-8 over the move groups — that catches mistyped characters when
the code is retyped:

```
L3H:2 3a4g 9x2f 0c
```

`Parse` tells the two apart by the marker: no marker means decimal, `:2` means
bitstream, and anything else is rejected. The old zero-based codes are
rejected too — their `0`s are not valid moves. `ToCode()` writes the bitstream
form with its check code, or without one via
`ToCode(includeCheckCode: false)`; `ToDecimalCode()` writes the decimal form.

The check code is verified whenever present. CRC-8 guarantees detection of any
single mistyped character, and most other retyping errors — swapped
characters, dropped characters, a dropped group — fail the check too, with a
clear "does not match" message. Move groups are always four characters while
the check is exactly two, so its presence is recognised by length alone: codes
without one (written before check codes existed) still load. The check covers
the move groups only; the header is validated by its structure, and the
decimal format carries no check.

Replaying the moves reconstructs the exact position, the player to move, and
the outcome — a finished game stays finished, and a game that is not over can
simply be continued. In the UI, the **Log** button shows the current game's
code and lets you load a code to restore that game (the difficulty selector
follows the loaded level; if the AI is to move, it moves immediately). Both
formats load whatever code you paste. A **Code format** selector picks which
one the panel shows — bitstream (v2) with its check code by default, or
decimal (v1) — with a **Check code** toggle for the bitstream form (disabled
for decimal, which never carries one).

Below the board, a replay bar steps through any game's history — a loaded
game or your own — with ⏮ ◀ ▶ ⏭ buttons and a slider; the counter shows
where the playhead is (*move 12 of 35*). The bar stays out of the way during
normal play: it appears once the game is finished, to review or take back the
ending, or while the **Log** panel is open. Loading a code jumps to its final
position; rewind and step to watch the game unfold. Stepping back is
view-only, so you can fast-forward again, and **Play from here** takes back
the moves after the playhead and continues playing from that point,
discarding the rest of the recorded game. **New game** closes the log and
the bar again, so every game starts from a clean state.

Two display toggles sit in the controls row and are available at all times:
**Dark theme** and **Color-blind friendly**. In colour-blind mode the
red/yellow discs are replaced by a blue/orange pair from the Okabe-Ito safe
palette, adapted per theme so every disc keeps at least 3:1 contrast against
the cell background, and *every* disc carries a shape: the first player gets
a centre dot, the second a ring — so the players are told apart by shape as
well as by colour. The palette was verified by measurement, not by eye:
simulating protanopia, deuteranopia and tritanopia (Machado 2009 matrices in
linear-light RGB) leaves the two discs at CIEDE2000 ≥ 47 under every
simulation (the classic red/yellow pair manages only ~20), and all disc,
board and text colours meet the WCAG 2 contrast thresholds (≥ 3:1 for the
non-text UI, ≥ 4.5:1 for text) in both themes. Both preferences take effect
immediately and are remembered between visits.

For example, the level-4 game (AI opens, wins on move 35) recorded in the old
zero-based format as `L4A 33332410221230200111432160605666655` is written as
`L4A 44443521332341311222543271716777766` in decimal, or
`L4A:2 37kt 1j2r 2xje 1n2y 5307 5m7k 5e` as a bitstream.

The same is available programmatically:

```csharp
var code = GameLog.FromGame(game, Difficulty.Level3).ToCode();             // "L3H:2 3a4g 4i…"
var plain = GameLog.FromGame(game, Difficulty.Level3).ToCode(false);       // "L3H:2 3a4g…" (no check)
var decimalCode = GameLog.FromGame(game, Difficulty.Level3).ToDecimalCode(); // "L3H 453…"
var log = GameLog.Parse(code);                                              // case/whitespace tolerant
var resumed = log.Replay();                                                 // validated; throws InvalidGameLogException
```

## Deployment

The game is fully static (Blazor WebAssembly — no server, no database), so it
hosted for free on any static host. This repo deploys to **GitHub Pages**:

    ./deploy.sh

The script publishes the WASM bundle, patches `<base href>` to the
project-page path (`/connect4/`), adds a `.nojekyll` marker (without it
Jekyll deletes the `_framework` folder and the app cannot boot), drops the
pre-compressed duplicate assets (Pages compresses on the fly), and
force-pushes the result to the `gh-pages` branch — `main` stays source-only.
Pages refreshes within a minute:

https://vdhaeyere.github.io/connect4/

## Design notes

- `Board` is mutable with `Drop`/`Undo` so the AI search stays allocation-free;
  `Game` owns a board and enforces turn order, wins, and draws.
- The AI (`Search`) uses negamax with alpha-beta pruning, centre-first move
  ordering, and a window-based heuristic evaluation (`Evaluator`). Wins are
  detected at drop time, so terminal nodes are always exact.
- Levels 1 and 2 take an injectable `Random`, which keeps tests deterministic.
- The UI keeps the move log plus a playhead (a cursor into it) and derives the
  board by replaying the moves up to the cursor — so rewinding needs no undo,
  and "Play from here" simply truncates the log at the cursor before live play
  resumes.