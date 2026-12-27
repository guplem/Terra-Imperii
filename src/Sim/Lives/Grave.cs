using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Living;

namespace Terra.Sim.Lives;

/// <summary>
/// A grave. It is an entity of its own with a <see cref="Life"/>, and with a <see cref="Position"/> as soon as it has a
/// place. It stays for ever.
/// </summary>
/// <param name="Name">Who lies here.</param>
/// <param name="Born">The tick of the birth.</param>
/// <param name="Died">The tick of the death.</param>
/// <param name="Cause">The cause of the death.</param>
/// <param name="Partner">The number of the husband or the wife, or 0.</param>
/// <param name="Mother">The number of the mother, or 0.</param>
/// <param name="Builders">The people who made it. It keeps their form.</param>
/// <param name="WasRemembered">The player remembered this person.</param>
/// <param name="Laid">The tick when the first visitor laid the stone, 0 before that, or <see cref="NoPlace"/>.</param>
/// <param name="Yard">The number of the first grave of the same graveyard.</param>
/// <param name="Place">Where the person died, so that the news shows it.</param>
public sealed record Grave(
    Named Name, long Born, long Died, DeathCause Cause, int Partner, int Mother, Civilization Builders, bool WasRemembered,
    long Laid = 0, int Yard = 0, Position? Place = null)
{
    /// <summary>The land has no room for it. It goes away when its news is old.</summary>
    public const long NoPlace = -1;

    /// <summary>The player can see it.</summary>
    public bool IsLaid => Laid > 0;

    /// <summary>The age of the person at the death, in years.</summary>
    public int Age => Body.Age(new(Name.Sex, Born, 0, 0, 0), Died);
}

/// <summary>This person wants to go to the grave of somebody.</summary>
/// <param name="Grave">The number of the grave.</param>
/// <param name="Since">The tick of the wish.</param>
/// <param name="Place">The own place before the grave, so that nobody stands in another one.</param>
public sealed record Farewell(int Grave, long Since, int Place);
