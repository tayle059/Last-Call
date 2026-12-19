# Last Call

An open-world noir game, early in development. It is set in 1929 in a
fictional American port city during Prohibition, and built in Unity.

You start as a bootlegger's driver in one rain-soaked waterfront
neighbourhood and fight your way up to running it. Every resident is meant to
have a life, a memory and a voice. Witnesses can put you away, so you have to
find them and charm, pay or scare them into silence. A rival gang wants your
corners, a federal Prohibition agent wants your head, and by morning
everything you did is on the front page.

The look is nearly black and white with one warm accent colour, wet streets,
fog and film grain. The design is in
[docs/superpowers/specs/2026-12-18-last-call-design.md](docs/superpowers/specs/2026-12-18-last-call-design.md).

## Status

Early development. So far the repository holds the design, the plans and one
tested piece of game code, `SeededRandom` (a deterministic random number
generator for repeatable world generation). There is no playable build yet.

## How the code is organised

- `game/` is the Unity project.
- `core/` is a plain .NET project, `LastCall.Core`, that compiles the game's
  rule code from `game/Assets/LastCall/Core/` with no Unity dependency. The
  rules are tested there in seconds. Everything may use Core; Core uses
  nothing.
- `docs/` holds the design, the plans and the [asset ledger](docs/asset-ledger.md).

## Running the tests

You need the [.NET 9 SDK](https://dotnet.microsoft.com/download). Unity is not
needed.

```
dotnet test core/LastCall.sln
```

GitHub Actions runs the same command on every push and pull request.

## How AI was used

| Tool | What it did |
|---|---|
| Claude Code | Writes most of the code and tests, under the owner's direction. |

More rows are added as other tools are used. Every third-party or generated
asset is logged in the [asset ledger](docs/asset-ledger.md).
