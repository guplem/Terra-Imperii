using Godot;
using Terra.Game.Shell;
using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>
/// `--paint-maps=folder` draws the map and the small picture of each real place for the page of a new game, finds the corner of its region, and closes the game.
/// `bun run maps` uses it, so a new place gets its pictures by itself.
/// </summary>
internal static class MapPictures
{
    public static bool Run(SceneTree tree)
    {
        if (Arguments.Value("paint-maps") is not { } folder)
        {
            return false;
        }
        var isGood = RealPlaces.Names.All(name =>
        {
            var drawing = new LandDrawing(NewGame.Create(GameChoices.At(name), []));
            bool Save(byte[] pixels, string file) => LandMap.ImageOf(pixels).SaveWebp(Path.Combine(folder, file), true, 0.88f) == Error.Ok;
            return RealPlaces.Styles.All(style => RealPlaces.FileOf(name, style) is var file
                && Save(drawing.Large(style), $"{file}.webp") && Save(drawing.Small(style), $"{file}-small.webp"));
        });
        // A land with all its neighbors, because the small map covers none of their places.
        File.WriteAllText(Path.Combine(folder, "..", "Regions", "corners.txt"), string.Concat(RealPlaces.Names.Order(StringComparer.Ordinal).Select(name => RegionCorner.LineOf(name, LandPreview.Of(GameChoices.At(name)).Drawing))));
        GD.Print(isGood ? "MAPS painted" : "MAPS failed");
        Closing.Quit(tree, isGood ? 0 : 1);
        return true;
    }
}
