using Godot;
using Terra.Game.Audio;
using Terra.Game.Interface;
using Terra.Play.Opening;

namespace Terra.Game.Curtains;

/// <summary>
/// The logo of the studio with its melody, on the curtain of the first city. The city loads below it meanwhile. It draws in
/// a view of its own, because only there the edges are smooth and the whole logo can fade as one picture.
/// </summary>
internal sealed partial class StudioOpening : TextureRect
{
    private const float ShareOfWidth = 0.6f;
    private const float ShareOfHeight = 0.5f;

    // The loading ends its heaviest first steps before the melody begins.
    private const int CalmPictures = 3;
    private const double Calm = 0.05;
    private const double MostWait = 1;

    private static readonly double Late = AudioServer.GetOutputLatency();

    private readonly StudioLogo _logo = StudioLogo.Load();
    private readonly StudioRun _run;
    private readonly StudioPicture _picture;
    private readonly SubViewport _view = new() { TransparentBg = true, Disable3D = true, Msaa2D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
    private readonly AudioStreamPlayer _melody = new() { Bus = AudioBuses.Music, Stream = GD.Load<AudioStream>("res://Curtains/Studio/melody.ogg") };
    private int _calm;
    private double _waited;
    private bool _hasBegun;
    private bool _isSkipped;

    public StudioOpening()
    {
        var motion = new StudioMotion(_logo);
        (_run, _picture) = (new(motion.Seconds), new(_logo, motion));
    }

    /// <summary>The logo went away.</summary>
    public event Action? Ended;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        Style.Quiet(this);

        // The view holds colors that already have their share of clearness. Any other way gives the edges a dark line.
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.PremultAlpha };
        AddChild(_view);
        AddChild(_melody);
        Sounds.AddVoice(_melody);
        _view.AddChild(_picture);
        Texture = _view.GetTexture();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Resized += Fit;
        Fit();
        MusicPlayer.Hold(true);
        _melody.Finished += () => MusicPlayer.Hold(false);
    }

    public override void _ExitTree() => MusicPlayer.Hold(false);

    /// <summary>The player wants to go on.</summary>
    public void Skip()
    {
        if (_run.IsOver || _isSkipped)
        {
            return;
        }
        _isSkipped = true;
        _run.Skip();
    }

    public override void _Process(double delta)
    {
        if (!_hasBegun)
        {
            if (_isSkipped)
            {
                End();
                return;
            }
            _waited += delta;
            _calm = delta < Calm ? _calm + 1 : 0;
            if (_calm < CalmPictures && _waited < MostWait)
            {
                return;
            }
            _hasBegun = true;
            _melody.Play();
        }
        // The game is silent while the player works in another window. The switch of the sound comes only with the city.
        var loud = (DisplayServer.WindowIsFocused() ? 1 : 0) * (_isSkipped ? _run.Strength : 1);
        _melody.VolumeDb = Mathf.LinearToDb(Mathf.Max((float)loud, 0.0001f));
        if (!Visible)
        {
            return;
        }
        _run.Pass(delta, _melody.Playing ? _melody.GetPlaybackPosition() + AudioServer.GetTimeSinceLastMix() - Late : null);
        _picture.Show(_run.Time);
        var clear = (float)_run.Strength;
        Modulate = new(clear, clear, clear, clear);
        if (_run.IsOver)
        {
            End();
        }
    }

    // The last sound of the melody can go on a moment longer than the picture, but not when the player ended it.
    private void End()
    {
        (_hasBegun, Visible) = (true, false);
        _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        if (_isSkipped)
        {
            _melody.Stop();
            MusicPlayer.Hold(false);
        }
        Ended?.Invoke();
    }

    private void Fit()
    {
        // The view has the pixels of the screen, and not those of the interface.
        var pixels = Size * GetViewport().GetScreenTransform().Scale;
        _view.Size = new(Math.Max(2, Mathf.RoundToInt(pixels.X)), Math.Max(2, Mathf.RoundToInt(pixels.Y)));
        var (wide, high) = ((float)(_logo.Box[2] - _logo.Box[0]), (float)(_logo.Box[3] - _logo.Box[1]));
        _picture.Fit(_view.Size, Mathf.Min(_view.Size.X * ShareOfWidth / wide, _view.Size.Y * ShareOfHeight / high));
    }
}
