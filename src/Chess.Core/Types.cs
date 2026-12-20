namespace ChessKingdom.Core;

public enum PieceColor { White, Black }

public enum PieceType { Pawn, Knight, Bishop, Rook, Queen, King }

public readonly record struct Piece(PieceType Type, PieceColor Color)
{
    public char ToFenChar()
    {
        var c = Type switch
        {
            PieceType.Pawn => 'p',
            PieceType.Knight => 'n',
            PieceType.Bishop => 'b',
            PieceType.Rook => 'r',
            PieceType.Queen => 'q',
            _ => 'k',
        };
        return Color == PieceColor.White ? char.ToUpperInvariant(c) : c;
    }

    public static Piece FromFenChar(char c)
    {
        var color = char.IsUpper(c) ? PieceColor.White : PieceColor.Black;
        var type = char.ToLowerInvariant(c) switch
        {
            'p' => PieceType.Pawn,
            'n' => PieceType.Knight,
            'b' => PieceType.Bishop,
            'r' => PieceType.Rook,
            'q' => PieceType.Queen,
            'k' => PieceType.King,
            _ => throw new FormatException($"Unknown piece character '{c}'."),
        };
        return new Piece(type, color);
    }
}

/// <summary>Squares are numbered 0..63 with a1 = 0, b1 = 1, ... h8 = 63.</summary>
public static class Square
{
    public static int Of(int file, int rank) => rank * 8 + file;
    public static int File(int square) => square & 7;
    public static int Rank(int square) => square >> 3;

    public static string Name(int square) => $"{(char)('a' + File(square))}{Rank(square) + 1}";

    public static int Parse(string name)
    {
        if (name.Length != 2 || name[0] < 'a' || name[0] > 'h' || name[1] < '1' || name[1] > '8')
        {
            throw new FormatException($"Invalid square '{name}'.");
        }
        return Of(name[0] - 'a', name[1] - '1');
    }
}

public readonly record struct Move(int From, int To, PieceType? Promotion = null)
{
    public override string ToString() =>
        Square.Name(From) + Square.Name(To) +
        (Promotion switch
        {
            PieceType.Knight => "n",
            PieceType.Bishop => "b",
            PieceType.Rook => "r",
            PieceType.Queen => "q",
            _ => string.Empty,
        });
}

public enum GameStatus
{
    InProgress,
    Check,
    Checkmate,
    Stalemate,
    DrawFiftyMoves,
    DrawInsufficientMaterial,
}
