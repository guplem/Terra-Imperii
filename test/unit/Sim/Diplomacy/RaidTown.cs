using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// A quarrel that is ready for soldiers: two cities near each other, and a wrong that nobody made good.
public abstract class RaidTown
{
    protected const int Day = Calendar.TicksPerDay;
    private protected readonly SmallTown _town;
    private protected readonly int _city;
    private protected readonly Entity _wrong;

    protected RaidTown()
    {
        (_town, _city, _, _) = Neighbors.Two([(Good.Wood, 100), (Good.Bread, 400)], [(Good.Bread, 400), (Good.Wood, 100)]);
        for (var i = 0; i < 8; i++)
        {
            _town.Settler(84 + i, 60).For(_town, _city);
            _town.Settler(12 + i, 60);
        }
        // They are hot, so they come back after two days and not after ten.
        World.Set(new Entity(_city), new Character(100, 100, 50));
        _wrong = World.Create();
        World.Set(_wrong, new Grievance(_city, 0, GrievanceCause.Trees, Zone.West, 0, SmallTown.At(60, 55), 40, Talks.Failed, -4 * Day, 3));
    }

    protected World World => _town.World;

    protected Raid? Raid => World.All<Raid>().Select(item => item.Component).SingleOrDefault();

    protected bool Has(NoticeKind kind) => World.All<Notice>().Any(item => item.Component.Kind == kind);

    protected Entity[] Soldiers => [.. Ownership.All<Duty>(World, _city).Select(item => item.Entity)];

    protected void Close() =>
        World.Set(World.Create(), new Relation(_city, 0, RelationReasons.None, Stance.Closed, 0, LastMessage: 0));

    protected void Ground() => _town.Building(BuildingType.TrainingGround, 96, 60, 0, (Good.Spear, 4), (Good.Sword, 4), (Good.Shield, 4)).For(_town, _city);

    protected void Refuse()
    {
        Close();
        Ground();
        _town.Answer(Purpose.ThreatenForHarm, Choice.Refuse);
        Assert.NotNull(Raid);
    }

    protected Entity Fighter(Position place, Good weapon)
    {
        var person = _town.Settler(24, 50);
        World.Set(person, place);
        World.Set(person, new Hands(weapon, 1, Good.Shield));
        return person;
    }

    // A raider who only stands there.
    protected Entity Target(Position at)
    {
        var foe = Soldiers[0];
        World.Set(foe, at);
        World.Remove<Duty>(foe);
        World.Set(foe, new Controlled());
        return foe;
    }
}
