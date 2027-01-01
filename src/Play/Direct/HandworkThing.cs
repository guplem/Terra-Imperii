using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;

namespace Terra.Play.Direct;

// The words about the one thing that counts: its name, and whose it is.
public sealed partial class Handwork
{
    private string NameOf(Entity thing) =>
        world.TryGet<Building>(thing, out var building) ? BuildingWords.Name(world, texts, building)
        : world.TryGet<Wild>(thing, out var wild) ? texts[$"wild.{wild.Type}"]
        : world.TryGet<Pile>(thing, out var pile) ? Units(pile.Good, pile.Amount)
        : world.Has<Carrier>(thing) ? texts[CartWords.Key(world, texts, "hand.thing.cart", thing)]
        : world.Has<Plot>(thing) ? texts["hand.thing.plot"]
        : world.Has<Tree>(thing) ? texts["tree"]
        : "";

    // The home of another family: its bed and its food are not for this person. The words lead to the own ones.
    private string OthersHome(Entity thing)
    {
        if (!world.TryGet<Building>(thing, out var building) || building.Kind.Home == null || !Storage.IsReady(world, thing) || _body.IsMine(thing))
        {
            return "";
        }
        var family = world.All<Resident>().Where(item => item.Component.Home == thing.Id).Select(item => item.Entity)
            .OrderByDescending(person => Body.IsAdult(world.Get<Citizen>(person), world.Now)).ThenBy(person => person.Id).ToArray();
        if (family.Length == 0)
        {
            return "";
        }
        var whose = texts["hand.others-home", PersonWords.Name(world, texts, family[0].Id)];
        var mine = world.TryGet<Resident>(_me, out var resident) && world.TryGet<Building>(new(resident.Home), out var home)
            ? texts["hand.own-bed", texts.In(home.Builders)[$"in.{home.Type}"], Apart(home.Entrance.Center)]
            : texts["hand.no-bed"];
        return $"{whose} {mine}";
    }
}
