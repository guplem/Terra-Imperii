using Godot;
using Terra.Play.Time;
using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Pastimes;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Moments;

/// <summary>
/// The evening of a new stage: petals fall one time, when most of the people stand around the place. The camera does not move, so only
/// a player who looks there sees it.
/// </summary>
internal sealed partial class StageEvening(GameClock clock, Petals petals) : Node
{
    // The others are still on their way, or they sleep.
    private const int LeastShare = 2;
    private long _done = -1;
    private long _looked = -1;

    public StageEvening()
        : this(null!, null!)
    {
    }

    public override void _Process(double delta)
    {
        var world = clock.Shown;
        if (world.Now / SimWorld.TicksPerSecond == _looked || StageRules.Reached(world) is not { Feast: { } place } reached || reached.FeastAt == _done)
        {
            return;
        }
        _looked = world.Now / SimWorld.TicksPerSecond;
        var there = Ownership.All<Doing>(world, Ownership.FirstCity).Count(item => item.Component.Act.Deed == Deed.Celebrate);
        if (StageFeast.IsNow(world, Ownership.FirstCity) && there * LeastShare >= StageRules.People(world))
        {
            _done = reached.FeastAt;
            petals.Fall(new(place.X / 1000f, place.Z / 1000f));
        }
    }
}
