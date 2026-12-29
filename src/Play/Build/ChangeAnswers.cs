using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;

namespace Terra.Play.Build;

/// <summary>
/// What the replace tool can do with the selection, for a card that asks for each picture. A farm looks for a place around its
/// field, so an answer stays for a moment. A click asks the rules again.
/// </summary>
public sealed class ChangeAnswers
{
    /// <summary>Two seconds.</summary>
    private const int Stays = 2 * World.TicksPerSecond;

    private (Design Design, string Places, long At, int Work, Replacing Change)? _last;

    public Replacing Of(World world, IReadOnlyList<int> selected, Design design)
    {
        var (places, at) = (string.Join(',', selected), world.Now / Stays);

        // In a pause no time goes on, but a new site can stand in the way.
        var work = world.All<Building>().Count + world.All<Site>().Count + world.All<Demolition>().Count;
        if (_last is { } last && last.Design == design && last.Places == places && last.At == at && last.Work == work)
        {
            return last.Change;
        }
        var change = Replacing.Of(world, selected, design);
        _last = (design, places, at, work, change);
        return change;
    }
}
