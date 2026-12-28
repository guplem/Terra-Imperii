using Godot;
using Terra.Play.Time;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Pastimes;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Moments;

/// <summary>
/// The evening of a new stage: petals fall one time, when most of those who come stand around the fire. The camera does not move, so only
/// a player who looks there sees it.
/// </summary>
internal sealed partial class StageEvening(GameClock clock, Petals petals) : Node
{
    // The feast of a reward has no rings, so its petals go a little further.
    private const float Around = 5;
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
        if (StageFeast.IsFull(world, Ownership.FirstCity))
        {
            _done = reached.FeastAt;
            petals.Fall(new(place.X / 1000f, place.Z / 1000f), Around);
        }
    }
}
