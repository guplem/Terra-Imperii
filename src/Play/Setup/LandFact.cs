using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Play.Setup;

/// <summary>What a fact is about. The page of a new game has a sign for each one.</summary>
public enum LandTopic
{
    Fields,
    Woods,
    River,
    Stone,
}

/// <summary>One thing that a player wants to know about a land before the start, such as how far the stone is.</summary>
/// <param name="Topic">What it is about.</param>
/// <param name="Level">0 is little or far, and 2 is much or near.</param>
public readonly record struct LandFact(LandTopic Topic, int Level)
{
    // A person walks this far to work without a new home.
    private const long Near = 200_000;

    // The measures of the real places and of the first new lands lie on both sides of each limit.
    private const int GoodField = 60;
    private static readonly (int Some, int Much) FieldShare = (30, 45);
    private static readonly (int Some, int Much) Trees = (900, 1500);

    // The same limits for the river and the stone, so the player can compare them.
    private static readonly (long Some, long Near) Away = (250_000, 150_000);

    /// <summary>The key of its text.</summary>
    public string Words => $"land.{Topic}.{Level}";

    /// <summary>Each fact that a land can have.</summary>
    public static IEnumerable<LandFact> All =>
        Enum.GetValues<LandTopic>().SelectMany(topic => Enumerable.Range(0, 3).Select(level => new LandFact(topic, level)));

    /// <summary>The facts of the land around the first huts, one for each topic.</summary>
    public static IReadOnlyList<LandFact> Of(World world)
    {
        var land = world.All<Land>()[0].Component;
        var (cells, good, stone) = (0, 0, long.MaxValue);
        for (var row = 0; row < land.Rows; row++)
        {
            for (var column = 0; column < land.Columns; column++)
            {
                var (x, z) = (column * Land.CellSize, row * Land.CellSize);
                var away = Square(x - land.Start.X, z - land.Start.Z);
                if (land.GroundAt(x, z) == Ground.Stone)
                {
                    stone = Math.Min(stone, away);
                }
                if (away <= Near * Near)
                {
                    cells++;
                    good += land.FertilityAt(x, z) >= GoodField ? 1 : 0;
                }
            }
        }
        var trees = world.All<Tree>().Count(tree => world.Get<Position>(tree.Entity) is var at && Square(at.X - land.Start.X, at.Z - land.Start.Z) <= Near * Near);
        return
        [
            new(LandTopic.Fields, LevelOf(100 * good / Math.Max(1, cells), FieldShare)),
            new(LandTopic.Woods, LevelOf(trees, Trees)),
            new(LandTopic.River, NearLevel(Square(land.FreshWaterDistance((int)land.Start.X, (int)land.Start.Z), 0))),
            new(LandTopic.Stone, NearLevel(stone)),
        ];
    }

    private static int LevelOf(int value, (int Some, int Much) limits) => value >= limits.Much ? 2 : value >= limits.Some ? 1 : 0;

    /// <param name="away">The square of the distance.</param>
    private static int NearLevel(long away) => away <= Away.Near * Away.Near ? 2 : away <= Away.Some * Away.Some ? 1 : 0;

    private static long Square(long x, long z) => (x * x) + (z * z);
}
