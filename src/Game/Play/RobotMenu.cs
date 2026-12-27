using Terra.Play.Build;

namespace Terra.Game.Play;

/// <summary>The questions about the menu of buildings: `type:Food` and `stage:1` name its open page.</summary>
internal sealed partial class Robot
{
    private bool? Menu(string[] parts, int number) => parts[0] switch
    {
        "type" => play.Menu.Type == Enum.Parse<MenuType>(parts[1]),
        "stage" => play.Menu.Stage == number,
        _ => null,
    };
}
