using System.Text;

namespace ChessKingdom.Core;

/// <summary>
/// An immutable chess position with full rules: legal move generation, check, checkmate,
/// stalemate, castling, en passant and promotion. Has no dependency on any UI or game engine.
/// </summary>
public sealed class Position
{
    public const string StartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    private static readonly (int df, int dr)[] KnightSteps =
        { (1, 2), (2, 1), (2, -1), (1, -2), (-1, -2), (-2, -1), (-2, 1), (-1, 2) };

    private static readonly (int df, int dr)[] KingSteps =
        { (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1) };

    private static readonly (int df, int dr)[] DiagonalSteps = { (1, 1), (-1, 1), (-1, -1), (1, -1) };
    private static readonly (int df, int dr)[] StraightSteps = { (1, 0), (0, 1), (-1, 0), (0, -1) };

    private static readonly PieceType[] PromotionTypes =
        { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight };

    private readonly Piece?[] _board;

    private Position(
        Piece?[] board,
        PieceColor sideToMove,
        bool whiteKingSide,
        bool whiteQueenSide,
        bool blackKingSide,
        bool blackQueenSide,
        int enPassantSquare,
        int halfmoveClock,
        int fullmoveNumber)
    {
        _board = board;
        SideToMove = sideToMove;
        WhiteCanCastleKingSide = whiteKingSide;
        WhiteCanCastleQueenSide = whiteQueenSide;
        BlackCanCastleKingSide = blackKingSide;
        BlackCanCastleQueenSide = blackQueenSide;
        EnPassantSquare = enPassantSquare;
        HalfmoveClock = halfmoveClock;
        FullmoveNumber = fullmoveNumber;
    }

    public PieceColor SideToMove { get; }
    public bool WhiteCanCastleKingSide { get; }
    public bool WhiteCanCastleQueenSide { get; }
    public bool BlackCanCastleKingSide { get; }
    public bool BlackCanCastleQueenSide { get; }

    /// <summary>The square a pawn may capture onto en passant this turn, or -1.</summary>
    public int EnPassantSquare { get; }

    public int HalfmoveClock { get; }
    public int FullmoveNumber { get; }

    public static Position Start() => FromFen(StartFen);

    public Piece? PieceAt(int square) => _board[square];

    public static Position FromFen(string fen)
    {
        var parts = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
        {
            throw new FormatException("FEN needs at least 4 fields.");
        }

        var board = new Piece?[64];
        var ranks = parts[0].Split('/');
        if (ranks.Length != 8)
        {
            throw new FormatException("FEN board needs 8 ranks.");
        }

        for (var i = 0; i < 8; i++)
        {
            var rank = 7 - i;
            var file = 0;
            foreach (var c in ranks[i])
            {
                if (char.IsDigit(c))
                {
                    file += c - '0';
                }
                else
                {
                    if (file > 7)
                    {
                        throw new FormatException("FEN rank is too long.");
                    }
                    board[Square.Of(file, rank)] = Piece.FromFenChar(c);
                    file++;
                }
            }
            if (file != 8)
            {
                throw new FormatException("FEN rank does not have 8 files.");
            }
        }

        var side = parts[1] switch
        {
            "w" => PieceColor.White,
            "b" => PieceColor.Black,
            _ => throw new FormatException("FEN side to move must be w or b."),
        };

        var castling = parts[2];
        var ep = parts[3] == "-" ? -1 : Square.Parse(parts[3]);
        var half = parts.Length > 4 ? int.Parse(parts[4]) : 0;
        var full = parts.Length > 5 ? int.Parse(parts[5]) : 1;

        return new Position(
            board, side,
            castling.Contains('K'), castling.Contains('Q'),
            castling.Contains('k'), castling.Contains('q'),
            ep, half, full);
    }

    public string ToFen()
    {
        var sb = new StringBuilder();
        for (var rank = 7; rank >= 0; rank--)
        {
            var empty = 0;
            for (var file = 0; file < 8; file++)
            {
                var piece = _board[Square.Of(file, rank)];
                if (piece is null)
                {
                    empty++;
                    continue;
                }
                if (empty > 0)
                {
                    sb.Append(empty);
                    empty = 0;
                }
                sb.Append(piece.Value.ToFenChar());
            }
            if (empty > 0)
            {
                sb.Append(empty);
            }
            if (rank > 0)
            {
                sb.Append('/');
            }
        }

        sb.Append(SideToMove == PieceColor.White ? " w " : " b ");
        var castling = string.Concat(
            WhiteCanCastleKingSide ? "K" : "",
            WhiteCanCastleQueenSide ? "Q" : "",
            BlackCanCastleKingSide ? "k" : "",
            BlackCanCastleQueenSide ? "q" : "");
        sb.Append(castling.Length == 0 ? "-" : castling);
        sb.Append(' ');
        sb.Append(EnPassantSquare < 0 ? "-" : Square.Name(EnPassantSquare));
        sb.Append(' ').Append(HalfmoveClock).Append(' ').Append(FullmoveNumber);
        return sb.ToString();
    }

    public bool IsSquareAttacked(int square, PieceColor by)
    {
        var file = Square.File(square);
        var rank = Square.Rank(square);

        // Pawns attack diagonally forward, so look backward from the target square.
        var pawnRank = rank + (by == PieceColor.White ? -1 : 1);
        foreach (var df in new[] { -1, 1 })
        {
            if (IsOnBoard(file + df, pawnRank) &&
                _board[Square.Of(file + df, pawnRank)] is { Type: PieceType.Pawn } p && p.Color == by)
            {
                return true;
            }
        }

        foreach (var (df, dr) in KnightSteps)
        {
            if (IsOnBoard(file + df, rank + dr) &&
                _board[Square.Of(file + df, rank + dr)] is { Type: PieceType.Knight } n && n.Color == by)
            {
                return true;
            }
        }

        foreach (var (df, dr) in KingSteps)
        {
            if (IsOnBoard(file + df, rank + dr) &&
                _board[Square.Of(file + df, rank + dr)] is { Type: PieceType.King } k && k.Color == by)
            {
                return true;
            }
        }

        return RayHits(file, rank, DiagonalSteps, by, PieceType.Bishop) ||
               RayHits(file, rank, StraightSteps, by, PieceType.Rook);
    }

    public bool IsInCheck(PieceColor color)
    {
        var king = FindKing(color);
        return king >= 0 && IsSquareAttacked(king, Opponent(color));
    }

    /// <summary>All legal moves for the side to move. Promotions appear once per promotion piece.</summary>
    public IReadOnlyList<Move> LegalMoves()
    {
        var legal = new List<Move>();
        foreach (var move in PseudoLegalMoves())
        {
            var next = ApplyUnchecked(move);
            if (!next.IsInCheck(SideToMove))
            {
                legal.Add(move);
            }
        }
        return legal;
    }

    public IReadOnlyList<Move> LegalMovesFrom(int square) =>
        LegalMoves().Where(m => m.From == square).ToList();

    public bool IsLegal(Move move) => LegalMoves().Contains(move);

    /// <summary>Plays a move, throwing if it is not legal.</summary>
    public Position Play(Move move)
    {
        if (!IsLegal(move))
        {
            throw new InvalidOperationException($"Illegal move {move}.");
        }
        return ApplyUnchecked(move);
    }

    /// <summary>Parses long algebraic text such as "e2e4" or "e7e8q" against the legal moves.</summary>
    public bool TryParseMove(string text, out Move move)
    {
        move = default;
        foreach (var candidate in LegalMoves())
        {
            if (candidate.ToString() == text)
            {
                move = candidate;
                return true;
            }
        }
        return false;
    }

    public GameStatus Status()
    {
        var inCheck = IsInCheck(SideToMove);
        var hasMove = LegalMoves().Count > 0;

        if (!hasMove)
        {
            return inCheck ? GameStatus.Checkmate : GameStatus.Stalemate;
        }
        if (HalfmoveClock >= 100)
        {
            return GameStatus.DrawFiftyMoves;
        }
        if (HasInsufficientMaterial())
        {
            return GameStatus.DrawInsufficientMaterial;
        }
        return inCheck ? GameStatus.Check : GameStatus.InProgress;
    }

    public long Perft(int depth)
    {
        if (depth == 0)
        {
            return 1;
        }
        long nodes = 0;
        foreach (var move in LegalMoves())
        {
            nodes += depth == 1 ? 1 : ApplyUnchecked(move).Perft(depth - 1);
        }
        return nodes;
    }

    private bool HasInsufficientMaterial()
    {
        var minors = 0;
        foreach (var piece in _board)
        {
            if (piece is null || piece.Value.Type == PieceType.King)
            {
                continue;
            }
            if (piece.Value.Type is PieceType.Knight or PieceType.Bishop)
            {
                minors++;
                if (minors > 1)
                {
                    return false;
                }
            }
            else
            {
                return false;
            }
        }
        return true;
    }

    private IEnumerable<Move> PseudoLegalMoves()
    {
        for (var square = 0; square < 64; square++)
        {
            if (_board[square] is not { } piece || piece.Color != SideToMove)
            {
                continue;
            }

            switch (piece.Type)
            {
                case PieceType.Pawn:
                    foreach (var m in PawnMoves(square, piece.Color)) yield return m;
                    break;
                case PieceType.Knight:
                    foreach (var m in StepMoves(square, piece.Color, KnightSteps)) yield return m;
                    break;
                case PieceType.Bishop:
                    foreach (var m in SlideMoves(square, piece.Color, DiagonalSteps)) yield return m;
                    break;
                case PieceType.Rook:
                    foreach (var m in SlideMoves(square, piece.Color, StraightSteps)) yield return m;
                    break;
                case PieceType.Queen:
                    foreach (var m in SlideMoves(square, piece.Color, DiagonalSteps)) yield return m;
                    foreach (var m in SlideMoves(square, piece.Color, StraightSteps)) yield return m;
                    break;
                case PieceType.King:
                    foreach (var m in StepMoves(square, piece.Color, KingSteps)) yield return m;
                    foreach (var m in CastlingMoves(square, piece.Color)) yield return m;
                    break;
            }
        }
    }

    private IEnumerable<Move> PawnMoves(int from, PieceColor color)
    {
        var file = Square.File(from);
        var rank = Square.Rank(from);
        var dir = color == PieceColor.White ? 1 : -1;
        var startRank = color == PieceColor.White ? 1 : 6;
        var lastRank = color == PieceColor.White ? 7 : 0;

        var oneAhead = rank + dir;
        if (IsOnBoard(file, oneAhead) && _board[Square.Of(file, oneAhead)] is null)
        {
            foreach (var m in WithPromotions(from, Square.Of(file, oneAhead), oneAhead == lastRank)) yield return m;

            if (rank == startRank && _board[Square.Of(file, rank + 2 * dir)] is null)
            {
                yield return new Move(from, Square.Of(file, rank + 2 * dir));
            }
        }

        foreach (var df in new[] { -1, 1 })
        {
            var tf = file + df;
            if (!IsOnBoard(tf, oneAhead))
            {
                continue;
            }
            var target = Square.Of(tf, oneAhead);
            var occupant = _board[target];
            if (occupant is { } o && o.Color != color)
            {
                foreach (var m in WithPromotions(from, target, oneAhead == lastRank)) yield return m;
            }
            else if (occupant is null && target == EnPassantSquare)
            {
                yield return new Move(from, target);
            }
        }
    }

    private static IEnumerable<Move> WithPromotions(int from, int to, bool promotes)
    {
        if (!promotes)
        {
            yield return new Move(from, to);
            yield break;
        }
        foreach (var type in PromotionTypes)
        {
            yield return new Move(from, to, type);
        }
    }

    private IEnumerable<Move> StepMoves(int from, PieceColor color, (int df, int dr)[] steps)
    {
        var file = Square.File(from);
        var rank = Square.Rank(from);
        foreach (var (df, dr) in steps)
        {
            if (!IsOnBoard(file + df, rank + dr))
            {
                continue;
            }
            var target = Square.Of(file + df, rank + dr);
            if (_board[target] is not { } occupant || occupant.Color != color)
            {
                yield return new Move(from, target);
            }
        }
    }

    private IEnumerable<Move> SlideMoves(int from, PieceColor color, (int df, int dr)[] steps)
    {
        var file = Square.File(from);
        var rank = Square.Rank(from);
        foreach (var (df, dr) in steps)
        {
            var f = file + df;
            var r = rank + dr;
            while (IsOnBoard(f, r))
            {
                var target = Square.Of(f, r);
                if (_board[target] is { } occupant)
                {
                    if (occupant.Color != color)
                    {
                        yield return new Move(from, target);
                    }
                    break;
                }
                yield return new Move(from, target);
                f += df;
                r += dr;
            }
        }
    }

    private IEnumerable<Move> CastlingMoves(int from, PieceColor color)
    {
        var rank = color == PieceColor.White ? 0 : 7;
        if (from != Square.Of(4, rank))
        {
            yield break;
        }

        var enemy = Opponent(color);
        var kingSide = color == PieceColor.White ? WhiteCanCastleKingSide : BlackCanCastleKingSide;
        var queenSide = color == PieceColor.White ? WhiteCanCastleQueenSide : BlackCanCastleQueenSide;
        if (!kingSide && !queenSide)
        {
            yield break;
        }
        if (IsSquareAttacked(from, enemy))
        {
            yield break;
        }

        if (kingSide &&
            _board[Square.Of(5, rank)] is null &&
            _board[Square.Of(6, rank)] is null &&
            _board[Square.Of(7, rank)] is { Type: PieceType.Rook } kr && kr.Color == color &&
            !IsSquareAttacked(Square.Of(5, rank), enemy) &&
            !IsSquareAttacked(Square.Of(6, rank), enemy))
        {
            yield return new Move(from, Square.Of(6, rank));
        }

        if (queenSide &&
            _board[Square.Of(3, rank)] is null &&
            _board[Square.Of(2, rank)] is null &&
            _board[Square.Of(1, rank)] is null &&
            _board[Square.Of(0, rank)] is { Type: PieceType.Rook } qr && qr.Color == color &&
            !IsSquareAttacked(Square.Of(3, rank), enemy) &&
            !IsSquareAttacked(Square.Of(2, rank), enemy))
        {
            yield return new Move(from, Square.Of(2, rank));
        }
    }

    private Position ApplyUnchecked(Move move)
    {
        var board = (Piece?[])_board.Clone();
        var piece = board[move.From] ?? throw new InvalidOperationException("No piece on the from square.");
        var captured = board[move.To];
        var isEnPassant = piece.Type == PieceType.Pawn && move.To == EnPassantSquare &&
                          Square.File(move.From) != Square.File(move.To) && captured is null;

        board[move.From] = null;
        board[move.To] = move.Promotion is { } promo ? new Piece(promo, piece.Color) : piece;

        if (isEnPassant)
        {
            board[Square.Of(Square.File(move.To), Square.Rank(move.From))] = null;
        }

        if (piece.Type == PieceType.King && Math.Abs(Square.File(move.To) - Square.File(move.From)) == 2)
        {
            var rank = Square.Rank(move.From);
            var kingSide = Square.File(move.To) == 6;
            var rookFrom = Square.Of(kingSide ? 7 : 0, rank);
            var rookTo = Square.Of(kingSide ? 5 : 3, rank);
            board[rookTo] = board[rookFrom];
            board[rookFrom] = null;
        }

        var wk = WhiteCanCastleKingSide;
        var wq = WhiteCanCastleQueenSide;
        var bk = BlackCanCastleKingSide;
        var bq = BlackCanCastleQueenSide;

        if (piece.Type == PieceType.King)
        {
            if (piece.Color == PieceColor.White) { wk = false; wq = false; }
            else { bk = false; bq = false; }
        }
        if (move.From == Square.Parse("h1") || move.To == Square.Parse("h1")) wk = false;
        if (move.From == Square.Parse("a1") || move.To == Square.Parse("a1")) wq = false;
        if (move.From == Square.Parse("h8") || move.To == Square.Parse("h8")) bk = false;
        if (move.From == Square.Parse("a8") || move.To == Square.Parse("a8")) bq = false;

        var newEnPassant = -1;
        if (piece.Type == PieceType.Pawn && Math.Abs(Square.Rank(move.To) - Square.Rank(move.From)) == 2)
        {
            newEnPassant = Square.Of(Square.File(move.From), (Square.Rank(move.From) + Square.Rank(move.To)) / 2);
        }

        var resetClock = piece.Type == PieceType.Pawn || captured is not null || isEnPassant;
        return new Position(
            board,
            Opponent(SideToMove),
            wk, wq, bk, bq,
            newEnPassant,
            resetClock ? 0 : HalfmoveClock + 1,
            SideToMove == PieceColor.Black ? FullmoveNumber + 1 : FullmoveNumber);
    }

    private bool RayHits(int file, int rank, (int df, int dr)[] steps, PieceColor by, PieceType slider)
    {
        foreach (var (df, dr) in steps)
        {
            var f = file + df;
            var r = rank + dr;
            while (IsOnBoard(f, r))
            {
                if (_board[Square.Of(f, r)] is { } p)
                {
                    if (p.Color == by && (p.Type == slider || p.Type == PieceType.Queen))
                    {
                        return true;
                    }
                    break;
                }
                f += df;
                r += dr;
            }
        }
        return false;
    }

    private int FindKing(PieceColor color)
    {
        for (var i = 0; i < 64; i++)
        {
            if (_board[i] is { Type: PieceType.King } k && k.Color == color)
            {
                return i;
            }
        }
        return -1;
    }

    private static bool IsOnBoard(int file, int rank) => file is >= 0 and < 8 && rank is >= 0 and < 8;

    private static PieceColor Opponent(PieceColor color) =>
        color == PieceColor.White ? PieceColor.Black : PieceColor.White;
}
