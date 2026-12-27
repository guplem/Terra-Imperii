using Terra.Play.Build;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Play.Panels;

/// <summary>What a row of people says. A panel shows them in this order.</summary>
public enum PeoplePart : byte
{
    Work,
    Use,

    /// <summary>Who brings goods to a site. It is work too, but it has no limit, so it stands apart.</summary>
    Carry,
}

/// <summary>Some people of a building: how many, how many more fit in, and who they are.</summary>
/// <param name="Part">What they do there.</param>
/// <param name="Title">The same word in each panel.</param>
/// <param name="Count">Such as "2 of 4", or only a number when there is no limit.</param>
/// <param name="Help">What it means here.</param>
/// <param name="People">One face for each.</param>
/// <param name="Free">The places with nobody.</param>
public sealed record PeopleRow(PeoplePart Part, string Title, string Count, string Help, IReadOnlyList<Entity> People, int Free)
{
    /// <summary>Without a limit, there can be more people than the panel has room for.</summary>
    public bool HasLimit { get; init; }

    /// <summary>A click on a free place sends the nearest free person, so that place shows a plus.</summary>
    public bool CanSend { get; init; }

    /// <summary>What it gives to who uses the building, or to the city. The words are those of the card.</summary>
    public CardItem? Gives { get; init; }

    /// <summary>The tip of an empty place.</summary>
    public (string Title, string Help) FreeTip { get; init; }
}

/// <summary>The rows about the people of a building: who works there, and who uses it.</summary>
public static class PlacePeople
{
    public static IReadOnlyList<PeopleRow> Of(World world, Texts texts, Entity place)
    {
        if (!world.TryGet<Building>(place, out var building))
        {
            return [];
        }
        List<PeopleRow> rows = [];
        var isSite = world.Has<Site>(place);
        if (PlaceParts.HasWork(world, place))
        {
            var (people, places) = (PlaceParts.Workers(world, place), PlaceParts.WorkPlaces(world, place));
            var canSend = isSite || world.Has<Demolition>(place) || !PlaceParts.IsBench(building.Kind);
            var (kind, free) = isSite ? (places == 0 ? "trees" : "site", "send")
                : world.Has<Demolition>(place) ? ("down", "send")
                : PlaceParts.IsBench(building.Kind) ? ("bench", "bench") : ("help", "");
            rows.Add(Row(PeoplePart.Work, texts["people.Work"], texts[$"people.Work.{kind}", Construction.MostBuilders], people, places) with
            {
                CanSend = canSend,

                // Any number of people can cut the trees of a site, so there is always one more place.
                Free = places == 0 ? 1 : Math.Max(0, places - people.Count),
                FreeTip = free.Length > 0 ? (texts["people.free"], texts[$"people.free.{free}"])
                    : (texts["workers.free"], $"{texts["people.free.send"]}\n{CarrierWords.Count(world, texts, place, people.Count, places)}"),
            });
        }
        if (PlaceParts.UsePlaces(world, place) is var seats and > 0)
        {
            var use = building.Role == Role.School ? "school" : "visit";
            rows.Add(Row(PeoplePart.Use, texts["card.Use"], texts[$"people.Use.{use}"], PlaceParts.Users(world, place), seats) with
            {
                Gives = BuildingCards.UseGives(world, texts, building.Kind),
                FreeTip = (texts["people.free"], texts[$"people.free.{use}"]),
            });
        }
        if (isSite && PlaceParts.Carriers(world, place) is { Count: > 0 } carriers)
        {
            rows.Add(Row(PeoplePart.Carry, texts["people.Carry"], texts["people.Carry.help"], carriers, 0));
        }
        return rows;

        // An order of the player can send one more than there are places.
        PeopleRow Row(PeoplePart part, string title, string help, IReadOnlyList<Entity> people, int places) =>
            new(part, title, places == 0 ? $"{people.Count}" : texts["people.count", people.Count, Math.Max(people.Count, places)], help, people, Math.Max(0, places - people.Count)) { HasLimit = places > 0 };
    }

    /// <summary>Who was there keeps the order of before, and the new ones come behind. So no face moves away from the mouse without need.</summary>
    public static IReadOnlyList<Entity> Steady(IReadOnlyList<Entity> before, IReadOnlyList<Entity> now) =>
        [.. before.Where(now.Contains), .. now.Where(person => !before.Contains(person))];
}
