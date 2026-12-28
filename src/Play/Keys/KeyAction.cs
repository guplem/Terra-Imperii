namespace Terra.Play.Keys;

/// <summary>The groups of the page of the keys, in its order.</summary>
public enum KeyGroup
{
    Camera,
    People,
    Building,
    Menu,
    Time,
    Body,
}

/// <summary>The moments when a key works. Two actions can share a key when they never work at the same moment.</summary>
[Flags]
public enum KeyTime
{
    None = 0,

    /// <summary>People are selected.</summary>
    People = 1,

    /// <summary>A building that is not ready is selected.</summary>
    Site = 2,

    /// <summary>A building that comes down is selected.</summary>
    Demolition = 4,

    /// <summary>A ready building is selected.</summary>
    House = 8,

    /// <summary>The pointer holds a building.</summary>
    Placing = 16,

    // One moment for each tab of the menu of buildings, in the order of `MenuType`.
    Essentials = 32,
    Food = 64,
    Materials = 128,
    Workshops = 256,
    Ways = 512,
    Community = 1024,
    Military = 2048,

    /// <summary>The player is one of the people.</summary>
    Body = 4096,

    City = People | Site | Demolition | House,
    Menu = Essentials | Food | Materials | Workshops | Ways | Community | Military,

    /// <summary>All moments with the camera of the city.</summary>
    Above = City | Placing | Menu,
    Always = Above | Body,
}

/// <summary>One thing that a key does.</summary>
/// <param name="Name">Its name in the settings file and in the texts, such as <c>[Build]</c>.</param>
/// <param name="Words">The key of the text that says what it does.</param>
/// <param name="Group">Its place on the page of the keys.</param>
/// <param name="At">When it works.</param>
/// <param name="Key">The key at the start.</param>
public sealed record KeyAction(string Name, string Words, KeyGroup Group, KeyTime At, string Key)
{
    /// <summary>Both can work at the same moment, so they need two keys.</summary>
    public bool Meets(KeyAction other) => this != other && (At & other.At) != 0;
}
