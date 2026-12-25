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

Every game has a compact code, e.g. `L3H 3423150`:

- `L3` — the AI difficulty level (1–5)
- `H` / `A` — who moved first (Human / AI). Players alternate strictly, so this
  is enough to attribute every move.
- `3423150` — the columns played, in order (zero-based).

Replaying the moves reconstructs the exact position, the player to move, and
the outcome — a finished game stays finished, and a game that is not over can
simply be continued. In the UI, the **Log** button shows the current game's
code and lets you load a code to restore that game (the difficulty selector
follows the loaded level; if the AI is to move, it moves immediately).

The same is available programmatically:

```csharp
var code = GameLog.FromGame(game, Difficulty.Level3).ToCode(); // "L3H 34…"
var log = GameLog.Parse(code);                                  // case/whitespace tolerant
var resumed = log.Replay();                                     // validated; throws InvalidGameLogException
```

## Design notes

- `Board` is mutable with `Drop`/`Undo` so the AI search stays allocation-free;
  `Game` owns a board and enforces turn order, wins, and draws.
- The AI (`Search`) uses negamax with alpha-beta pruning, centre-first move
  ordering, and a window-based heuristic evaluation (`Evaluator`). Wins are
  detected at drop time, so terminal nodes are always exact.
- Levels 1 and 2 take an injectable `Random`, which keeps tests deterministic.