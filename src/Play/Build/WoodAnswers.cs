using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Play.Build;

/// <summary>
/// The wood around a camp, for the pointer and the panel. It asks for the true ways, so an answer stays for two seconds.
/// </summary>
public sealed class WoodAnswers
{
    private const int Stays = 2 * World.TicksPerSecond;

    private readonly WoodNear _near = new(new Ways());
    private readonly Dictionary<Entity, (Building Camp, long At, WoodSupply Wood)> _last = [];

    /// <param name="world">The world.</param>
    /// <param name="camp">The camp, or the plan of one.</param>
    /// <param name="self">The entity of a camp that stands already.</param>
    public WoodSupply Of(World world, Building camp, Entity self = default)
    {
        if (_last.TryGetValue(self, out var last) && last.Camp == camp && last.At == world.Now / Stays)
        {
            return last.Wood;
        }
        var wood = _near.Of(world, camp, Ownership.FirstCity, self);
        _last[self] = (camp, world.Now / Stays, wood);
        return wood;
    }

    /// <summary>The cells where the people of this camp cut trees. See <see cref="WoodNear.Nearness"/>.</summary>
    public byte[] Nearness(World world, Building camp) => _near.Nearness(world, camp, Ownership.FirstCity);
}
