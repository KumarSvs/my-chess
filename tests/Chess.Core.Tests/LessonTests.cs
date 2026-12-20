using ChessKingdom.Core;
using ChessKingdom.Game;

namespace ChessKingdom.Core.Tests;

public class LessonTests
{
    public static IEnumerable<object[]> AllSteps() =>
        Chapters.All.SelectMany(c => c.Steps.Select(s => new object[] { c.Title, s }));

    [Theory]
    [MemberData(nameof(AllSteps))]
    public void Every_step_can_be_completed_with_a_legal_move_by_a_movable_piece(string chapter, LessonStep step)
    {
        var position = Position.FromFen(step.Fen);
        Assert.Equal(PieceColor.White, position.SideToMove);
        Assert.False(step.IsComplete(position), $"{chapter}/{step.ClipId} is already complete at the start");

        var movable = step.MovablePieces.Select(Square.Parse).ToList();
        Assert.All(movable, square => Assert.NotEmpty(position.LegalMovesFrom(square)));

        var finishing = movable
            .SelectMany(position.LegalMovesFrom)
            .Where(move => step.IsComplete(position.Play(move)))
            .ToList();
        Assert.NotEmpty(finishing);
    }

    [Fact]
    public void Clip_ids_are_unique()
    {
        var ids = Chapters.All.SelectMany(c => c.Steps.Select(s => s.ClipId).Append(c.DoneClipId)).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }
}
