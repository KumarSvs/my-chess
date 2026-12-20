using ChessKingdom.Game;

namespace ChessKingdom.Core.Tests;

public class PieceMeshTests
{
    [Fact]
    public void Knight_outline_triangulates_into_a_full_cover()
    {
        var outline = PieceMeshes.KnightOutline;
        var triangles = PieceMeshes.Triangulate(outline);
        Assert.Equal((outline.Length - 2) * 3, triangles.Length);

        double polygonArea = 0;
        for (var i = 0; i < outline.Length; i++)
        {
            var a = outline[i];
            var b = outline[(i + 1) % outline.Length];
            polygonArea += a.X * b.Y - b.X * a.Y;
        }
        polygonArea = Math.Abs(polygonArea) / 2;

        double trianglesArea = 0;
        for (var t = 0; t < triangles.Length; t += 3)
        {
            var a = outline[triangles[t]];
            var b = outline[triangles[t + 1]];
            var c = outline[triangles[t + 2]];
            trianglesArea += Math.Abs((b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y)) / 2;
        }
        Assert.Equal(polygonArea, trianglesArea, 4);
    }
}
