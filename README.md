# Chess Kingdom

A story-driven chess game for kids aged 4 to 10, built with Godot 4 (.NET) and C#, for personal sideloading onto Android.

## Layout

- `src/Chess.Core` - the chess rules engine (legal moves, check, checkmate, stalemate, castling, en passant, promotion, draws). Plain C# with no Godot dependency.
- `tests/Chess.Core.Tests` - xUnit tests, including perft node counts checked against published reference values.

## Run the tests

Requires the .NET 10 SDK.

    dotnet test
