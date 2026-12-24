using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Pictures;

namespace Terra.Game.Saves;

/// <summary>What lies between the city and a page.</summary>
internal abstract partial class MenuLayer
{
    private const float ShadeSeconds = 0.2f;
    private readonly ColorRect _shade = Style.Quiet(new ColorRect { Modulate = Colors.Transparent });
    private bool _isShaded;

    /// <summary>
    /// The city behind a page becomes soft and darker, so the eye rests on the page. The start menu shows it clear. The
    /// low quality has only the shade, because the soft picture needs a copy of the whole screen.
    /// </summary>
    protected bool IsShaded
    {
        get => _isShaded;
        set
        {
            // The player can change the quality on a page, so each page asks for it again.
            var isSoft = Picture.Choice.Shown != Quality.Low;
            if (isSoft != _shade.Material is not null)
            {
                _shade.Material = isSoft ? new ShaderMaterial { Shader = GD.Load<Shader>("res://Saves/behind_page.gdshader") } : null;
            }

            // The soft picture covers the sharp one, so nothing of it may shine through.
            _shade.Color = new(Style.Shadow, isSoft ? 1 : 0.5f);
            if (_isShaded == value)
            {
                return;
            }
            _isShaded = value;
            _shade.Visible = true;
            var tween = _shade.CreateTween();
            tween.TweenProperty(_shade, "modulate:a", value ? 1 : 0, ShadeSeconds);
            if (!value)
            {
                tween.TweenCallback(Callable.From(() => _shade.Visible = _isShaded));
            }
        }
    }

    private void AddBehind()
    {
        _shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _shade.Visible = false;
        _all.AddChild(_shade);
    }
}
