using ChessKingdom.Core;

namespace ChessKingdom.Core.Tests;

public class RulesTests
{
    private static Position Play(Position p, params string[] moves)
    {
        foreach (var text in moves)
        {
            Assert.True(p.TryParseMove(text, out var move), $"{text} should be legal in {p.ToFen()}");
            p = p.Play(move);
        }
        return p;
    }

    [Fact]
    public void Start_position_round_trips_through_fen()
    {
        Assert.Equal(Position.StartFen, Position.Start().ToFen());
    }

    [Fact]
    public void Fools_mate_is_checkmate()
    {
        var p = Play(Position.Start(), "f2f3", "e7e5", "g2g4", "d8h4");
        Assert.Equal(GameStatus.Checkmate, p.Status());
    }

    [Fact]
    public void Check_is_reported_and_must_be_answered()
    {
        var p = Play(Position.Start(), "e2e4", "f7f6", "d1h5");
        Assert.Equal(GameStatus.InProgress, Position.Start().Status());
        Assert.True(p.IsInCheck(PieceColor.Black));
        Assert.Equal(GameStatus.Check, p.Status());
        Assert.All(p.LegalMoves(), m => Assert.True(p.Play(m) is { } n && !n.IsInCheck(PieceColor.Black)));
    }

    [Fact]
    public void Stalemate_is_detected()
    {
        var p = Position.FromFen("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");
        Assert.Equal(GameStatus.Stalemate, p.Status());
    }

    [Fact]
    public void Pawn_can_double_step_only_from_its_start_rank()
    {
        var p = Position.Start();
        Assert.True(p.TryParseMove("e2e4", out _));
        var after = Play(p, "e2e3", "a7a6");
        Assert.False(after.TryParseMove("e3e5", out _));
    }

    [Fact]
    public void En_passant_capture_is_available_for_one_turn_only()
    {
        var p = Play(Position.Start(), "e2e4", "a7a6", "e4e5", "d7d5");
        Assert.True(p.TryParseMove("e5d6", out var ep));
        var captured = p.Play(ep);
        Assert.Null(captured.PieceAt(Square.Parse("d5")));

        var missed = Play(p, "a2a3", "a6a5");
        Assert.False(missed.TryParseMove("e5d6", out _));
    }

    [Fact]
    public void Castling_both_sides_moves_king_and_rook()
    {
        var p = Position.FromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        var kingSide = Play(p, "e1g1");
        Assert.Equal(new Piece(PieceType.Rook, PieceColor.White), kingSide.PieceAt(Square.Parse("f1")));
        var queenSide = Play(p, "e1c1");
        Assert.Equal(new Piece(PieceType.Rook, PieceColor.White), queenSide.PieceAt(Square.Parse("d1")));
    }

    [Fact]
    public void Cannot_castle_through_or_out_of_check()
    {
        var throughCheck = Position.FromFen("4k3/8/8/8/8/8/5r2/R3K2R w KQ - 0 1");
        Assert.False(throughCheck.TryParseMove("e1g1", out _));

        var outOfCheck = Position.FromFen("4k3/8/8/8/8/8/4r3/R3K2R w KQ - 0 1");
        Assert.False(outOfCheck.TryParseMove("e1g1", out _));
        Assert.False(outOfCheck.TryParseMove("e1c1", out _));
    }

    [Fact]
    public void Moving_the_king_or_rook_removes_castling_rights()
    {
        var p = Play(Position.FromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1"), "h1h2", "a8a7");
        Assert.False(p.WhiteCanCastleKingSide);
        Assert.True(p.WhiteCanCastleQueenSide);
        Assert.False(p.BlackCanCastleQueenSide);
        Assert.True(p.BlackCanCastleKingSide);
    }

    [Fact]
    public void Pawn_reaching_the_last_rank_offers_four_promotions()
    {
        var p = Position.FromFen("8/P6k/8/8/8/8/8/K7 w - - 0 1");
        var promotions = p.LegalMovesFrom(Square.Parse("a7"));
        Assert.Equal(4, promotions.Count);
        var queen = p.Play(new Move(Square.Parse("a7"), Square.Parse("a8"), PieceType.Queen));
        Assert.Equal(new Piece(PieceType.Queen, PieceColor.White), queen.PieceAt(Square.Parse("a8")));
    }

    [Fact]
    public void A_pinned_piece_cannot_move_off_the_pin_line()
    {
        var p = Position.FromFen("4r1k1/8/8/8/8/8/4B3/4K3 w - - 0 1");
        Assert.Empty(p.LegalMovesFrom(Square.Parse("e2")));
    }

    [Fact]
    public void Bare_kings_and_king_with_one_minor_piece_are_drawn()
    {
        Assert.Equal(GameStatus.DrawInsufficientMaterial, Position.FromFen("8/8/4k3/8/8/4K3/8/8 w - - 0 1").Status());
        Assert.Equal(GameStatus.DrawInsufficientMaterial, Position.FromFen("8/8/4k3/8/8/4KN2/8/8 w - - 0 1").Status());
        Assert.Equal(GameStatus.InProgress, Position.FromFen("8/8/4k3/8/8/4KR2/8/8 w - - 0 1").Status());
    }

    [Fact]
    public void Fifty_move_rule_draws_at_one_hundred_half_moves()
    {
        var p = Position.FromFen("8/8/4k3/8/8/4K3/7R/8 w - - 100 80");
        Assert.Equal(GameStatus.DrawFiftyMoves, p.Status());
    }

    [Fact]
    public void Illegal_moves_are_rejected()
    {
        var p = Position.Start();
        Assert.Throws<InvalidOperationException>(() => p.Play(new Move(Square.Parse("e2"), Square.Parse("e5"))));
        Assert.False(p.TryParseMove("a1a5", out _));
    }
}
