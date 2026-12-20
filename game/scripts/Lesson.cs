using ChessKingdom.Core;

namespace ChessKingdom.Game;

/// <summary>One guided step: a position, what Hoot says, which pieces may move, and what counts as done.</summary>
public sealed record LessonStep(
    string Fen,
    string Text,
    string[] MovablePieces,
    string HeroName,
    Func<Position, bool> IsComplete);

public static class PawnVillage
{
    public static IReadOnlyList<LessonStep> Steps { get; } = new[]
    {
        new LessonStep(
            "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1",
            "Hi, I'm Hoot! This is Pip, a brave little pawn. Pawns walk forward. Tap Pip, then tap a glowing square.",
            new[] { "e2" },
            "Pip",
            p => p.PieceAt(Square.Parse("e3")) is { Type: PieceType.Pawn } || p.PieceAt(Square.Parse("e4")) is { Type: PieceType.Pawn }),

        new LessonStep(
            "4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1",
            "Pip can't capture straight ahead. Pawns capture on the diagonal! Help Pip chase the fog creature on d5.",
            new[] { "e4" },
            "Pip",
            p => p.PieceAt(Square.Parse("d5")) is { Type: PieceType.Pawn, Color: PieceColor.White }),

        new LessonStep(
            "7k/P7/8/8/8/8/8/K7 w - - 0 1",
            "Almost there! When a pawn reaches the far side it turns into a queen. Walk Pip to the top!",
            new[] { "a7" },
            "Pip",
            p => p.PieceAt(Square.Parse("a8")) is { Type: PieceType.Queen, Color: PieceColor.White }),
    };
}
