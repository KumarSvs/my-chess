using ChessKingdom.Core;
using Godot;
using ChessPosition = ChessKingdom.Core.Position;

namespace ChessKingdom.Game;

/// <summary>
/// The whole first playable: a board that draws itself, tap or drag moves, a short Pawn Village
/// lesson narrated by Hoot, then free play. Pieces are placeholder shapes until real art lands.
/// </summary>
public partial class Main : Node2D
{
    private const float MoveSeconds = 0.25f;

    private static readonly Color Light = new(0.96f, 0.89f, 0.72f);
    private static readonly Color Dark = new(0.55f, 0.38f, 0.25f);
    private static readonly Color Backdrop = new(0.55f, 0.78f, 0.93f);
    private static readonly Color PanelColor = new(1f, 1f, 1f, 0.9f);
    private static readonly Color Ink = new(0.15f, 0.15f, 0.25f);

    private ChessPosition _position = ChessPosition.Start();
    private int _stepIndex = -1; // -1 = free play
    private int _selected = -1;
    private List<Move> _targets = new();
    private bool _dragging;
    private Vector2 _dragPos;
    private float _wobble;

    private int _animFrom = -1;
    private int _animTo = -1;
    private float _animT = 1f;

    private string _message = string.Empty;
    private Rect2 _boardRect;
    private Rect2 _restartButton;
    private Rect2 _freePlayButton;

    private readonly Dictionary<string, AudioStreamPlayer> _sfx = new();
    private bool _muted;
    private string _voice = string.Empty;
    private Rect2 _repeatButton;
    private Rect2 _muteButton;
    private Rect2 _voiceButton;

    public override void _Ready()
    {
        foreach (var name in new[] { "select", "move", "capture", "wrong", "success", "promote" })
        {
            var player = new AudioStreamPlayer { Stream = GD.Load<AudioStream>($"res://audio/{name}.wav") };
            AddChild(player);
            _sfx[name] = player;
        }

        _voicePlayer = new AudioStreamPlayer();
        _voicePlayer.Finished += PlayNextClip;
        AddChild(_voicePlayer);

        LoadVoices();

        StartLesson();
    }

    private static readonly string[] FemaleVoiceHints =
    {
        "female", "zira", "hazel", "susan", "aria", "jenny", "samantha", "karen", "moira",
        "tessa", "serena", "fiona", "libby", "sonia", "ava", "emma", "heera", "veena",
    };

    private readonly List<(string Name, string Id)> _voices = new();
    private int _voiceIndex;

    /// <summary>Finds English voices and starts on one that sounds female, since a girl's voice suits Hoot best.</summary>
    private void LoadVoices()
    {
        foreach (var voice in DisplayServer.TtsGetVoices())
        {
            var language = voice.TryGetValue("language", out var lang) ? lang.AsString() : string.Empty;
            if (!language.StartsWith("en", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            var name = voice.TryGetValue("name", out var n) ? n.AsString() : string.Empty;
            var id = voice.TryGetValue("id", out var i) ? i.AsString() : string.Empty;
            _voices.Add((name, id));
        }

        var preferred = _voices.FindIndex(v =>
            FemaleVoiceHints.Any(h => (v.Name + " " + v.Id).Contains(h, StringComparison.OrdinalIgnoreCase)));
        _voiceIndex = Math.Max(0, preferred);
        _voice = _voices.Count > 0 ? _voices[_voiceIndex].Id : string.Empty;
    }

    private void NextVoice()
    {
        if (_voices.Count == 0)
        {
            return;
        }
        _voiceIndex = (_voiceIndex + 1) % _voices.Count;
        _voice = _voices[_voiceIndex].Id;
        Speak("Hi, I'm Hoot! Do you like my voice?", Array.Empty<string>());
    }

    private void PlaySound(string name)
    {
        if (!_muted && _sfx.TryGetValue(name, out var player))
        {
            player.Play();
        }
    }

    /// <summary>Hoot talks: shows the words and reads them aloud with the device's text-to-speech.</summary>
    private void SetMessage(string text, bool speak = true, params string[] clipIds)
    {
        _message = text;
        _clipIds = clipIds;
        if (speak)
        {
            Speak(text, clipIds);
        }
    }

    private string[] _clipIds = Array.Empty<string>();
    private readonly Queue<AudioStream> _voiceQueue = new();
    private AudioStreamPlayer _voicePlayer = null!;

    /// <summary>
    /// Plays recorded clips (res://audio/voice/{id}.ogg, .mp3 or .wav) when every one of the line's
    /// clips exists, otherwise reads the text with the device's text-to-speech.
    /// </summary>
    private void Speak(string text, string[] clipIds)
    {
        if (_muted)
        {
            return;
        }

        DisplayServer.TtsStop();
        _voicePlayer.Stop();
        _voiceQueue.Clear();

        var clips = clipIds.Select(LoadClip).ToList();
        if (clips.Count > 0 && clips.All(c => c is not null))
        {
            foreach (var clip in clips)
            {
                _voiceQueue.Enqueue(clip!);
            }
            PlayNextClip();
        }
        else
        {
            DisplayServer.TtsSpeak(text, _voice, 90, 1.7f, 0.95f, 0, true);
        }
    }

    private void PlayNextClip()
    {
        if (_voiceQueue.Count > 0)
        {
            _voicePlayer.Stream = _voiceQueue.Dequeue();
            _voicePlayer.Play();
        }
    }

    private static AudioStream? LoadClip(string id)
    {
        foreach (var extension in new[] { "ogg", "mp3", "wav" })
        {
            var path = $"res://audio/voice/{id}.{extension}";
            if (ResourceLoader.Exists(path))
            {
                return GD.Load<AudioStream>(path);
            }
        }
        return null;
    }

    public override void _Process(double delta)
    {
        if (_animT < 1f)
        {
            _animT = Mathf.Min(1f, _animT + (float)delta / MoveSeconds);
        }
        if (_wobble > 0f)
        {
            _wobble = Mathf.Max(0f, _wobble - (float)delta);
        }
        QueueRedraw();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                if (button.Pressed) OnPress(button.Position); else OnRelease(button.Position);
                break;
            case InputEventMouseMotion motion when _dragging:
                _dragPos = motion.Position;
                break;
        }
    }

    // ----- Flow -----

    private void StartLesson()
    {
        _stepIndex = 0;
        LoadStep();
    }

    private void StartFreePlay()
    {
        _stepIndex = -1;
        _position = ChessPosition.Start();
        ClearSelection();
        SetMessage("Free play! Take turns moving. White goes first.", true, "free_play_start");
    }

    private void LoadStep()
    {
        var step = PawnVillage.Steps[_stepIndex];
        _position = ChessPosition.FromFen(step.Fen);
        ClearSelection();
        _animT = 1f;
        SetMessage(step.Text, true, $"step{_stepIndex + 1}");
    }

    private void ClearSelection()
    {
        _selected = -1;
        _targets = new List<Move>();
        _dragging = false;
    }

    // ----- Input -----

    private void OnPress(Vector2 pos)
    {
        if (_restartButton.HasPoint(pos)) { StartLesson(); return; }
        if (_freePlayButton.HasPoint(pos)) { StartFreePlay(); return; }
        if (_repeatButton.HasPoint(pos)) { Speak(_message, _clipIds); return; }
        if (_voiceButton.HasPoint(pos)) { NextVoice(); return; }
        if (_muteButton.HasPoint(pos))
        {
            _muted = !_muted;
            if (_muted) { DisplayServer.TtsStop(); _voicePlayer.Stop(); }
            return;
        }

        var square = SquareAt(pos);
        if (square < 0)
        {
            ClearSelection();
            return;
        }

        if (_selected >= 0 && TryPlay(square))
        {
            return;
        }

        if (CanPick(square))
        {
            _selected = square;
            _targets = MovesFrom(square);
            _dragging = true;
            _dragPos = pos;
            PlaySound("select");
        }
        else
        {
            if (_selected >= 0)
            {
                _wobble = 0.3f;
                PlaySound("wrong");
            }
            ClearSelection();
        }
    }

    private void OnRelease(Vector2 pos)
    {
        if (!_dragging)
        {
            return;
        }
        _dragging = false;
        var square = SquareAt(pos);
        if (square >= 0 && square != _selected)
        {
            if (!TryPlay(square))
            {
                _wobble = 0.3f;
                PlaySound("wrong");
            }
        }
    }

    private int CountPieces()
    {
        var count = 0;
        for (var square = 0; square < 64; square++)
        {
            if (_position.PieceAt(square) is not null) count++;
        }
        return count;
    }

    private bool CanPick(int square) =>
        _position.PieceAt(square) is { } piece &&
        piece.Color == _position.SideToMove &&
        MovesFrom(square).Count > 0;

    private List<Move> MovesFrom(int square)
    {
        if (_stepIndex >= 0 && !PawnVillage.Steps[_stepIndex].MovablePieces.Contains(Square.Name(square)))
        {
            return new List<Move>();
        }
        return _position.LegalMovesFrom(square).ToList();
    }

    private bool TryPlay(int to)
    {
        // Pawns reaching the far side always become queens in this version.
        var candidates = _targets.Where(m => m.To == to).ToList();
        if (candidates.Count == 0)
        {
            return false;
        }
        var move = candidates.FirstOrDefault(m => m.Promotion == PieceType.Queen);
        if (move == default)
        {
            move = candidates[0];
        }

        var piecesBefore = CountPieces();
        _position = _position.Play(move);
        PlaySound(move.Promotion is not null ? "promote" : CountPieces() < piecesBefore ? "capture" : "move");
        _animFrom = move.From;
        _animTo = move.To;
        _animT = 0f;
        ClearSelection();
        AfterMove();
        return true;
    }

    private void AfterMove()
    {
        if (_stepIndex >= 0)
        {
            if (PawnVillage.Steps[_stepIndex].IsComplete(_position))
            {
                PlaySound("success");
                _stepIndex++;
                if (_stepIndex >= PawnVillage.Steps.Count)
                {
                    StartFreePlay();
                    SetMessage("Pawn Village saved! You taught Pip everything. Now play a real game: take turns moving.", true, "pawn_village_saved");
                }
                else
                {
                    LoadStep();
                    SetMessage("Hooray! " + _message, true, "hooray", $"step{_stepIndex + 1}");
                }
            }
            else
            {
                PlaySound("wrong");
                LoadStep();
                SetMessage("Nice move, but let's try the lesson again. " + _message, true, "retry", $"step{_stepIndex + 1}");
            }
            return;
        }

        var side = _position.SideToMove == PieceColor.White ? "White" : "Black";
        var status = _position.Status();
        var text = status switch
        {
            GameStatus.Check => $"Check! {side} must protect the king.",
            GameStatus.Checkmate => $"Checkmate! {side}'s king is trapped. Great game!",
            GameStatus.Stalemate => "Stalemate: no moves, but no check. It's a draw!",
            GameStatus.DrawFiftyMoves or GameStatus.DrawInsufficientMaterial => "It's a draw. Well played!",
            _ => $"{side}'s turn.",
        };
        var sideId = side.ToLowerInvariant();
        var clipId = status switch
        {
            GameStatus.Check => $"check_{sideId}",
            GameStatus.Checkmate => $"checkmate_{sideId}",
            GameStatus.Stalemate => "stalemate",
            GameStatus.DrawFiftyMoves or GameStatus.DrawInsufficientMaterial => "draw",
            _ => string.Empty,
        };
        SetMessage(text, status != GameStatus.InProgress, clipId.Length > 0 ? new[] { clipId } : Array.Empty<string>());
    }

    // ----- Drawing -----

    public override void _Draw()
    {
        var size = GetViewportRect().Size;
        DrawRect(new Rect2(Vector2.Zero, size), Backdrop);

        var boardSize = Mathf.Min(size.Y - 96f, size.X * 0.6f);
        _boardRect = new Rect2(new Vector2(60f, (size.Y - boardSize) / 2f - 8f), new Vector2(boardSize, boardSize));
        var cell = boardSize / 8f;

        DrawRect(_boardRect.Grow(8f), new Color(0.35f, 0.22f, 0.13f));

        for (var square = 0; square < 64; square++)
        {
            var rect = SquareRect(square, cell);
            var isLight = (Square.File(square) + Square.Rank(square)) % 2 == 1;
            DrawRect(rect, isLight ? Light : Dark);
        }

        DrawCoordinates(cell);

        if (_selected >= 0)
        {
            DrawRect(SquareRect(_selected, cell), new Color(1f, 0.9f, 0.2f, 0.6f));
            foreach (var move in _targets)
            {
                var center = SquareRect(move.To, cell).GetCenter();
                var pulse = 1f + 0.12f * Mathf.Sin(Time.GetTicksMsec() / 180f);
                DrawCircle(center, cell * 0.2f * pulse, new Color(0.2f, 0.8f, 0.4f, 0.85f));
            }
        }

        for (var square = 0; square < 64; square++)
        {
            if (_position.PieceAt(square) is not { } piece)
            {
                continue;
            }
            var center = SquareRect(square, cell).GetCenter();

            if (_animT < 1f && square == _animTo)
            {
                var t = 1f - Mathf.Pow(1f - _animT, 3f);
                center = SquareRect(_animFrom, cell).GetCenter().Lerp(center, t);
            }
            else if (_dragging && square == _selected)
            {
                center = _dragPos;
            }
            else if (square == _selected)
            {
                center += new Vector2(0f, -cell * 0.06f);
            }

            if (_wobble > 0f && square == _selected)
            {
                center += new Vector2(Mathf.Sin(_wobble * 60f) * 6f, 0f);
            }

            var step = _stepIndex >= 0 ? PawnVillage.Steps[_stepIndex] : null;
            var isHero = step is not null && step.MovablePieces.Contains(Square.Name(square));
            var dimmed = step is not null && !isHero;

            if (isHero)
            {
                DrawHeroRing(center, cell);
            }
            DrawPiece(piece, center, cell, dimmed ? new Color(1f, 1f, 1f, 0.55f) : Colors.White);
            if (isHero)
            {
                DrawHeroTag(step!.HeroName, center, cell);
            }
        }

        DrawPanel(size);
    }

    /// <summary>Letters a-h under the board and numbers 1-8 beside it, so squares like d5 can be found.</summary>
    private void DrawCoordinates(float cell)
    {
        var font = ThemeDB.FallbackFont;
        const int fontSize = 26;
        var ink = new Color(0.12f, 0.12f, 0.25f);
        for (var i = 0; i < 8; i++)
        {
            var letter = ((char)('a' + i)).ToString();
            var x = _boardRect.Position.X + i * cell;
            DrawString(font, new Vector2(x, _boardRect.End.Y + 8f + fontSize), letter,
                HorizontalAlignment.Center, cell, fontSize, ink);

            var number = (8 - i).ToString();
            var y = _boardRect.Position.Y + i * cell + cell / 2f + fontSize * 0.35f;
            DrawString(font, new Vector2(_boardRect.Position.X - 8f - 28f, y), number,
                HorizontalAlignment.Center, 28f, fontSize, ink);
        }
    }

    private readonly Dictionary<Piece, Texture2D> _pieceTextures = new();

    private Texture2D PieceTexture(Piece piece)
    {
        if (!_pieceTextures.TryGetValue(piece, out var texture))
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
            _pieceTextures[piece] = texture;
        }
        return texture;
    }

    /// <summary>A pulsing golden ring so children can see which piece the story is about.</summary>
    private void DrawHeroRing(Vector2 center, float cell)
    {
        var pulse = 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() / 250f);
        var radius = cell * (0.46f + 0.04f * pulse);
        DrawCircle(center, radius, new Color(1f, 0.85f, 0.2f, 0.25f + 0.2f * pulse));
        DrawArc(center, radius, 0f, Mathf.Tau, 48, new Color(1f, 0.75f, 0.1f), 5f);
    }

    private void DrawHeroTag(string name, Vector2 center, float cell)
    {
        var font = ThemeDB.FallbackFont;
        const int fontSize = 22;
        var width = cell * 0.95f;
        var tag = new Rect2(center.X - width / 2f, center.Y - cell * 0.78f, width, fontSize + 10f);
        DrawRect(tag, new Color(1f, 0.75f, 0.1f));
        DrawString(font, new Vector2(tag.Position.X, tag.Position.Y + fontSize), name,
            HorizontalAlignment.Center, width, fontSize, Ink);
    }

    private void DrawPiece(Piece piece, Vector2 center, float cell, Color tint)
    {
        DrawCircle(center + new Vector2(0f, cell * 0.3f), cell * 0.27f, new Color(0f, 0f, 0f, 0.18f));
        var size = cell * 0.92f;
        DrawTextureRect(PieceTexture(piece), new Rect2(center - new Vector2(size, size) / 2f, new Vector2(size, size)), false, tint);
    }

    private void DrawPanel(Vector2 size)
    {
        var left = _boardRect.End.X + 40f;
        var panel = new Rect2(left, 24f, size.X - left - 24f, size.Y - 48f);
        DrawRect(panel, PanelColor);

        var font = ThemeDB.FallbackFont;
        DrawString(font, panel.Position + new Vector2(20f, 44f), _stepIndex >= 0 ? "Pawn Village" : "Free Play",
            HorizontalAlignment.Left, panel.Size.X - 40f, 30, Ink);
        DrawMultilineString(font, panel.Position + new Vector2(20f, 92f), _message,
            HorizontalAlignment.Left, panel.Size.X - 40f, 24, -1, Ink);

        const float buttonHeight = 44f;
        const float gap = 10f;
        var x = panel.Position.X + 20f;
        var width = panel.Size.X - 40f;
        var y = panel.End.Y - 20f - 5 * buttonHeight - 4 * gap;
        _repeatButton = new Rect2(x, y, width, buttonHeight);
        _voiceButton = new Rect2(x, y + (buttonHeight + gap), width, buttonHeight);
        _muteButton = new Rect2(x, y + 2 * (buttonHeight + gap), width, buttonHeight);
        _restartButton = new Rect2(x, y + 3 * (buttonHeight + gap), width, buttonHeight);
        _freePlayButton = new Rect2(x, y + 4 * (buttonHeight + gap), width, buttonHeight);
        DrawButton(_repeatButton, "Hear Hoot again");
        DrawButton(_voiceButton, "Change Hoot's voice");
        DrawButton(_muteButton, _muted ? "Sound: off" : "Sound: on");
        DrawButton(_restartButton, "Restart lesson");
        DrawButton(_freePlayButton, "Free play");
    }

    private void DrawButton(Rect2 rect, string label)
    {
        DrawRect(rect, new Color(0.3f, 0.6f, 0.9f));
        DrawString(ThemeDB.FallbackFont, rect.Position + new Vector2(0f, rect.Size.Y * 0.65f), label,
            HorizontalAlignment.Center, rect.Size.X, 24, Colors.White);
    }

    // ----- Geometry -----

    private Rect2 SquareRect(int square, float cell)
    {
        var x = _boardRect.Position.X + Square.File(square) * cell;
        var y = _boardRect.Position.Y + (7 - Square.Rank(square)) * cell;
        return new Rect2(x, y, cell, cell);
    }

    private int SquareAt(Vector2 pos)
    {
        if (!_boardRect.HasPoint(pos))
        {
            return -1;
        }
        var cell = _boardRect.Size.X / 8f;
        var file = (int)((pos.X - _boardRect.Position.X) / cell);
        var rank = 7 - (int)((pos.Y - _boardRect.Position.Y) / cell);
        return Square.Of(Math.Clamp(file, 0, 7), Math.Clamp(rank, 0, 7));
    }
}
