using Godot;
using Terra.Game.People;
using Terra.Play.Money;
using Terra.Play.Panels;
using Terra.Play.Pets;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>The part for a home.</summary>
internal sealed partial class SelectionPanel
{
    private const float LeastTile = 30;

    // The food and the wood, and then who lives here, with the keeper first. An empty tile is a free bed.
    private Control[] Home(Entity home) => [Say(() => World.Has<Building>(home) ? BuildingWords.Change(World, Texts, home) : null), Counts(() => GoodCounts.Home(World, Texts, home)), FarFromShops(home), Purses(home), Residents(home), HowToMove(home)];

    // In an empty home, one line says how the player can give it to somebody.
    private Label HowToMove(Entity home)
    {
        var line = Live(Style.Paragraph("", Wide, Style.Small, Style.SoftInk), () => IsEmpty() ? Texts["home.empty"] : "");
        line.Name = "HowToMove";
        _live.Add(() => line.Visible = IsEmpty());
        return line;
        bool IsEmpty() => World.Has<Building>(home) && Storage.IsReady(World, home) && HomeWords.People(World, home.Id).Count == 0;
    }

    private HFlowContainer FarFromShops(Entity home) =>
        Reasons(() => !World.Has<Building>(home) ? []
            : CoinWords.FreeHome(World, Texts, home) is { } free ? [(Texts["home.saves.brief"], free, false)]
            : CoinWords.Far(World, Texts, home.Id) is { } far ? [(far.Words, far.More, false)] : []);

    // One purse for each family, in the order of its people.
    private HBoxContainer Purses(Entity home)
    {
        var row = Style.Row(20);
        for (var i = 0; i < CoinWords.MostPurses; i++)
        {
            var number = i;
            var purse = new CoinRow(() => World.Has<Building>(home) ? CoinWords.Home(World, Texts, home.Id).ElementAtOrDefault(number) : null, Texts["purse.title"]) { Name = $"Purse{i}" };
            _live.Add(purse.Refresh);
            row.AddChild(purse);
        }
        _live.Add(() => row.Visible = CoinWords.HasCoins(World));
        return row;
    }

    private HBoxContainer Residents(Entity home)
    {
        var faces = Style.Row(5);
        var before = "";
        _live.Add(() =>
        {
            var keeper = KeeperWords.Of(World, home.Id);
            int[] people = World.Has<Building>(home) ? [.. HomeWords.People(World, home.Id).OrderBy(id => id == keeper ? 0 : 1)] : [];
            var brings = KeeperWords.Brings(World, new(keeper));
            var beds = World.Has<Building>(home) ? HomeWords.Beds(World, home.Id) : 0;
            var pets = PetList.AtHome(World, home.Id);
            var now = $"{keeper}{brings}{_play.IsKeeperFixed(home.Id)}|{beds}|{string.Join(',', people.Select(id => $"{id}{Looks.IsWarm(World, id)}"))}|{string.Join(',', pets.Select(pet => pet.Id))}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(faces);
            var all = Math.Max(people.Length, beds);
            var side = SideFor(all + pets.Count, Wide);
            for (var i = 0; i < all; i++)
            {
                Control place = i < people.Length ? Of(people[i])
                    : TipLayer.For(new Tile(EmptyTile.Person, side), () => new(Texts["home.free-bed"], Texts["home.free-bed.help"]));
                place.Name = $"Resident{i}";
                faces.AddChild(place);
            }
            foreach (var pet in pets)
            {
                faces.AddChild(Face(pet.Id, side));
            }

            // The corner shows the home, or the good that comes now.
            Tile Of(int person)
            {
                if (person != keeper)
                {
                    // The pin here is the one of the home, so a job somewhere else shows none.
                    return Face(person, side, isAtWork: false);
                }
                var isChosen = _play.IsKeeperFixed(home.Id);
                var face = Face(person, side, $"{Texts["home.keeper"]}\n{Texts[isChosen ? "home.keeper.release" : "home.keeper.fix"]}", turn: () => _play.TurnKeeper(home.Id));
                (face.Corner, face.HasPin) = (brings == Good.None ? _studio.Of(World.Get<Building>(home)) : _studio.Of(brings), isChosen);
                return face;
            }
        });
        return faces;
    }

    // A large family has smaller tiles, so all of them stay in one row.
    private static float SideFor(int tiles, float room) => Mathf.Clamp(Mathf.Floor((room - (5 * Math.Max(0, tiles - 1))) / Math.Max(1, tiles)), LeastTile, Tile.Side);
}
