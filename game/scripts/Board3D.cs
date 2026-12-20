using ChessKingdom.Core;
using Godot;
using ChessPosition = ChessKingdom.Core.Position;

namespace ChessKingdom.Game;

/// <summary>
/// The 3D world: meadow, board, lights, camera and the 3D chess pieces. It only shows what it is told
/// to show (a position, a selection, the lesson hero); the rules and lesson logic live in <see cref="Main"/>.
/// </summary>
public partial class Board3D : Node3D
{
    // Camera tuning. Larger pitch looks more from above; larger distance shows more of the scene.
    // The distance is worked out automatically so the whole board (with its letters and numbers) fits
    // in the left part of the screen; the pitch is the angle you look down at the board.
    private const float CameraPitchDegrees = 58f;
    private const float CameraFov = 34f;
    private const float BoardScreenCenterX = 0.31f; // where the board centre sits across the screen (0 = left, 1 = right)
    private const float BoardWidthWithLabels = 10.6f; // world units across the near edge, including labels
    private const float BoardHeightWithPieces = 11.5f; // world units top to bottom on screen, including piece heights
    private const float PieceScale = 1.35f;

    private const float MoveSeconds = 0.3f;
    private const float PickPlaneHeight = 0.4f;
    private const float DragHeight = 0.9f;

    private static readonly Color LightSquare = new(0.8f, 0.7f, 0.5f);
    private static readonly Color DarkSquare = new(0.5f, 0.31f, 0.18f);

    private Camera3D _camera = null!;
    private Node3D _pieces = null!;
    private readonly Dictionary<int, Node3D> _pieceNodes = new();

    private MeshInstance3D _selectionMarker = null!;
    private readonly List<MeshInstance3D> _targetMarkers = new();
    private readonly List<MeshInstance3D> _heroRings = new();
    private int _selected = -1;
    private int[] _heroSquares = Array.Empty<int>();
    private int _targetCount;
    private int _heroCount;

    private StandardMaterial3D _whiteMaterial = null!;
    private StandardMaterial3D _blackMaterial = null!;

    private bool _flat;
    private ChessPosition? _lastPosition;
    private readonly Dictionary<Piece, Texture2D> _flatTextures = new();

    public Camera3D Camera => _camera;

    /// <summary>True when showing the flat top-down "2D" view.</summary>
    public bool Flat => _flat;

    /// <summary>Switches between the angled 3D view and the flat top-down 2D view.</summary>
    public void SetFlat(bool flat)
    {
        _flat = flat;
        _camera.Projection = flat ? Camera3D.ProjectionType.Orthogonal : Camera3D.ProjectionType.Perspective;
        UpdateCamera();
        if (_lastPosition is not null)
        {
            ShowPosition(_lastPosition);
        }
    }

    /// <summary>Where a name bubble should point for a piece: above it in 3D, just above its square in 2D.</summary>
    public Vector3 TagPoint(int square) =>
        SquareCenter(square) + (_flat ? new Vector3(0f, 0.1f, -0.75f) : new Vector3(0f, 1.75f, 0f));

    public override void _Ready()
    {
        _whiteMaterial = Lit(new Color(0.74f, 0.74f, 0.8f), 0.6f);
        _blackMaterial = Lit(new Color(0.3f, 0.25f, 0.55f), 0.6f);

        BuildEnvironment();
        BuildBoard();

        _pieces = new Node3D { Name = "Pieces" };
        AddChild(_pieces);

        _selectionMarker = Marker(0.96f, 0.02f, new Color(1f, 0.9f, 0.2f, 0.55f), square: true);
        _selectionMarker.Visible = false;
        AddChild(_selectionMarker);

        for (var i = 0; i < 40; i++)
        {
            var dot = Marker(0.2f, 0.03f, new Color(0.2f, 0.85f, 0.4f, 0.9f), square: false);
            dot.Visible = false;
            AddChild(dot);
            _targetMarkers.Add(dot);
        }
        for (var i = 0; i < 4; i++)
        {
            var ring = Marker(0.5f, 0.02f, new Color(1f, 0.8f, 0.1f, 0.6f), square: false);
            ring.Visible = false;
            AddChild(ring);
            _heroRings.Add(ring);
        }
    }

    public override void _Process(double delta)
    {
        UpdateCamera();

        var pulse = 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() / 250f);
        for (var i = 0; i < _targetCount; i++)
        {
            var s = 1f + 0.15f * pulse;
            _targetMarkers[i].Scale = new Vector3(s, 1f, s);
        }
        for (var i = 0; i < _heroCount; i++)
        {
            var s = 1f + 0.12f * pulse;
            _heroRings[i].Scale = new Vector3(s, 1f, s);
        }
    }

    // ----- Public API used by Main -----

    public Vector3 SquareCenter(int square) => new(Square.File(square) - 3.5f, 0f, 3.5f - Square.Rank(square));

    public Vector2 ToScreen(Vector3 world) => _camera.UnprojectPosition(world);

    /// <summary>The board square under a screen point, or -1.</summary>
    public int SquareAt(Vector2 screenPos)
    {
        if (!TryRay(screenPos, PickPlaneHeight, out var hit))
        {
            return -1;
        }
        var file = (int)Mathf.Floor(hit.X + 4f);
        var rank = (int)Mathf.Floor(4f - hit.Z);
        return file is < 0 or > 7 || rank is < 0 or > 7 ? -1 : Square.Of(file, rank);
    }

    /// <summary>Rebuilds the pieces for a position. A piece that just moved slides and hops to its square.</summary>
    public void ShowPosition(ChessPosition position, int animFrom = -1, int animTo = -1)
    {
        _lastPosition = position;
        foreach (var child in _pieces.GetChildren())
        {
            child.QueueFree();
        }
        _pieceNodes.Clear();

        for (var square = 0; square < 64; square++)
        {
            if (position.PieceAt(square) is not { } piece)
            {
                continue;
            }
            var node = BuildPiece(piece);
            node.Position = SquareCenter(square);
            _pieces.AddChild(node);
            _pieceNodes[square] = node;

            if (square == animTo && animFrom >= 0)
            {
                Hop(node, SquareCenter(animFrom), SquareCenter(animTo));
            }
        }
        SeatSelected();
    }

    public void SetSelection(int square, IReadOnlyList<Move> targets)
    {
        if (_selected >= 0 && _pieceNodes.TryGetValue(_selected, out var old))
        {
            old.Position = SquareCenter(_selected);
        }
        _selected = square;

        _selectionMarker.Visible = square >= 0;
        if (square >= 0)
        {
            _selectionMarker.Position = SquareCenter(square) + new Vector3(0f, 0.012f, 0f);
        }

        _targetCount = Math.Min(targets.Count, _targetMarkers.Count);
        for (var i = 0; i < _targetMarkers.Count; i++)
        {
            var visible = i < _targetCount;
            _targetMarkers[i].Visible = visible;
            if (visible)
            {
                _targetMarkers[i].Position = SquareCenter(targets[i].To) + new Vector3(0f, 0.02f, 0f);
            }
        }
        SeatSelected();
    }

    public void SetHeroes(IEnumerable<int> squares)
    {
        _heroSquares = squares.ToArray();
        _heroCount = Math.Min(_heroSquares.Length, _heroRings.Count);
        for (var i = 0; i < _heroRings.Count; i++)
        {
            var visible = i < _heroCount;
            _heroRings[i].Visible = visible;
            if (visible)
            {
                _heroRings[i].Position = SquareCenter(_heroSquares[i]) + new Vector3(0f, 0.015f, 0f);
            }
        }
    }

    /// <summary>Carries the selected piece along under the finger.</summary>
    public void DragTo(Vector2 screenPos)
    {
        if (_selected >= 0 && _pieceNodes.TryGetValue(_selected, out var node) && TryRay(screenPos, DragHeight, out var hit))
        {
            node.Position = new Vector3(hit.X, DragHeight, hit.Z);
        }
    }

    public void EndDrag() => SeatSelected();

    /// <summary>A little happy bounce for a piece, used when a lesson step is done.</summary>
    public void Celebrate(int square)
    {
        if (!_pieceNodes.TryGetValue(square, out var node))
        {
            return;
        }
        var baseScale = node.Scale;
        var tween = node.CreateTween();
        for (var i = 0; i < 3; i++)
        {
            tween.TweenProperty(node, "scale", baseScale * 1.3f, 0.18);
            tween.TweenProperty(node, "scale", baseScale, 0.18);
        }
    }

    public void Wobble(int square)
    {
        if (!_pieceNodes.TryGetValue(square, out var node))
        {
            return;
        }
        var tween = node.CreateTween();
        tween.TweenProperty(node, "rotation:z", 0.25f, 0.05);
        tween.TweenProperty(node, "rotation:z", -0.25f, 0.1);
        tween.TweenProperty(node, "rotation:z", 0.15f, 0.08);
        tween.TweenProperty(node, "rotation:z", 0f, 0.05);
    }

    // ----- Setup -----

    private void BuildEnvironment()
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.55f, 0.78f, 0.93f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(1f, 1f, 1f),
            AmbientLightEnergy = 0.3f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        AddChild(new WorldEnvironment { Environment = env });

        // Key light from the front-left with soft shadows, plus a weak fill from the other side
        // so shaded sides of pieces keep their form instead of going flat.
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-48f, -28f, 0f),
            LightEnergy = 0.7f,
            ShadowEnabled = true,
            ShadowBlur = 1.5f,
            ShadowBias = 0.03f,
            ShadowNormalBias = 1.5f,
            DirectionalShadowMaxDistance = 28f,
        });
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-30f, 150f, 0f),
            LightEnergy = 0.25f,
            ShadowEnabled = false,
        });

        _camera = new Camera3D { Fov = CameraFov, Current = true };
        AddChild(_camera);
        UpdateCamera();

        var meadow = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(80f, 80f) },
            MaterialOverride = Lit(new Color(0.3f, 0.5f, 0.26f), 1f),
            Position = new Vector3(0f, -0.35f, 0f),
        };
        AddChild(meadow);
    }

    private void UpdateCamera()
    {
        var size = GetViewport().GetVisibleRect().Size;
        var aspect = size.Y > 0 ? size.X / size.Y : 16f / 9f;

        if (_flat)
        {
            var boardFraction = 2f * BoardScreenCenterX * 0.96f;
            var viewHeight = Mathf.Max(BoardWidthWithLabels / boardFraction / aspect, 9.8f);
            _camera.Size = viewHeight;
            _camera.Position = new Vector3((0.5f - BoardScreenCenterX) * viewHeight * aspect, 20f, 0f);
            _camera.RotationDegrees = new Vector3(-90f, 0f, 0f);
            return;
        }

        var tanHalf = Mathf.Tan(Mathf.DegToRad(CameraFov / 2f));
        var pitch = Mathf.DegToRad(CameraPitchDegrees);

        // Distance so the near edge (with labels) fits in the board's share of the screen width,
        // and the board with its pieces fits the screen height.
        var boardShare = 2f * BoardScreenCenterX * 0.96f;
        var depthForWidth = BoardWidthWithLabels / boardShare / (2f * tanHalf * aspect);
        var distanceForWidth = depthForWidth + 4.3f * Mathf.Cos(pitch);
        var distanceForHeight = BoardHeightWithPieces / (2f * tanHalf);
        var distance = Mathf.Max(distanceForWidth, distanceForHeight);

        var viewWidth = 2f * distance * tanHalf * aspect;
        var shift = (0.5f - BoardScreenCenterX) * viewWidth;

        _camera.Position = new Vector3(shift, distance * Mathf.Sin(pitch), distance * Mathf.Cos(pitch));
        _camera.RotationDegrees = new Vector3(-CameraPitchDegrees, 0f, 0f);
    }

    private void BuildBoard()
    {
        var frame = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(8.7f, 0.3f, 8.7f) },
            MaterialOverride = Lit(new Color(0.32f, 0.2f, 0.12f), 0.6f),
            Position = new Vector3(0f, -0.17f, 0f),
        };
        AddChild(frame);

        var lightMaterial = Lit(LightSquare, 0.7f);
        var darkMaterial = Lit(DarkSquare, 0.7f);
        for (var square = 0; square < 64; square++)
        {
            var isLight = (Square.File(square) + Square.Rank(square)) % 2 == 1;
            var tile = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(1f, 0.2f, 1f) },
                MaterialOverride = isLight ? lightMaterial : darkMaterial,
                Position = SquareCenter(square) + new Vector3(0f, -0.1f, 0f),
            };
            AddChild(tile);
        }
    }

    // ----- Pieces -----

    private Node3D BuildPiece(Piece piece)
    {
        if (_flat)
        {
            return BuildFlatPiece(piece);
        }

        var root = new Node3D { Scale = new Vector3(PieceScale, PieceScale, PieceScale) };
        var white = piece.Color == PieceColor.White;
        var body = white ? _whiteMaterial : _blackMaterial;

        AddCylinder(root, 0.34f, 0.32f, 0.1f, 0f, body);
        AddCylinder(root, 0.26f, 0.22f, 0.08f, 0.1f, body);

        switch (piece.Type)
        {
            case PieceType.Pawn:
                AddCylinder(root, 0.2f, 0.1f, 0.38f, 0.18f, body);
                AddCylinder(root, 0.17f, 0.17f, 0.06f, 0.54f, body);
                AddSphere(root, 0.17f, 0.72f, body);
                break;

            case PieceType.Rook:
                AddCylinder(root, 0.24f, 0.2f, 0.5f, 0.18f, body);
                AddCylinder(root, 0.27f, 0.27f, 0.12f, 0.68f, body);
                foreach (var (x, z) in new[] { (-0.15f, -0.15f), (0.15f, -0.15f), (-0.15f, 0.15f), (0.15f, 0.15f) })
                {
                    AddBox(root, new Vector3(0.1f, 0.12f, 0.1f), new Vector3(x, 0.86f, z), body);
                }
                break;

            case PieceType.Bishop:
                AddCylinder(root, 0.2f, 0.1f, 0.4f, 0.18f, body);
                AddCylinder(root, 0.16f, 0.16f, 0.05f, 0.58f, body);
                AddSphere(root, 0.17f, 0.8f, body, new Vector3(1f, 1.35f, 1f));
                AddSphere(root, 0.05f, 1.05f, body);
                break;

            case PieceType.Knight:
                AddCylinder(root, 0.22f, 0.15f, 0.4f, 0.18f, body);
                AddBox(root, new Vector3(0.2f, 0.5f, 0.2f), new Vector3(0f, 0.62f, -0.02f), body);
                AddBox(root, new Vector3(0.22f, 0.22f, 0.4f), new Vector3(0f, 0.84f, 0.12f), body);
                AddBox(root, new Vector3(0.17f, 0.14f, 0.2f), new Vector3(0f, 0.78f, 0.34f), body);
                AddBox(root, new Vector3(0.06f, 0.4f, 0.14f), new Vector3(0f, 0.72f, -0.16f), body);
                AddBox(root, new Vector3(0.05f, 0.12f, 0.05f), new Vector3(-0.06f, 1.02f, 0f), body);
                AddBox(root, new Vector3(0.05f, 0.12f, 0.05f), new Vector3(0.06f, 1.02f, 0f), body);
                break;

            case PieceType.Queen:
                AddCylinder(root, 0.24f, 0.12f, 0.6f, 0.18f, body);
                AddCylinder(root, 0.18f, 0.26f, 0.14f, 0.78f, body);
                for (var i = 0; i < 6; i++)
                {
                    var angle = i * Mathf.Tau / 6f;
                    AddSphere(root, 0.05f, 0.96f, body, null, new Vector3(Mathf.Cos(angle) * 0.22f, 0f, Mathf.Sin(angle) * 0.22f));
                }
                AddSphere(root, 0.08f, 1.0f, body);
                break;

            default:
                AddCylinder(root, 0.24f, 0.13f, 0.62f, 0.18f, body);
                AddCylinder(root, 0.15f, 0.24f, 0.14f, 0.8f, body);
                AddBox(root, new Vector3(0.08f, 0.32f, 0.08f), new Vector3(0f, 1.12f, 0f), body);
                AddBox(root, new Vector3(0.24f, 0.08f, 0.08f), new Vector3(0f, 1.16f, 0f), body);
                break;
        }
        return root;
    }

    /// <summary>The 2D view's piece: the flat illustration lying on the board, facing the top-down camera.</summary>
    private Node3D BuildFlatPiece(Piece piece)
    {
        if (!_flatTextures.TryGetValue(piece, out var texture))
        {
            var color = piece.Color == PieceColor.White ? "w" : "b";
            var kind = piece.Type switch
            {
                PieceType.Pawn => "p",
                PieceType.Knight => "n",
                PieceType.Bishop => "b",
                PieceType.Rook => "r",
                PieceType.Queen => "q",
                _ => "k",
            };
            texture = GD.Load<Texture2D>($"res://art/pieces/{color}{kind}.svg");
            _flatTextures[piece] = texture;
        }

        var root = new Node3D();
        root.AddChild(new Sprite3D
        {
            Texture = texture,
            PixelSize = 1.0f / texture.GetWidth(),
            Shaded = false,
            RotationDegrees = new Vector3(-90f, 0f, 0f),
            Position = new Vector3(0f, 0.05f, 0f),
        });
        return root;
    }

    private static void AddCylinder(Node3D parent, float bottom, float top, float height, float y, Material material)
    {
        parent.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { BottomRadius = bottom, TopRadius = top, Height = height, RadialSegments = 24, Rings = 1 },
            MaterialOverride = material,
            Position = new Vector3(0f, y + height / 2f, 0f),
        });
    }

    private static void AddSphere(Node3D parent, float radius, float y, Material material, Vector3? scale = null, Vector3? offset = null)
    {
        parent.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = radius, Height = radius * 2f, RadialSegments = 24, Rings = 12 },
            MaterialOverride = material,
            Position = new Vector3(0f, y, 0f) + (offset ?? Vector3.Zero),
            Scale = scale ?? Vector3.One,
        });
    }

    private static void AddBox(Node3D parent, Vector3 size, Vector3 position, Material material)
    {
        parent.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            MaterialOverride = material,
            Position = position,
        });
    }

    private static StandardMaterial3D Lit(Color color, float roughness) =>
        new() { AlbedoColor = color, Roughness = roughness, MetallicSpecular = 0.3f };

    private MeshInstance3D Marker(float radius, float height, Color color, bool square)
    {
        var material = new StandardMaterial3D
        {
            AlbedoColor = color,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        Mesh mesh = square
            ? new BoxMesh { Size = new Vector3(radius, height, radius) }
            : new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = height, RadialSegments = 32, Rings = 1 };
        return new MeshInstance3D { Mesh = mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    // ----- Helpers -----

    private void SeatSelected()
    {
        if (_selected >= 0 && _pieceNodes.TryGetValue(_selected, out var node))
        {
            node.Position = SquareCenter(_selected) + new Vector3(0f, 0.14f, 0f);
        }
    }

    private void Hop(Node3D node, Vector3 from, Vector3 to)
    {
        node.Position = from;
        var tween = node.CreateTween();
        tween.TweenMethod(Callable.From<float>(t =>
        {
            var eased = 1f - Mathf.Pow(1f - t, 3f);
            node.Position = from.Lerp(to, eased) + new Vector3(0f, Mathf.Sin(t * Mathf.Pi) * 0.35f, 0f);
        }), 0f, 1f, MoveSeconds);
    }

    private bool TryRay(Vector2 screenPos, float height, out Vector3 hit)
    {
        var origin = _camera.ProjectRayOrigin(screenPos);
        var direction = _camera.ProjectRayNormal(screenPos);
        var point = new Plane(Vector3.Up, height).IntersectsRay(origin, direction);
        hit = point ?? Vector3.Zero;
        return point is not null;
    }
}
