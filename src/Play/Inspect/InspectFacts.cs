namespace Terra.Play.Inspect;

/// <summary>
/// What only the screen knows. It has numbers, and three texts that come from the program and the computer. It never has a
/// name of a person or a computer, a path or an address, because a screenshot goes into a public issue.
/// </summary>
public sealed record InspectFacts
{
    public string Version { get; init; } = "";

    /// <summary>The tick of this picture, with its part.</summary>
    public double Ticks { get; init; }

    /// <summary>0 while the game waits.</summary>
    public int Speed { get; init; }

    /// <summary>The players of a shared city, or 0 for a player alone.</summary>
    public int Players { get; init; }

    public bool IsHost { get; init; }

    /// <summary>x, z, zoom, turn, tilt, as `--view=` takes them.</summary>
    public string View { get; init; } = "";

    /// <summary>The player leads a body, so the view above is only near its camera.</summary>
    public bool IsLed { get; init; }

    /// <summary>The place below the pointer, in millimetres, or null.</summary>
    public (int X, int Z)? Below { get; init; }

    public double Fps { get; init; }

    public double SlowestFps { get; init; }

    public double LongestMs { get; init; }

    public double ProcessorMs { get; init; }

    public double CardMs { get; init; }

    public double TickMs { get; init; }

    public long Triangles { get; init; }

    public long DrawCalls { get; init; }

    public long MemoryMb { get; init; }

    /// <summary>What the game needed to make the last text.</summary>
    public double OwnMs { get; init; }

    public int PeopleSeen { get; init; }

    public int AnimalsSeen { get; init; }

    public int TreesSeen { get; init; }

    public int PilesSeen { get; init; }

    public int BuildingsSeen { get; init; }

    public int CartsSeen { get; init; }

    public string Quality { get; init; } = "";

    public bool IsLowered { get; init; }

    public double Scale { get; init; }

    public int Limit { get; init; }

    /// <summary>How many people have each step of detail, from near to far. The last number counts the hidden ones.</summary>
    public IReadOnlyList<int> PeopleDetails { get; init; } = [];

    /// <summary>The same for the trees.</summary>
    public IReadOnlyList<int> TreeDetails { get; init; } = [];

    public double PlantReach { get; init; }

    public double ShadowReach { get; init; }

    public double Grass { get; init; }

    public string Card { get; init; } = "";

    public string Processor { get; init; } = "";

    public (int Width, int Height) Window { get; init; }

    /// <summary>The height of the floor of the building that the text shows, in metres.</summary>
    public double? Floor { get; init; }
}
