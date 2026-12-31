using Terra.Sim.Achievements;
using Terra.Sim.Cheats;
using Terra.Sim.Core;

namespace Terra.Play.Achievements;

/// <summary>
/// Finds what is new for the player. All achievements of one look come together, so an old city gives one message and
/// not ten.
/// </summary>
/// <param name="start">The city when the player opened it. What it has is not news.</param>
/// <param name="wins">The wins that the player saw, from the save. See <see cref="Wins"/>.</param>
public sealed class Rewards(World start, string wins)
{
    private const char Between = ',';
    private readonly HashSet<Achievement> _known = [.. Of(start)];
    private readonly HashSet<string> _seen = [.. wins.Split(Between, StringSplitOptions.RemoveEmptyEntries)];
    private long _revision = -1;

    /// <summary>The wins that the player saw, for the save. It keeps the names of a newer game too.</summary>
    public string Wins => string.Join(Between, _seen.Order(StringComparer.Ordinal));

    /// <summary>All that a city has.</summary>
    public static IEnumerable<Achievement> Of(World world) => world.All<Earned>().Select(item => item.Component.Achievement);

    /// <summary>The achievements that came since the last look, in the order of the table.</summary>
    public IReadOnlyList<Achievement> Look(World world)
    {
        if (world.Revision<Earned>() == _revision)
        {
            return [];
        }
        _revision = world.Revision<Earned>();
        return [.. Of(world).Where(_known.Add).Order()];
    }

    /// <summary>The branches with a win that the player did not see yet. An old city can have more than one, and one page says them all.</summary>
    public IReadOnlyList<Branch> NewWins(World world) => [.. world.All<Won>().Select(item => item.Component.Branch).Where(branch => !_seen.Contains($"{branch}")).Order()];

    /// <summary>
    /// What of these goes to the profile of the player: only what the city got before its first cheat. A save keeps that
    /// moment, so no load brings the later ones.
    /// </summary>
    public static Profile ForProfile(World world, IReadOnlyList<Achievement> news, long at, string city)
    {
        var cheat = CheatRules.Of(world)?.Since ?? long.MaxValue;
        return Profile.Of(
            world.All<Earned>().Where(item => item.Component.At < cheat && news.Contains(item.Component.Achievement)).Select(item => item.Component.Achievement),
            at, city, world.All<Won>().Where(item => item.Component.At < cheat).Select(item => item.Component.Branch));
    }

    public void Saw(IEnumerable<Branch> branches) => _seen.UnionWith(branches.Select(branch => $"{branch}"));
}
