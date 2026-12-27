using Godot;
using Terra.Play.Loading;

namespace Terra.Game.Curtains;

/// <summary>
/// Keeps all shaders of the game for the whole life of the program. The engine makes a shader ready when somebody loads it,
/// and that stops the picture for a moment. So they come one by one below the first curtain, while another thread opens the
/// first city. The next cities find them here.
/// <para>
/// Also with no curtain: another thread that loads a shader waits for the main thread, which waits for that thread.
/// </para>
/// </summary>
internal static class ShaderShelf
{
    private const string Root = "res://";
    private const string Ending = ".gdshader";
    private static readonly List<Shader> Shelf = [];

    public static IEnumerable<WorkStep> Fill()
    {
        if (Shelf.Count > 0)
        {
            yield break;
        }
        foreach (var folder in ResourceLoader.ListDirectory(Root).Where(name => name.EndsWith('/')))
        {
            foreach (var file in ResourceLoader.ListDirectory(Root + folder).Where(name => name.EndsWith(Ending, StringComparison.Ordinal)))
            {
                var shader = GD.Load<Shader>($"{Root}{folder}{file}");

                // The engine reads the code only when the card needs the number of the shader.
                _ = shader.GetRid();
                Shelf.Add(shader);
                yield return new(LoadingBar.Rules, What: file);
            }
        }
    }
}
