using ChessKingdom.Core;
using Godot;

namespace ChessKingdom.Game;

/// <summary>
/// Builds turned-wood Staunton-style pieces in code: each body is a profile curve spun around the
/// vertical axis (a lathe), with a few extra parts (rook battlements, king's cross, queen's crown balls,
/// bishop's slit) and an extruded outline for the knight's head. Also makes the procedural wood materials.
/// </summary>
public static class PieceMeshes
{
    private static readonly Dictionary<PieceType, ArrayMesh> BodyCache = new();
    private static ArrayMesh? _knightHead;

    // ----- Materials -----

    /// <summary>A wood look from a noise texture stretched into grain, between two tones.</summary>
    public static StandardMaterial3D Wood(Color light, Color dark, float roughness, Vector2 grainScale, int seed)
    {
        var noise = new FastNoiseLite
        {
            NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex,
            Frequency = 0.012f,
            Seed = seed,
            FractalOctaves = 3,
        };
        var ramp = new Gradient
        {
            Colors = new[] { dark, light, light.Lerp(dark, 0.35f) },
            Offsets = new[] { 0f, 0.55f, 1f },
        };
        var texture = new NoiseTexture2D
        {
            Noise = noise,
            Width = 256,
            Height = 256,
            Seamless = true,
            ColorRamp = ramp,
        };
        return new StandardMaterial3D
        {
            AlbedoTexture = texture,
            Uv1Scale = new Vector3(grainScale.X, grainScale.Y, 1f),
            Roughness = roughness,
            MetallicSpecular = 0.35f,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
    }

    // ----- Pieces -----

    public static Node3D Build(Piece piece, Material material, Material accent)
    {
        var root = new Node3D();
        root.AddChild(new MeshInstance3D { Mesh = Body(piece.Type), MaterialOverride = material });

        switch (piece.Type)
        {
            case PieceType.Rook:
                for (var i = 0; i < 6; i++)
                {
                    var angle = i * Mathf.Tau / 6f;
                    var merlon = new MeshInstance3D
                    {
                        Mesh = new BoxMesh { Size = new Vector3(0.13f, 0.12f, 0.16f) },
                        MaterialOverride = material,
                        Position = new Vector3(Mathf.Cos(angle) * 0.25f, 0.84f, Mathf.Sin(angle) * 0.25f),
                        Rotation = new Vector3(0f, -angle, 0f),
                    };
                    root.AddChild(merlon);
                }
                break;

            case PieceType.Bishop:
                root.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.025f, 0.16f, 0.1f) },
                    MaterialOverride = accent,
                    Position = new Vector3(0f, 0.93f, 0.17f),
                    RotationDegrees = new Vector3(0f, 0f, 35f),
                });
                break;

            case PieceType.Queen:
                for (var i = 0; i < 8; i++)
                {
                    var angle = i * Mathf.Tau / 8f;
                    root.AddChild(Sphere(0.045f, new Vector3(Mathf.Cos(angle) * 0.215f, 1.17f, Mathf.Sin(angle) * 0.215f), material));
                }
                root.AddChild(Sphere(0.075f, new Vector3(0f, 1.2f, 0f), material));
                break;

            case PieceType.King:
                root.AddChild(Box(new Vector3(0.075f, 0.28f, 0.075f), new Vector3(0f, 1.46f, 0f), material));
                root.AddChild(Box(new Vector3(0.21f, 0.075f, 0.075f), new Vector3(0f, 1.49f, 0f), material));
                break;

            case PieceType.Knight:
                root.AddChild(new MeshInstance3D { Mesh = KnightHead(), MaterialOverride = material });
                break;
        }
        return root;
    }

    private static MeshInstance3D Sphere(float radius, Vector3 position, Material material) => new()
    {
        Mesh = new SphereMesh { Radius = radius, Height = radius * 2f, RadialSegments = 16, Rings = 8 },
        MaterialOverride = material,
        Position = position,
    };

    private static MeshInstance3D Box(Vector3 size, Vector3 position, Material material) => new()
    {
        Mesh = new BoxMesh { Size = size },
        MaterialOverride = material,
        Position = position,
    };

    // ----- Lathe bodies -----

    // Shared foot: a wide base with a rounded edge and a collar that the body rises from.
    private static readonly Vector2[] Foot =
    {
        new(0f, 0f), new(0.35f, 0f), new(0.375f, 0.03f), new(0.355f, 0.07f), new(0.3f, 0.1f),
        new(0.3f, 0.12f), new(0.24f, 0.15f),
    };

    private static IEnumerable<Vector2> Profile(PieceType type) => type switch
    {
        PieceType.Pawn => Foot.Concat(new Vector2[]
        {
            new(0.15f, 0.26f), new(0.12f, 0.42f), new(0.17f, 0.46f), new(0.2f, 0.5f), new(0.16f, 0.54f),
            new(0.1f, 0.57f), new(0.12f, 0.62f), new(0.17f, 0.69f), new(0.175f, 0.77f), new(0.14f, 0.83f),
            new(0.07f, 0.87f), new(0f, 0.88f),
        }),
        PieceType.Rook => Foot.Concat(new Vector2[]
        {
            new(0.2f, 0.24f), new(0.18f, 0.5f), new(0.21f, 0.6f), new(0.31f, 0.65f), new(0.31f, 0.65f),
            new(0.31f, 0.78f), new(0.27f, 0.78f), new(0.24f, 0.78f), new(0.24f, 0.72f), new(0.0f, 0.72f),
        }),
        PieceType.Knight => Foot.Concat(new Vector2[]
        {
            new(0.2f, 0.25f), new(0.18f, 0.34f), new(0.22f, 0.38f), new(0.2f, 0.4f), new(0f, 0.4f),
        }),
        PieceType.Bishop => Foot.Concat(new Vector2[]
        {
            new(0.15f, 0.28f), new(0.11f, 0.5f), new(0.16f, 0.54f), new(0.2f, 0.58f), new(0.14f, 0.62f),
            new(0.12f, 0.66f), new(0.19f, 0.78f), new(0.2f, 0.9f), new(0.15f, 1.04f), new(0.07f, 1.13f),
            new(0.06f, 1.15f), new(0.08f, 1.18f), new(0.06f, 1.23f), new(0f, 1.24f),
        }),
        PieceType.Queen => Foot.Concat(new Vector2[]
        {
            new(0.17f, 0.3f), new(0.11f, 0.62f), new(0.16f, 0.68f), new(0.22f, 0.72f), new(0.14f, 0.76f),
            new(0.12f, 0.82f), new(0.19f, 0.98f), new(0.25f, 1.12f), new(0.25f, 1.14f), new(0.2f, 1.14f),
            new(0.0f, 1.12f),
        }),
        _ => Foot.Concat(new Vector2[]
        {
            new(0.18f, 0.3f), new(0.12f, 0.66f), new(0.17f, 0.72f), new(0.23f, 0.76f), new(0.15f, 0.8f),
            new(0.13f, 0.86f), new(0.2f, 1.02f), new(0.24f, 1.18f), new(0.24f, 1.22f), new(0.18f, 1.24f),
            new(0f, 1.22f),
        }),
    };

    private static ArrayMesh Body(PieceType type)
    {
        if (!BodyCache.TryGetValue(type, out var mesh))
        {
            mesh = Lathe(Profile(type).ToList());
            BodyCache[type] = mesh;
        }
        return mesh;
    }

    /// <summary>Spins a (radius, height) profile around the vertical axis into a smooth-shaded mesh.</summary>
    private static ArrayMesh Lathe(List<Vector2> control, int segments = 40, int samples = 5)
    {
        var profile = Smooth(control, samples);
        var normals = new List<Vector2>();
        for (var i = 0; i < profile.Count; i++)
        {
            var tangent = profile[Math.Min(i + 1, profile.Count - 1)] - profile[Math.Max(i - 1, 0)];
            normals.Add(tangent.LengthSquared() < 1e-9f ? Vector2.Up : new Vector2(tangent.Y, -tangent.X).Normalized());
        }

        var maxHeight = profile.Max(p => p.Y);
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);

        Vector3 Pos(int i, int j) => new(profile[i].X * Mathf.Cos(j * Mathf.Tau / segments), profile[i].Y, profile[i].X * Mathf.Sin(j * Mathf.Tau / segments));
        Vector3 Nrm(int i, int j) => new(normals[i].X * Mathf.Cos(j * Mathf.Tau / segments), normals[i].Y, normals[i].X * Mathf.Sin(j * Mathf.Tau / segments));

        void Vertex(int i, int j)
        {
            st.SetNormal(Nrm(i, j));
            st.SetUV(new Vector2(j / (float)segments, profile[i].Y / maxHeight));
            st.AddVertex(Pos(i, j));
        }

        for (var j = 0; j < segments; j++)
        {
            for (var i = 0; i < profile.Count - 1; i++)
            {
                // Two triangles per quad, wound so the face points outward (checked against the normal).
                AddTriangle(st, Vertex, Pos, Nrm, (i, j), (i, j + 1), (i + 1, j));
                AddTriangle(st, Vertex, Pos, Nrm, (i + 1, j), (i, j + 1), (i + 1, j + 1));
            }
        }
        return st.Commit();
    }

    private static void AddTriangle(
        SurfaceTool st,
        Action<int, int> vertex,
        Func<int, int, Vector3> pos,
        Func<int, int, Vector3> normal,
        (int i, int j) a,
        (int i, int j) b,
        (int i, int j) c)
    {
        var faceNormal = (pos(b.i, b.j) - pos(a.i, a.j)).Cross(pos(c.i, c.j) - pos(a.i, a.j));
        var wanted = normal(a.i, a.j) + normal(b.i, b.j) + normal(c.i, c.j);
        // Godot treats clockwise triangles as front faces, so the cross product must point against the normal.
        if (faceNormal.Dot(wanted) > 0f)
        {
            (b, c) = (c, b);
        }
        vertex(a.i, a.j);
        vertex(b.i, b.j);
        vertex(c.i, c.j);
    }

    /// <summary>Catmull-Rom smoothing; repeating a point keeps a crisp edge there.</summary>
    private static List<Vector2> Smooth(List<Vector2> points, int samples)
    {
        var result = new List<Vector2> { points[0] };
        for (var i = 0; i < points.Count - 1; i++)
        {
            var p0 = points[Math.Max(i - 1, 0)];
            var p1 = points[i];
            var p2 = points[i + 1];
            var p3 = points[Math.Min(i + 2, points.Count - 1)];
            if (p1.DistanceSquaredTo(p2) < 1e-8f)
            {
                continue;
            }
            for (var s = 1; s <= samples; s++)
            {
                var t = s / (float)samples;
                var t2 = t * t;
                var t3 = t2 * t;
                var point = 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
                result.Add(new Vector2(Mathf.Max(point.X, 0f), point.Y));
            }
        }
        return result;
    }

    // ----- Knight head -----

    /// <summary>Ear-clipping triangulation of a simple polygon; returns vertex indices, three per triangle.</summary>
    public static int[] Triangulate(Vector2[] polygon)
    {
        var area = 0f;
        for (var i = 0; i < polygon.Length; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Length];
            area += a.X * b.Y - b.X * a.Y;
        }

        var remaining = Enumerable.Range(0, polygon.Length).ToList();
        if (area < 0f)
        {
            remaining.Reverse();
        }

        var result = new List<int>();
        var guard = 0;
        while (remaining.Count > 3 && guard++ < 1000)
        {
            var clipped = false;
            for (var i = 0; i < remaining.Count; i++)
            {
                var prev = remaining[(i + remaining.Count - 1) % remaining.Count];
                var current = remaining[i];
                var next = remaining[(i + 1) % remaining.Count];
                var a = polygon[prev];
                var b = polygon[current];
                var c = polygon[next];

                if ((b - a).Cross(c - b) <= 0f)
                {
                    continue; // reflex or flat corner, not an ear
                }

                var containsOther = false;
                foreach (var other in remaining)
                {
                    if (other == prev || other == current || other == next)
                    {
                        continue;
                    }
                    if (InsideTriangle(polygon[other], a, b, c))
                    {
                        containsOther = true;
                        break;
                    }
                }
                if (containsOther)
                {
                    continue;
                }

                result.Add(prev);
                result.Add(current);
                result.Add(next);
                remaining.RemoveAt(i);
                clipped = true;
                break;
            }
            if (!clipped)
            {
                break;
            }
        }

        if (remaining.Count == 3)
        {
            result.AddRange(remaining);
        }
        return result.ToArray();
    }

    private static bool InsideTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        var d1 = (b - a).Cross(p - a);
        var d2 = (c - b).Cross(p - b);
        var d3 = (a - c).Cross(p - c);
        return d1 >= 0f && d2 >= 0f && d3 >= 0f;
    }

    /// <summary>A horse-head silhouette (z forward, y up) extruded sideways into a solid with smooth sides.</summary>
    private static ArrayMesh KnightHead()
    {
        if (_knightHead is not null)
        {
            return _knightHead;
        }

        var outline = KnightOutline;
        const float half = 0.115f;
        return BuildKnightHead(outline, half);
    }

    public static readonly Vector2[] KnightOutline =
    {
            new(-0.2f, 0.36f), new(-0.24f, 0.55f), new(-0.2f, 0.78f), new(-0.14f, 0.98f), new(-0.08f, 1.1f),
            new(-0.03f, 1.12f), new(0.0f, 1.0f), new(0.1f, 1.0f), new(0.22f, 0.88f), new(0.33f, 0.74f),
            new(0.37f, 0.66f), new(0.35f, 0.58f), new(0.26f, 0.57f), new(0.12f, 0.6f), new(0.1f, 0.5f),
            new(0.18f, 0.4f),
    };

    private static ArrayMesh BuildKnightHead(Vector2[] outline, float half)
    {
        var area = 0f;
        for (var i = 0; i < outline.Length; i++)
        {
            var a = outline[i];
            var b = outline[(i + 1) % outline.Length];
            area += a.X * b.Y - b.X * a.Y;
        }
        var counterClockwise = area > 0f;

        var edgeNormals = new Vector2[outline.Length];
        for (var i = 0; i < outline.Length; i++)
        {
            var edge = outline[(i + 1) % outline.Length] - outline[i];
            var n = new Vector2(edge.Y, -edge.X).Normalized();
            edgeNormals[i] = counterClockwise ? n : -n;
        }

        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);

        Vector3 P(Vector2 o, float x) => new(x, o.Y, o.X);

        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Vector3 na, Vector3 nb, Vector3 nc)
        {
            if ((b - a).Cross(c - a).Dot(outward) > 0f)
            {
                (b, c) = (c, b);
                (nb, nc) = (nc, nb);
            }
            st.SetNormal(na); st.AddVertex(a);
            st.SetNormal(nb); st.AddVertex(b);
            st.SetNormal(nc); st.AddVertex(c);
        }

        var triangles = Triangulate(outline);
        for (var t = 0; t + 2 < triangles.Length; t += 3)
        {
            foreach (var side in new[] { 1f, -1f })
            {
                var normal = new Vector3(side, 0f, 0f);
                Tri(P(outline[triangles[t]], side * half), P(outline[triangles[t + 1]], side * half), P(outline[triangles[t + 2]], side * half),
                    normal, normal, normal, normal);
            }
        }

        for (var i = 0; i < outline.Length; i++)
        {
            var j = (i + 1) % outline.Length;
            var prev = (i + outline.Length - 1) % outline.Length;
            Vector3 Smoothed(int vertex, int before, int after)
            {
                var n = (edgeNormals[before] + edgeNormals[after]).Normalized();
                return new Vector3(0f, n.Y, n.X);
            }
            var ni = Smoothed(i, prev, i);
            var nj = Smoothed(j, i, j);
            var outward = new Vector3(0f, edgeNormals[i].Y, edgeNormals[i].X);

            var a0 = P(outline[i], -half);
            var a1 = P(outline[i], half);
            var b0 = P(outline[j], -half);
            var b1 = P(outline[j], half);
            Tri(a0, a1, b0, outward, ni, ni, nj);
            Tri(b0, a1, b1, outward, nj, ni, nj);
        }

        _knightHead = st.Commit();
        return _knightHead;
    }
}
