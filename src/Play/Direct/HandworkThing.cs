using System.Numerics;
using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Actions;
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
using Terra.Sim.Work;

namespace Terra.Play.Direct;

// The one thing that counts: which one it is, its name, and whose it is.
public sealed partial class Handwork
{
    // Only one thing counts: the first one in view that this person can do something with, or that says whose it is.
    // When none does, the nearest one with a reason gives it.
    private Entity Choose(Position at, Entity[] around)
    {
        var (mute, muteWhy, closer) = (default(Entity), "", false);
        foreach (var thing in around)
        {
            if (!Reach.At(world, at, thing) && !IsAtPoles(thing))
            {
                closer = true;
                continue;
            }
            var (count, before) = (_choices.Count, _why);
            _why = "";
            See(thing);
            var others = OthersHome(thing);
            if (_choices.Count > count || others.Length > 0 || _body.Urgent.Concat(_body.Later).Any(choice => choice.Act.Target == thing.Id))
            {
                _why = others.Length > 0 ? others : _why.Length > 0 ? _why : before;
                return thing;
            }
            if (muteWhy.Length == 0 && _why.Length > 0)
            {
                (mute, muteWhy) = (thing, _why);
            }
            _why = before;
        }
        _why = muteWhy.Length > 0 ? muteWhy : closer && _why.Length == 0 ? texts["hand.closer"] : _why;
        return mute;
    }

    private bool IsOfThing(Choice choice) => choice.Act.Target == 0 || choice.Act.Target == _thing.Id;

    // The things near the body, with the one in the middle of the picture first.
    private IEnumerable<Entity> Around(Vector2 front)
    {
        List<(float Score, Entity Thing)> near = [];
        void Add(Entity thing, bool isTool = false)
        {
            var place = world.Get<Position>(thing);
            var way = new Vector2(place.X - _at.X, place.Z - _at.Z) / 1000;
            var apart = way.Length();
            var ahead = apart < 0.01f ? 1 : Vector2.Dot(way / apart, front);
            if (apart < Beside || (apart < Seen && ahead > 0.3f))
            {
                // Who lays the axe down wants the log, not the axe again. Who looks straight at the axe means the axe.
                var isMeant = apart >= Beside && ahead > (thing == _thing ? StillStraight : Straight);
                var later = isTool && !isMeant ? Seen : 0;

                // The thing of the last look stays, until another one is clearly nearer to the middle.
                near.Add(((apart * (2 - ahead)) + later - (thing == _thing ? Hold : 0), thing));
            }
        }
        foreach (var (entity, _) in world.All<Tree>())
        {
            Add(entity);
        }
        foreach (var (entity, _) in world.All<Wild>())
        {
            Add(entity);
        }
        foreach (var (entity, pile) in world.Ours<Pile>())
        {
            Add(entity, GoodKinds.IsTool(pile.Good));
        }
        foreach (var cart in FreeCarts)
        {
            Add(cart);
        }
        foreach (var (entity, _) in world.Ours<Plot>())
        {
            Add(entity);
        }

        // At a door or in a house, the house itself is what the player means. A log on the floor is nearer.
        foreach (var (entity, building) in world.Ours<Building>())
        {
            if (Reach.At(world, _at, entity) && (!building.Kind.Open || world.Has<Site>(entity)))
            {
                near.Add((AtDoor - (entity == _thing ? Hold : 0), entity));
            }
        }
        return near.OrderBy(item => item.Score).ThenBy(item => item.Thing.Id).Select(item => item.Thing);
    }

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
            ? texts["hand.own-bed", texts.In(home.Builders)[$"at.{home.Type}"], Apart(home.Entrance.Center)]
            : texts["hand.no-bed"];
        return $"{whose} {mine}";
    }
}
