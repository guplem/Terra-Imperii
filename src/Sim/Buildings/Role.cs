namespace Terra.Sim.Buildings;

/// <summary>
/// What a building is for the city. The rules ask for the role and never for one building, so a role can have many of them,
/// such as three homes. All peoples share the roles, and each one has its own buildings for them.
/// </summary>
public enum Role : byte
{
    None,
    Home,
    Store,

    /// <summary>Its people cut trees.</summary>
    Wood,

    /// <summary>Its people dig stone.</summary>
    Stone,

    Farm,
    Mill,

    /// <summary>It makes the food that people eat from what the mill or the farm gives.</summary>
    Kitchen,

    Water,
    Road,
    Canal,
    Bridge,
    Temple,
    Market,
    School,

    /// <summary>People learn to fight here.</summary>
    Training,

    /// <summary>It keeps animals.</summary>
    Herd,

    Weaver,

    /// <summary>Its people gather what the land gives.</summary>
    Gather,

    /// <summary>Free people make tools here for all.</summary>
    Tools,

    /// <summary>Animals that carry and pull eat and sleep here.</summary>
    Stable,

    /// <summary>Its people dig clay.</summary>
    Clay,

    /// <summary>It makes pots.</summary>
    Potter,

    /// <summary>It burns bricks and tiles from clay.</summary>
    Kiln,

    /// <summary>Its people hunt.</summary>
    Hunt,

    /// <summary>Its people deal with the neighbors. See <c>Sim.Deals.Squares</c>.</summary>
    Square,

    /// <summary>Its people split large blocks out of the rock.</summary>
    Blocks,

    /// <summary>Its people dig ore.</summary>
    Ore,

    /// <summary>It burns logs to charcoal.</summary>
    Charcoal,

    /// <summary>It melts ore to bars of metal.</summary>
    Smelter,
}
