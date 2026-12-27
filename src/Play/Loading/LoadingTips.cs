namespace Terra.Play.Loading;

/// <summary>The short facts below the map while a city comes. Each one is true for each people.</summary>
public static class LoadingTips
{
    /// <summary>The names of the facts. The words are `loading.tip.` with the name.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        "Roof", "Path", "Stump", "Ford", "Pause", "RightClick",
        "DoubleClick", "Idle", "Home", "Save", "Rotate", "Lead",
        "Winter", "DryGround", "Families", "Visits", "LessWork", "Seasons",
        "Hours", "Mile", "Wages", "Papyrus", "Meander", "Purple",
    ];

    /// <summary>The key of its words.</summary>
    public static string Key(string tip) => $"loading.tip.{tip}";

    /// <summary>Another tip than the last one.</summary>
    /// <param name="last">The last tip, or an empty text.</param>
    /// <param name="any">Any number that is not below zero.</param>
    public static string Next(string last, int any)
    {
        var others = All.Where(tip => tip != last).ToArray();
        return others[any % others.Length];
    }
}
