using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>
/// The small map that lies on a corner of the large one and shows where on the Earth a real place is. It is only a picture,
/// so the mouse goes through it.
/// </summary>
internal sealed partial class RegionView : Control
{
    // Sharp on the largest screen.
    private const int Pixels = 512;

    private readonly Dictionary<(string Place, MapStyle Style), Texture2D?> _pictures = [];
    private readonly Texts _texts;
    private (string Place, MapStyle Style)? _shown;
    private Box _room;

    public RegionView()
        : this(Shell.Language.Texts)
    {
    }

    public RegionView(Texts texts)
    {
        _texts = texts;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Modulate = Colors.Transparent;
        Style.Quiet(this);
    }

    /// <summary>The place that the player sees clearly, or null.</summary>
    public string? Drawn => Modulate.A >= 1 ? _shown?.Place : null;

    /// <summary>Goes a step to the small map of this land. The old one goes away before the new one comes, so nothing jumps.</summary>
    /// <param name="place">The real place, or an empty text.</param>
    /// <param name="land">Null while nobody knows it yet.</param>
    /// <param name="style">How the people draw.</param>
    /// <param name="step">How much of the change happens now, from 0 to 1.</param>
    public void Follow(string place, LandPreview? land, MapStyle style, float step)
    {
        (string, MapStyle)? wanted = land?.Drawing.Region is not null ? (place, style) : null;
        if (wanted is { } key && !_pictures.ContainsKey(key))
        {
            _pictures[key] = null;
            _ = Paint(key);
        }
        if (_shown != wanted && Modulate.A <= 0 && wanted is { } next && _pictures[next] is not null)
        {
            (_shown, _room) = (wanted, land!.Drawing.RegionPlace!.Value);
            AccessibilityName = _texts[$"region.{land.Drawing.Region!.Name}", _texts[$"place.{place}"]];
            QueueRedraw();
        }
        Modulate = new(1, 1, 1, Mathf.MoveToward(Modulate.A, wanted is not null && _shown == wanted ? 1 : 0, step));
        Visible = Modulate.A > 0;
    }

    public override void _Draw()
    {
        if (_shown is { } key && _pictures.GetValueOrDefault(key) is { } picture)
        {
            var side = Size.X;
            DrawTextureRect(picture, new((float)_room.Left * side, (float)_room.Top * side, (float)(_room.Right - _room.Left) * side, (float)(_room.Bottom - _room.Top) * side), false);
        }
    }

    private async Task Paint((string Place, MapStyle Style) key)
    {
        var image = await Closing.Work(() =>
        {
            var drawn = RegionDrawing.Draw(key.Place, key.Style, Pixels)!;
            var picture = Image.CreateFromData(drawn.Wide, drawn.High, false, Image.Format.Rgba8, drawn.Pixels);
            picture.GenerateMipmaps();
            return picture;
        });
        if (IsInstanceValid(this) && IsInsideTree())
        {
            _pictures[key] = LandMap.TextureOf(image);
        }
    }
}
