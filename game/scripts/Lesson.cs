using ChessKingdom.Core;

namespace ChessKingdom.Game;

/// <summary>One guided step: a position, what the hero says, which pieces may move, and what counts as done.</summary>
public sealed record LessonStep(
    string ClipId,
    string Fen,
    string Text,
    string[] MovablePieces,
    Func<Position, bool> IsComplete);

/// <summary>A chapter of the story: one hero piece and a few steps that teach it.</summary>
public sealed record Chapter(
    string Title,
    string HeroName,
    string DoneText,
    string DoneClipId,
    IReadOnlyList<LessonStep> Steps);

public static class Chapters
{
    public static IReadOnlyList<Chapter> All { get; } = new[]
    {
        PawnVillage(),
        RookTower(),
        BishopGardens(),
        KnightForest(),
    };

    private static bool Has(Position p, string square, PieceType type, PieceColor color = PieceColor.White) =>
        p.PieceAt(Square.Parse(square)) is { } piece && piece.Type == type && piece.Color == color;

    private static bool Empty(Position p, string square) => p.PieceAt(Square.Parse(square)) is null;

    private static Chapter PawnVillage() => new(
        "Pawn Village",
        "Pip",
        "Pawn Village saved! Pip is a hero. Next stop: Rook Tower!",
        "pawn_village_saved",
        new[]
        {
            new LessonStep(
                "step1",
                "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1",
                "Hi, I'm Hoot! This is Pip, a brave little pawn. Pawns walk forward. Tap Pip, then tap a glowing square.",
                new[] { "e2" },
                p => Has(p, "e3", PieceType.Pawn) || Has(p, "e4", PieceType.Pawn)),

            new LessonStep(
                "step2",
                "4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1",
                "Pip can't capture straight ahead. Pawns capture on the diagonal! Help Pip chase the fog creature on d5.",
                new[] { "e4" },
                p => Has(p, "d5", PieceType.Pawn)),

            new LessonStep(
                "step3",
                "7k/P7/8/8/8/8/8/K7 w - - 0 1",
                "Almost there! When a pawn reaches the far side it turns into a queen. Walk Pip to the top!",
                new[] { "a7" },
                p => Has(p, "a8", PieceType.Queen)),
        });

    private static Chapter RookTower() => new(
        "Rook Tower",
        "Sir Rocco",
        "Rook Tower is clear! Sir Rocco is proud of you. Next stop: Bishop Gardens!",
        "rook_done",
        new[]
        {
            new LessonStep(
                "rook1",
                "4k3/8/8/8/8/8/8/R3K3 w - - 0 1",
                "Welcome to Rook Tower! This is Sir Rocco the Rook. He moves in straight lines: up, down, left or right. Tap him, then tap a glowing square.",
                new[] { "a1" },
                p => Empty(p, "a1")),

            new LessonStep(
                "rook2",
                "4k3/8/8/8/R7/8/8/4K3 w - - 0 1",
                "Sir Rocco can slide as far as he likes! Send him all the way across the board to h4.",
                new[] { "a4" },
                p => Has(p, "h4", PieceType.Rook)),

            new LessonStep(
                "rook3",
                "7k/8/8/8/8/8/P7/R3K3 w - - 0 1",
                "Oh no, Sir Rocco's own pawn is in the way! Rooks can't jump over friends. Slide him along the bottom row to d1.",
                new[] { "a1" },
                p => Has(p, "d1", PieceType.Rook)),

            new LessonStep(
                "rook4",
                "7k/8/8/3p4/8/8/8/3RK3 w - - 0 1",
                "A fog creature is on d5! A rook captures by landing on an enemy in his path. Sir Rocco, capture it!",
                new[] { "d1" },
                p => Has(p, "d5", PieceType.Rook)),
        });

    private static Chapter BishopGardens() => new(
        "Bishop Gardens",
        "Bea",
        "Bishop Gardens are blooming! Bea is dancing. Next stop: Knight Forest!",
        "bishop_done",
        new[]
        {
            new LessonStep(
                "bishop1",
                "7k/8/8/8/8/8/8/2B1K3 w - - 0 1",
                "Welcome to Bishop Gardens! This is Bea the Bishop. She glides along diagonals, slanted lines. Tap Bea, then tap a glowing square.",
                new[] { "c1" },
                p => Empty(p, "c1")),

            new LessonStep(
                "bishop2",
                "7k/8/8/8/8/8/8/2B1K3 w - - 0 1",
                "Bea can glide far! And she always stays on her own colour of square. Slide her all the way to h6.",
                new[] { "c1" },
                p => Has(p, "h6", PieceType.Bishop)),

            new LessonStep(
                "bishop3",
                "7k/8/8/8/8/8/3P4/2B1K3 w - - 0 1",
                "Bea's friend the pawn blocks one way. Bishops can't jump over friends. Glide the other way, to a3.",
                new[] { "c1" },
                p => Has(p, "a3", PieceType.Bishop)),

            new LessonStep(
                "bishop4",
                "7k/8/8/6p1/8/8/8/2B1K3 w - - 0 1",
                "A fog creature is hiding on g5! Bishops capture along their diagonals too. Help Bea capture it!",
                new[] { "c1" },
                p => Has(p, "g5", PieceType.Bishop)),
        });

    private static Chapter KnightForest() => new(
        "Knight Forest",
        "Captain Neigh",
        "Knight Forest is free! You've met every piece. Now play a real game: take turns moving.",
        "knight_done",
        new[]
        {
            new LessonStep(
                "knight1",
                "7k/8/8/8/3N4/8/8/4K3 w - - 0 1",
                "Welcome to Knight Forest! This is Captain Neigh the Knight. He hops in an L shape: two squares one way, then one to the side. Tap him, then tap a glowing square.",
                new[] { "d4" },
                p => Empty(p, "d4")),

            new LessonStep(
                "knight2",
                "7k/8/8/8/8/8/PPP5/1N2K3 w - - 0 1",
                "Captain Neigh is surrounded by pawns, but knights can jump over anyone! Hop him out to c3.",
                new[] { "b1" },
                p => Has(p, "c3", PieceType.Knight)),

            new LessonStep(
                "knight3",
                "7k/8/4p3/8/3N4/8/8/4K3 w - - 0 1",
                "A fog creature is on e6! Knights capture by landing on them with an L-shaped hop. Capture it!",
                new[] { "d4" },
                p => Has(p, "e6", PieceType.Knight)),

            new LessonStep(
                "knight4",
                "7k/8/8/8/8/8/8/4K1N1 w - - 0 1",
                "One last hop! Find the L shape that takes Captain Neigh to f3.",
                new[] { "g1" },
                p => Has(p, "f3", PieceType.Knight)),
        });
}
