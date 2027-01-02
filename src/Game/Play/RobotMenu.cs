using Terra.Game.Inspect;
using Terra.Play.Build;
using Terra.Play.Inspect;
using Terra.Sim.Actions;
using Terra.Sim.Civilizations;

namespace Terra.Game.Play;

/// <summary>
/// The questions about the menu of buildings: `type:Food` and `stage:1` name its open page. `reached:1` asks for the last open stage
/// of the city, and `cheering:9` for so many people at its feast.
/// `marked:2` asks for the number of buildings with a line around them.
/// `f3:Shapes` asks what F3 shows, and `f3-nodes:0` how many nodes draw its shapes.
/// </summary>
internal sealed partial class Robot
{
    private bool? Menu(string[] parts, int number) => parts[0] switch
    {
        "type" => play.Menu.Type == Enum.Parse<MenuType>(parts[1]),
        "stage" => play.Menu.Stage == number,
        "reached" => StageRules.Last(play.World) == number,
        "cheering" => At(nameof(Deed.Celebrate)).Count() >= number,
        "marked" => GetParent().GetChildren().OfType<Marks>().Single().Outlined == number,
        "f3" => GetParent().GetChildren().OfType<InspectView>().Single().Step == Enum.Parse<InspectStep>(parts[1]),
        "f3-nodes" => GetTree().Root.FindChildren("*", owned: false).OfType<InspectShapesView>().Count() == number,
        _ => null,
    };
}
