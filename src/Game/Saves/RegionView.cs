using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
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

    // Null is a picture that is not ready, or that failed.
    private readonly Dictionary<Key, Texture2D?> _pictures = [];
    private readonly RegionChange<Key> _change = new();
    private readonly Texts _texts;
    private bool _isPainting;

    public RegionView()
        : this(Shell.Language.Texts)
    {
    }

    public RegionView(Texts texts)
    {
        _texts = texts;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Style.Quiet(this);
    }

    /// <summary>The place that the player sees clearly, an empty text for no small map at all, or null in the middle of a change.</summary>
    public string? Drawn => _change.Layers.Count == 0 ? "" : _change.Clear?.Place;

    /// <summary>Goes a step to the small map of the sheet that the player sees, so both change at the same time.</summary>
    /// <param name="place">The real place, or an empty text.</param>
    /// <param name="style">How the sheet is drawn.</param>
    /// <param name="step">How much of a change happens now, from 0 to 1.</param>
    public void Follow(string place, MapStyle style, float step)
    {
        var wanted = new Key(place, style);
        if (!_isPainting && Next(wanted) is { } next)
        {
            _ = Paint(next);
        }
        if (Region.Of(place) is not null && !_pictures.ContainsKey(wanted))
        {
            if (_change.Wait(step))
            {
                QueueRedraw();
            }
            return;
        }
        var room = _pictures.GetValueOrDefault(wanted) is null ? null : RegionCorner.Known(place);
        if (_change.Follow(room is null ? null : wanted, room.GetValueOrDefault(), step))
        {
            AccessibilityName = room is null ? "" : _texts[$"region.{Region.Of(place)!.Name}", _texts[$"place.{place}"]];
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        foreach (var (key, room, clear) in _change.Layers)
        {
            var side = Size.X;
            DrawTextureRect(_pictures[key], new((float)room.Left * side, (float)room.Top * side, (float)(room.Right - room.Left) * side, (float)(room.Bottom - room.Top) * side), false, new(1, 1, 1, clear));
        }
    }

    // The one that the player waits for, then its style, and then all others.
    private Key? Next(Key wanted) => RealPlaces.Styles.OrderByDescending(style => style == wanted.Style)
        .SelectMany(style => RealPlaces.Names.OrderByDescending(name => name == wanted.Place).Select(name => new Key(name, style)))
        .FirstOrDefault(key => !_pictures.ContainsKey(key));

    private async Task Paint(Key key)
    {
        _isPainting = true;
        Image? image = null;
        try
        {
            image = await Closing.Work(() =>
            {
                if (RegionDrawing.Draw(key.Place, key.Style, Pixels) is not { } drawn)
                {
                    return null;
                }
                var picture = Image.CreateFromData(drawn.Wide, drawn.High, false, Image.Format.Rgba8, drawn.Pixels);
                picture.GenerateMipmaps();
                return picture;
            });
        }
        catch (Exception error)
        {
            // The large map is enough to play.
            GD.PushWarning($"The small map {key} was not drawn: {error}");
        }
        _isPainting = false;
        if (IsInstanceValid(this) && IsInsideTree())
        {
            _pictures[key] = LandMap.TextureOf(image);
        }
    }

    private sealed record Key(string Place, MapStyle Style);
}
