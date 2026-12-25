using Godot;
using Terra.Play.Goods;
using Terra.Play.Pets;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Game.Interface;

/// <summary>The part for a home.</summary>
internal sealed partial class SelectionPanel
{
    // Who lives here, the food and the wood.
    private VBoxContainer Home(Entity home)
    {
        var beds = Style.Text("", Style.Small, Style.SoftInk);
        var faces = Style.Row(4);
        var before = "";
        _live.Add(() =>
        {
            var people = World.Has<Building>(home) ? HomeWords.People(World, home.Id) : [];
            var count = World.Has<Building>(home) ? HomeWords.Beds(World, home.Id) : 0;
            var now = string.Join(',', people);
            if (now == before && faces.GetChildCount() > 0)
            {
                return;
            }
            before = now;
            beds.Text = Texts["home.beds", people.Count, count];
            Style.Clear(faces);
            for (var i = 0; i < Math.Max(people.Count, count); i++)
            {
                Control place = i < people.Count ? Face(people[i], 38)
                    : TipLayer.For(new Tile(EmptyTile.Person, WorkerSize), () => new(Texts["home.free-bed"], Texts["home.free-bed.help"]));
                place.Name = $"Resident{i}";
                faces.AddChild(place);
            }
        });
        var food = new GoodTable(_studio, Wide, sign => TipOf(sign, "home.pantry"));
        var wood = new GoodTable(_studio, Wide, sign => TipOf(sign, "fire"));
        _live.Add(() =>
        {
            var lines = GoodLines.Home(World, Texts, home);
            food.Set([lines.Food]);
            wood.Set([lines.Wood]);
        });
        return Style.Column(5, beds, faces, PetsOf(() => PetList.AtHome(World, home.Id)), food, wood);
    }

    private Tip TipOf(GoodSign? sign, string part) => new(sign is null ? Texts[part] : TopBar.Capital(sign.Name), Texts[$"{part}.help"]);
}
