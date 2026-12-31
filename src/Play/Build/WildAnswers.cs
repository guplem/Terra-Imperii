using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Paths;
using Terra.Sim.Wilds;

namespace Terra.Play.Build;

/// <summary>
/// What the people of a gatherers' camp find, for the pointer, the ground and the things that shine, and what a flock finds. It
/// asks for the true ways, so an answer stays for two seconds.
/// </summary>
public sealed class WildAnswers
{
    private const int Stays = 2 * World.TicksPerSecond;

    private readonly WildNear _near = new(new Ways());
    private readonly Dictionary<Entity, (Building Camp, long At, IReadOnlyList<WildSource> Sources)> _last = [];
    private readonly Pastures _pastures = new(new Ways());
    private (Building Fold, long At, (bool Grass, bool Water) Found)? _grazing;
    private BuildingType? _held;
    private Good? _lacking;

    /// <param name="world">The world.</param>
    /// <param name="camp">The camp, or the plan of one.</param>
    /// <param name="self">The entity of a camp that stands already.</param>
    public IReadOnlyList<WildSource> Of(World world, Building camp, Entity self = default)
    {
        if (_last.TryGetValue(self, out var last) && last.Camp == camp && last.At == world.Now / Stays)
        {
            return last.Sources;
        }
        var sources = _near.Of(world, camp, Ownership.FirstCity);
        _last[self] = (camp, world.Now / Stays, sources);
        return sources;
    }

    /// <summary>What the flock of this fold finds. See <see cref="Pastures.Around"/>.</summary>
    public (bool Grass, bool Water) Grazing(World world, Building fold)
    {
        if (_grazing is { } last && last.Fold == fold && last.At == world.Now / Stays)
        {
            return last.Found;
        }
        var found = _pastures.Around(world, fold, Ownership.FirstCity);
        _grazing = (fold, world.Now / Stays, found);
        return found;
    }

    /// <summary>What the player has in the hand now.</summary>
    public void Hold(BuildingType? type)
    {
        if (type != _held)
        {
            (_held, _lacking) = (type, null);
        }
    }

    /// <summary>It is chosen when a building comes into the hand, so the colors stay while the player looks.</summary>
    public Good Lacking(World world) => _lacking ??= WildNear.Lacking(world, Ownership.FirstCity);
}
