using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Loading;

namespace Terra.Game.Curtains;

/// <summary>Shows one part of a new city after another below the curtain, so the card prepares them in small groups.</summary>
internal static class Waking
{
    // So many parts of a city wake in one picture, when the pictures before were fast.
    private const int MostAtOnce = 5;

    // After the build, the first pictures of the city make the shaders ready below the curtain.
    private const int LeastPictures = 8;
    private const int MostPictures = 32;
    private const int MostCalm = 3;
    private const double Calm = 0.045;

    private static double Now => Time.GetTicksUsec() / 1e6;

    /// <param name="main">The city. All its parts are there, and nothing of it moves yet.</param>
    /// <param name="picture">Waits for the next picture.</param>
    public static async Task Wake(Main main, Func<Task> picture)
    {
        List<(Node Node, bool IsShown, Node.ProcessModeEnum Mode)> parts = [.. main.GetChildren().SelectMany(child => child is Node3D ? child.GetChildren().Prepend(child) : [child]).SelectMany(child => child is PlayInterface ? child.GetChildren().Prepend(child) : [child]).Select(part => (part, part is Node3D { Visible: true } and not Camera3D, part.ProcessMode))];
        foreach (var (node, isShown, _) in parts)
        {
            node.ProcessMode = Node.ProcessModeEnum.Disabled;
            if (isShown)
            {
                ((Node3D)node).Visible = false;
            }
        }
        (main.Visible, main.ProcessMode) = (true, Node.ProcessModeEnum.Inherit);
        main.GetViewport().Disable3D = false;
        World.WarmUp.Hold();
        await picture();
        var (group, inGroup, from) = (1, 0, Now);
        foreach (var (part, isShown, mode) in parts.Where(part => GodotObject.IsInstanceValid(part.Node)))
        {
            part.ProcessMode = mode;
            if (isShown)
            {
                ((Node3D)part).Visible = true;
            }
            if (++inGroup < group)
            {
                continue;
            }
            await picture();
            var seconds = Now - from;
            Film.Step(new(LoadingBar.Picture, What: part.GetType().Name), seconds);
            (group, inGroup, from) = (seconds < Calm ? Math.Min(group + 1, MostAtOnce) : 1, 0, Now);
        }

        // Now the first pictures with all, until they are as fast as in the game and the buttons have their photos.
        var studio = main.FindChildren("*", owned: false).OfType<IconStudio>().FirstOrDefault();
        World.WarmUp.Begin();
        var last = Now;
        for (var (i, calm) = (0, 0); i < MostPictures && (i < LeastPictures || calm < MostCalm); i++)
        {
            await picture();
            var now = Now;
            Film.Step(new(LoadingBar.Picture), now - last);
            calm = now - last < Calm && studio is not { IsAsked: true } ? calm + 1 : 0;
            last = now;
        }
    }
}
