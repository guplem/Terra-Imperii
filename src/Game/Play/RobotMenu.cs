using Terra.Play.Build;
using Terra.Sim.Actions;
using Terra.Sim.Civilizations;

namespace Terra.Game.Play;

/// <summary>
/// The questions about the menu of buildings: `type:Food` and `stage:1` name its open page. `reached:1` asks for the last open stage
/// of the city, and `cheering:9` for so many people at its feast.
/// </summary>
internal sealed partial class Robot
{
    private bool? Menu(string[] parts, int number) => parts[0] switch
    {
        "type" => play.Menu.Type == Enum.Parse<MenuType>(parts[1]),
        "stage" => play.Menu.Stage == number,
        "reached" => StageRules.Last(play.World) == number,
        "cheering" => At(nameof(Deed.Celebrate)).Count() >= number,
        _ => null,
    };
}
