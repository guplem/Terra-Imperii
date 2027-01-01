namespace Terra.Sim.Buildings;

/// <summary>Each building of each people. Its row is in <see cref="BuildingKinds"/>.</summary>
public enum BuildingType : byte
{
    Hut,
    Store,
    WoodCamp,

    /// <summary>It gives small stones. In Rome it is a small pit.</summary>
    Quarry,
    Farm,
    Mill,
    Bakery,
    Well,
    Road,
    BrickHouse,
    Temple,
    Market,
    School,
    TrainingGround,
    Sheepfold,
    Weaver,
    Canal,
    Footbridge,
    GatherersCamp,
    ToolBench,
    Stable,

    // The first stage of Rome: mud, branches and straw.
    Shelter,
    FieldChest,
    ChoppingPlace,
    DugWell,
    Shrine,

    ClayPit,
    Potter,

    /// <summary>A dome of clay that bakes the bread.</summary>
    Oven,

    /// <summary>A roof of branches with a rack for spears and a pole for the game.</summary>
    HuntersCamp,

    /// <summary>Round arches on piers, wide enough for two carts.</summary>
    StoneBridge,

    /// <summary>Trodden ground with a post, a figure of straw and a rack for some spears.</summary>
    TrainingClearing,

    /// <summary>Trodden earth with a banner, where the city deals with its neighbors.</summary>
    Square,

    // The second stage of Rome: posts and beams, with mud between them.
    TimberHouse,
    TimberTemple,

    /// <summary>A cut rock with steps and a crane. It gives blocks, and a <see cref="Quarry"/> small stones.</summary>
    BlockQuarry,

    // The special stores: see StoreKinds.
    Granary,
    Yard,
    Armory,

    // The town of brick.
    /// <summary>A tall oven that burns bricks and tiles.</summary>
    Kiln,
    Warehouse,

    /// <summary>A large farm around a yard.</summary>
    EstateFarm,

    // The city of metal.
    /// <summary>A hole in a red hill. It gives ore.</summary>
    Mine,

    /// <summary>Logs under a cover of earth that burn slowly.</summary>
    CharcoalMound,

    /// <summary>A tall oven of clay that melts ore.</summary>
    Smelter,

    /// <summary>It makes the tools of metal, and all that a <see cref="ToolBench"/> makes.</summary>
    Smithy,
}
