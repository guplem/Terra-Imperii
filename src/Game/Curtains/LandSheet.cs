using Godot;
using Terra.Game.Saves;
using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Curtains;

/// <summary>
/// The drawn map of the land for the curtain. It is the same drawing as on the page of a new game. The last one stays, because a
/// player who goes to the start menu and back sees the same land again.
/// </summary>
internal static class LandSheet
{
    private static (string Place, ulong Number, LandScale Scale, MapStyle Style, Texture2D Sheet)? _last;

    /// <summary>The page of a new game already drew this land.</summary>
    public static void Keep(string place, ulong number, LandScale scale, MapStyle style, Texture2D sheet) => _last = (place, number, scale, style, sheet);

    /// <summary>The name of the real place of a world, or an empty text for a new land.</summary>
    public static string PlaceOf(SimWorld world) => NewGame.MapOf(world.All<SimLand>()[0].Component) ?? "";

    /// <summary>The map of a world, or null when it has none. Another thread draws it.</summary>
    /// <param name="world">Nobody may change it, so give a copy.</param>
    /// <param name="style">How the people of the city draw.</param>
    public static async Task<Texture2D?> Of(SimWorld world, MapStyle style)
    {
        var place = PlaceOf(world);

        // A save from before the choices does not know its number.
        var choices = GameChoices.Of(world);
        if (_last is { } last && last.Place == place && last.Style == style && (place.Length > 0 || (last.Number == choices?.Number && last.Scale == choices.Scale)))
        {
            return last.Sheet;
        }
        var sheet = await Task.Run(() =>
        {
            var image = LandMap.Opened(RealPlaces.MapOf(place, style)) ?? LandMap.ImageOf(new LandDrawing(world).Large(style));
            if (!image.HasMipmaps())
            {
                image.GenerateMipmaps();
            }
            return LandMap.TextureOf(image);
        });
        if (sheet is not null && choices is not null)
        {
            Keep(place, choices.Number, choices.Scale, style, sheet);
        }
        return sheet;
    }
}
