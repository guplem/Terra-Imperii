namespace Terra.Game.People;

/// <summary>The animations of one manner: its own versions, and for each other kind the one of everybody.</summary>
internal sealed class ClipSet
{
    // The file has a name such as `CutRightSpear` only where a spear or a bow needs other arms.
    private static readonly string[] Weapons = [string.Empty, "Spear", "Bow"];
    private static readonly string[] Walks = ["Walk", "WalkTool", "CarryShoulder", "CarryArms", "Pull", "Lead"];
    private readonly Dictionary<string, Clip> _byKind = [];
    private readonly Clip[,] _moves = new Clip[Enum.GetValues<Move>().Length, Weapons.Length];

    private readonly Dictionary<Clip, Clip> _brisk = [];

    public ClipSet(IReadOnlyCollection<Clip> clips, Manner manner)
    {
        foreach (var clip in clips.Where(clip => clip.Who is null || clip.Who == manner.Rest || clip.Who == manner.Walk))
        {
            _byKind.Add(clip.Kind, clip);
        }
        foreach (var walk in Walks)
        {
            _brisk.Add(_byKind[walk], _byKind["Brisk" + walk]);
        }
        foreach (var move in Enum.GetValues<Move>())
        {
            for (var i = 0; i < Weapons.Length; i++)
            {
                _moves[(int)move, i] = _byKind.TryGetValue(move + Weapons[i], out var clip) ? clip : _byKind[move.ToString()];
            }
        }
    }

    /// <summary>The brisk walk with the same things in the hands as this walk, or null when the clip is not a walk.</summary>
    public Clip? BriskFor(Clip walk) => _brisk.GetValueOrDefault(walk);

    /// <summary>A kind, such as `Walk` or `HoldArms`.</summary>
    public Clip this[string kind] => _byKind[kind];

    /// <summary>The movement with the arms for the things in the hands.</summary>
    public Clip Of(Move move, Tool tool, LeftHand left) => _moves[(int)move, left == LeftHand.Bow ? 2 : tool is Tool.Spear or Tool.WoodSpear or Tool.StoneSpear ? 1 : 0];
}
