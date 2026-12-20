using ChessKingdom.Core;
using Godot;
using ChessPosition = ChessKingdom.Core.Position;

namespace ChessKingdom.Game;

/// <summary>
/// Game flow and the on-screen panel: tap or drag moves on the 3D board (<see cref="Board3D"/>), a short
/// Pawn Village lesson narrated by Hoot, sounds and voice, then free play. Lives under a CanvasLayer
/// so the panel and labels draw on top of the 3D scene.
/// </summary>
public partial class Main : Node2D
{
    private const float PanelLeftFraction = 0.68f;

    private static readonly Color PanelColor = new(1f, 1f, 1f, 0.9f);
    private static readonly Color Ink = new(0.15f, 0.15f, 0.25f);

    private ChessPosition _position = ChessPosition.Start();
    private int _chapterIndex;
    private int _stepIndex = -1; // -1 = free play

    private Chapter CurrentChapter => Chapters.All[_chapterIndex];
    private LessonStep CurrentStep => CurrentChapter.Steps[_stepIndex];
    private int _selected = -1;
    private List<Move> _targets = new();
    private bool _dragging;
    private Board3D _board = null!;

    private string _message = string.Empty;
    private Rect2 _restartButton;
    private Rect2 _freePlayButton;

    private readonly Dictionary<string, AudioStreamPlayer> _sfx = new();
    private bool _muted;
    private string _voice = string.Empty;
    private Rect2 _repeatButton;
    private Rect2 _muteButton;
    private Rect2 _voiceButton;
    private Rect2 _nextButton;
    private Rect2 _viewButton;
    private Rect2 _boardButton;

    public override void _Ready()
    {
        // Main sits at Root/Hud/Main; Root is the 3D world.
        _board = GetParent().GetParent<Board3D>();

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

        // The 3D board finishes building after its children are ready, so start the lesson a moment later.
        Callable.From(() =>
        {
            LoadSettings();
            StartLesson();
        }).CallDeferred();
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

    private const string SettingsPath = "user://settings.cfg";

    /// <summary>Remembers the view, board colours and sound choice between runs.</summary>
    private void SaveSettings()
    {
        var config = new ConfigFile();
        config.SetValue("display", "flat", _board.Flat);
        config.SetValue("display", "board_theme", _board.BoardThemeIndex);
        config.SetValue("audio", "muted", _muted);
        config.Save(SettingsPath);
    }

    private void LoadSettings()
    {
        var config = new ConfigFile();
        if (config.Load(SettingsPath) != Error.Ok)
        {
            return;
        }
        _board.SetBoardTheme((int)config.GetValue("display", "board_theme", 0));
        _board.SetFlat((bool)config.GetValue("display", "flat", false));
        _muted = (bool)config.GetValue("audio", "muted", false);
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

    // After a lesson step the game pauses so children can see what happened before it moves on.
    private const float SuccessPauseSeconds = 2.6f;
    private const float RetryPauseSeconds = 1.8f;
    private float _pause;
    private Action? _afterPause;
    private int _lastMoveTo = -1;

    private void PauseThen(float seconds, Action then)
    {
        _pause = seconds;
        _afterPause = then;
    }

    private void ClearPause()
    {
        _pause = 0f;
        _afterPause = null;
    }

    public override void _Process(double delta)
    {
        if (_afterPause is not null)
        {
            _pause -= (float)delta;
            if (_pause <= 0f)
            {
                var next = _afterPause;
                _afterPause = null;
                next();
            }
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
                _board.DragTo(motion.Position);
                break;
        }
    }

    // ----- Flow -----

    private void StartLesson()
    {
        _chapterIndex = 0;
        _stepIndex = 0;
        LoadStep();
    }

    /// <summary>Restarts the current chapter, or the first one when playing freely.</summary>
    private void RestartChapter()
    {
        if (_stepIndex < 0)
        {
            _chapterIndex = 0;
        }
        _stepIndex = 0;
        LoadStep();
    }

    /// <summary>Jumps to the next chapter, or to free play after the last one.</summary>
    private void NextChapter()
    {
        _chapterIndex = _stepIndex < 0 ? 0 : _chapterIndex + 1;
        if (_chapterIndex >= Chapters.All.Count)
        {
            StartFreePlay();
            return;
        }
        _stepIndex = 0;
        LoadStep();
    }

    private void StartFreePlay()
    {
        ClearPause();
        _stepIndex = -1;
        _position = ChessPosition.Start();
        ClearSelection();
        Refresh();
        SetMessage("Free play! Take turns moving. White goes first.", true, "free_play_start");
    }

    private void LoadStep()
    {
        ClearPause();
        var step = CurrentStep;
        _position = ChessPosition.FromFen(step.Fen);
        ClearSelection();
        Refresh();
        SetMessage(step.Text, true, step.ClipId);
    }

    private void ClearSelection()
    {
        _selected = -1;
        _targets = new List<Move>();
        _dragging = false;
        _board?.SetSelection(-1, _targets);
    }

    /// <summary>Pushes the current position and lesson hero to the 3D board.</summary>
    private void Refresh(int animFrom = -1, int animTo = -1)
    {
        _board.ShowPosition(_position, animFrom, animTo);
        _board.SetHeroes(HeroSquares());
    }

    private IEnumerable<int> HeroSquares() =>
        _stepIndex >= 0
            ? CurrentStep.MovablePieces.Select(Square.Parse)
            : Enumerable.Empty<int>();

    // ----- Input -----

    private void OnPress(Vector2 pos)
    {
        if (_restartButton.HasPoint(pos)) { RestartChapter(); return; }
        if (_nextButton.HasPoint(pos)) { NextChapter(); return; }
        if (_viewButton.HasPoint(pos))
        {
            _board.SetFlat(!_board.Flat);
            ClearSelection();
            Refresh();
            SaveSettings();
            return;
        }
        if (_boardButton.HasPoint(pos))
        {
            _board.SetBoardTheme(_board.BoardThemeIndex + 1);
            SaveSettings();
            return;
        }
        if (_freePlayButton.HasPoint(pos)) { StartFreePlay(); return; }
        if (_repeatButton.HasPoint(pos)) { Speak(_message, _clipIds); return; }
        if (_voiceButton.HasPoint(pos)) { NextVoice(); return; }
        if (_muteButton.HasPoint(pos))
        {
            _muted = !_muted;
            if (_muted) { DisplayServer.TtsStop(); _voicePlayer.Stop(); }
            SaveSettings();
            return;
        }

        if (_afterPause is not null)
        {
            return;
        }

        var square = _board.SquareAt(pos);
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
            _board.SetSelection(_selected, _targets);
            PlaySound("select");
        }
        else
        {
            if (_selected >= 0)
            {
                _board.Wobble(_selected);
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
        _board.EndDrag();
        var square = _board.SquareAt(pos);
        if (square >= 0 && square != _selected)
        {
            if (!TryPlay(square))
            {
                _board.Wobble(_selected);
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
        if (_stepIndex >= 0 && !CurrentStep.MovablePieces.Contains(Square.Name(square)))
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
        ClearSelection();
        Refresh(move.From, move.To);
        _lastMoveTo = move.To;
        AfterMove();
        return true;
    }

    private void AdvanceAfterSuccess()
    {
        _stepIndex++;
        if (_stepIndex < CurrentChapter.Steps.Count)
        {
            LoadStep();
            return;
        }

        var finished = CurrentChapter;
        _chapterIndex++;
        _stepIndex = 0;
        if (_chapterIndex >= Chapters.All.Count)
        {
            StartFreePlay();
            SetMessage(finished.DoneText, true, finished.DoneClipId);
        }
        else
        {
            LoadStep();
            SetMessage(finished.DoneText + " " + _message, true, finished.DoneClipId, CurrentStep.ClipId);
        }
    }

    private void AfterMove()
    {
        if (_stepIndex >= 0)
        {
            if (CurrentStep.IsComplete(_position))
            {
                PlaySound("success");
                _board.Celebrate(_lastMoveTo);
                SetMessage("Hooray!", true, "hooray");
                var chapterDone = _stepIndex + 1 >= CurrentChapter.Steps.Count;
                PauseThen(chapterDone ? SuccessPauseSeconds + 0.8f : SuccessPauseSeconds, AdvanceAfterSuccess);
            }
            else
            {
                PlaySound("wrong");
                SetMessage("Nice move, but let's try the lesson again.", true, "retry");
                PauseThen(RetryPauseSeconds, LoadStep);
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
        DrawCoordinates();
        DrawHeroTags();
        DrawPanel(GetViewportRect().Size);
    }

    /// <summary>Letters a-h along the near edge and numbers 1-8 along the left edge, placed with the 3D camera.</summary>
    private void DrawCoordinates()
    {
        var font = ThemeDB.FallbackFont;
        const int fontSize = 28;
        var ink = new Color(0.12f, 0.12f, 0.25f);
        for (var i = 0; i < 8; i++)
        {
            var letter = ((char)('a' + i)).ToString();
            var at = _board.ToScreen(new Vector3(i - 3.5f, 0f, 4.27f));
            DrawString(font, at + new Vector2(-20f, fontSize * 0.35f), letter, HorizontalAlignment.Center, 40f, fontSize, ink);

            var number = (i + 1).ToString();
            var left = _board.ToScreen(new Vector3(-4.3f, 0f, 3.5f - i));
            DrawString(font, left + new Vector2(-20f, fontSize * 0.35f), number, HorizontalAlignment.Center, 40f, fontSize, ink);
        }
    }

    private void DrawHeroTags()
    {
        if (_stepIndex < 0)
        {
            return;
        }
        var chapter = CurrentChapter;
        foreach (var square in HeroSquares())
        {
            var at = _board.ToScreen(_board.TagPoint(square));
            DrawHeroTag(chapter.HeroName, at);
        }
    }

    /// <summary>A see-through thought bubble: a rounded cloud with two small dots leading down to the piece.</summary>
    private void DrawHeroTag(string name, Vector2 center)
    {
        var font = ThemeDB.FallbackFont;
        const int fontSize = 26;
        const float height = 44f;
        var width = font.GetStringSize(name, HorizontalAlignment.Left, -1, fontSize).X + 40f;

        var bubble = new StyleBoxFlat { BgColor = new Color(1f, 1f, 1f, 0.45f), BorderColor = new Color(1f, 1f, 1f, 0.9f) };
        bubble.SetCornerRadiusAll(22);
        bubble.SetBorderWidthAll(3);
        var rect = new Rect2(center.X - width / 2f, center.Y - height - 26f, width, height);
        DrawStyleBox(bubble, rect);

        DrawCircle(new Vector2(center.X, rect.End.Y + 9f), 7f, new Color(1f, 1f, 1f, 0.55f));
        DrawCircle(new Vector2(center.X, rect.End.Y + 21f), 4f, new Color(1f, 1f, 1f, 0.55f));

        DrawString(font, new Vector2(rect.Position.X, rect.Position.Y + fontSize + 2f), name,
            HorizontalAlignment.Center, width, fontSize, Ink);
    }

    private void DrawPanel(Vector2 size)
    {
        var left = size.X * PanelLeftFraction;
        var panel = new Rect2(left, 24f, size.X - left - 24f, size.Y - 48f);
        DrawRect(panel, PanelColor);

        var font = ThemeDB.FallbackFont;
        DrawString(font, panel.Position + new Vector2(20f, 44f), _stepIndex >= 0 ? CurrentChapter.Title : "Free Play",
            HorizontalAlignment.Left, panel.Size.X - 40f, 30, Ink);
        DrawMultilineString(font, panel.Position + new Vector2(20f, 92f), _message,
            HorizontalAlignment.Left, panel.Size.X - 40f, 24, -1, Ink);

        const float buttonHeight = 34f;
        const float gap = 5f;
        var x = panel.Position.X + 20f;
        var width = panel.Size.X - 40f;
        var y = panel.End.Y - 14f - 8 * buttonHeight - 7 * gap;
        Rect2 Slot(int i) => new(x, y + i * (buttonHeight + gap), width, buttonHeight);
        _repeatButton = Slot(0);
        _voiceButton = Slot(1);
        _muteButton = Slot(2);
        _viewButton = Slot(3);
        _boardButton = Slot(4);
        _restartButton = Slot(5);
        _nextButton = Slot(6);
        _freePlayButton = Slot(7);
        DrawButton(_repeatButton, "Hear Hoot again");
        DrawButton(_voiceButton, "Change Hoot's voice");
        DrawButton(_muteButton, _muted ? "Sound: off" : "Sound: on");
        DrawButton(_viewButton, _board.Flat ? "View: 2D (tap for 3D)" : "View: 3D (tap for 2D)");
        DrawButton(_boardButton, $"Board colour: {_board.BoardThemeName}");
        DrawButton(_restartButton, "Restart this lesson");
        DrawButton(_nextButton, "Next lesson");
        DrawButton(_freePlayButton, "Free play");
    }

    private void DrawButton(Rect2 rect, string label)
    {
        DrawRect(rect, new Color(0.3f, 0.6f, 0.9f));
        DrawString(ThemeDB.FallbackFont, rect.Position + new Vector2(0f, rect.Size.Y * 0.68f), label,
            HorizontalAlignment.Center, rect.Size.X, 22, Colors.White);
    }
}
