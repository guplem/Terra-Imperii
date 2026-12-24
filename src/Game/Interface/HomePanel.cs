using Godot;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;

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
                    : TipLayer.For(new EmptyPlace(), () => new(Texts["home.free-bed"], Texts["home.free-bed.help"]));
                place.Name = $"Resident{i}";
                faces.AddChild(place);
            }
        });
        var food = Style.Row(4);
        foreach (var good in GoodKinds.Foods)
        {
            food.AddChild(Supply(home, good));
        }
        food.AddChild(Live(Style.Text("", Style.Body, Style.SoftInk), () => World.Has<Building>(home) ? HomeWords.Food(World, Texts, home.Id) : ""));
        var words = Style.Text("", Style.Body);
        _live.Add(() =>
        {
            if (World.Has<Building>(home))
            {
                (words.Text, var level) = HomeWords.Firewood(World, Texts, home.Id);
                words.AddThemeColorOverride("font_color", level == Level.Good ? Style.SoftInk : Style.Of(level));
            }
        });
        return Style.Column(
            5, beds, faces,
            TipLayer.For(food, () => new(Texts["home.pantry"], Texts["home.pantry.help"])),
            TipLayer.For(Style.Row(4, Supply(home, Good.Wood), words), () => new(Texts["fire"], Texts["fire.help"])));
    }

    private HBoxContainer Supply(Entity home, Good good)
    {
        var amount = Live(Style.Text("", Style.Body), () => $"{(World.TryGet<Stock>(home, out var stock) ? stock.Held[good] : 0)}");
        amount.CustomMinimumSize = new(20, 0);
        return Style.Row(2, TopBar.Picture(_studio.Of(good), 24), amount);
    }
}
