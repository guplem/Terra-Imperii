using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Terrain;

namespace Terra.Sim.Diplomacy;

/// <summary>Finds something true to talk about. A visit is also news about the other city, or good advice.</summary>
internal static class Topics
{
    private const int GoodHarvest = 500;
    internal const int EnoughFuel = 150 * Calendar.DaysPerSeason;
    private const int StartPeople = 14;

    /// <summary>In cells. Nearer than this, the next building can stand on their land.</summary>
    private const int Near = 45;

    public static Topic Choose(World world, int city, int other, Relation relation)
    {
        // What helps the listener comes first, but not two times in a row.
        if (relation.Topic != Topic.Winter && Clock.SeasonOf(world.Now) == Season.Autumn && Outlook.Stores(world, city, other)?.FuelDays < EnoughFuel)
        {
            return Topic.Winter;
        }
        List<Topic> all = [Topic.Daily, Topic.Road];
        if (Clock.SeasonOf(world.Now) != Season.Spring && Pantry.FoodDays(world, 0, city) >= GoodHarvest)
        {
            all.Add(Topic.Harvest);
        }
        if (Ownership.All<Citizen>(world, city).Any(item => world.Now - item.Component.Born < Calendar.FourDays))
        {
            all.Add(Topic.Newborn);
        }
        if (Ownership.All<Needs>(world, city).Count > 2 * StartPeople)
        {
            all.Add(Topic.Growth);
        }
        if (relation.Trust >= Relation.Friend)
        {
            all.Add(Topic.Friends);
        }
        var middle = Cell.Of(Ownership.Middle(world, city));
        if (Grievances.Of(world, city, other).Count == 0 && Outlook.Buildings(world, city, other).Any(item =>
            Math.Max(Math.Abs(item.Building.Column - middle.C), Math.Abs(item.Building.Row - middle.R)) < Near))
        {
            all.Add(Topic.Border);
        }
        // The next one after the last visit, and then from the start again. A place in the list would not do: the list
        // changes between two visits, and the same place can then hold the same topic.
        return all.Order().Cast<Topic?>().FirstOrDefault(topic => topic > relation.Topic) ?? all.Min();
    }
}
