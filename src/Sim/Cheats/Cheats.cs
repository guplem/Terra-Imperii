namespace Terra.Sim.Cheats;

/// <summary>What a cheat gives. Its number travels between computers and its name stands in the saves.</summary>
public enum CheatKind : byte
{
    Wood,
    Stone,
    Food,
    Coins,
    Build,
    Knowledge,
    Map,
}

/// <summary>
/// This city used a cheat. It is a component of its own entity, and it stays for ever, so a save and a load remember it: the
/// profile of a player takes no achievement from after <paramref name="Since"/>.
/// </summary>
/// <param name="City">The number of the city.</param>
/// <param name="Since">The tick of the first cheat.</param>
/// <param name="SeesAll">The cheat of the map: the city looks at the whole land from then on.</param>
public sealed record CheatedCity(int City, long Since, bool SeesAll);

/// <summary>Somebody used a cheat, for all players to read. It goes away after a few seconds.</summary>
/// <param name="Tick">When.</param>
/// <param name="Kind">Which cheat.</param>
/// <param name="By">The name of the player in a shared city, or empty.</param>
public sealed record CheatNews(long Tick, CheatKind Kind, string By);
