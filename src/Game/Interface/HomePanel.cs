using Godot;
using Terra.Game.People;
using Terra.Play.Panels;
using Terra.Play.Pets;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Game.Interface;

/// <summary>The part for a home.</summary>
internal sealed partial class SelectionPanel
{
    private const float LeastTile = 30;

    // The food and the wood, and then who lives here. An empty tile is a free bed.
    private Control[] Home(Entity home) => [Meters(() => GoodMeters.Home(World, Texts, home)), Residents(home)];

    private HBoxContainer Residents(Entity home)
    {
        var faces = Style.Row(5);
        var before = "";
        _live.Add(() =>
        {
            var people = World.Has<Building>(home) ? HomeWords.People(World, home.Id) : [];
            var beds = World.Has<Building>(home) ? HomeWords.Beds(World, home.Id) : 0;
            var pets = PetList.AtHome(World, home.Id);
            var now = $"|{beds}|{string.Join(',', people.Select(id => $"{id}{Looks.IsWarm(World, id)}"))}|{string.Join(',', pets.Select(pet => pet.Id))}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(faces);
            var all = Math.Max(people.Count, beds);
            var side = SideFor(all + pets.Count, Wide);
            for (var i = 0; i < all; i++)
            {
                Control place = i < people.Count ? Face(people[i], side)
                    : TipLayer.For(new Tile(EmptyTile.Person, side), () => new(Texts["home.free-bed"], Texts["home.free-bed.help"]));
                place.Name = $"Resident{i}";
                faces.AddChild(place);
            }
            foreach (var pet in pets)
            {
                faces.AddChild(Face(pet.Id, side));
            }
        });
        return faces;
    }

    // A large family has smaller tiles, so all of them stay in one row.
    private static float SideFor(int tiles, float room) => Mathf.Clamp(Mathf.Floor((room - (5 * Math.Max(0, tiles - 1))) / Math.Max(1, tiles)), LeastTile, Tile.Side);
}
