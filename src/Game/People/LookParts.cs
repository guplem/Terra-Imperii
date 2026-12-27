using Godot;

namespace Terra.Game.People;

/// <summary>What the choosers of all peoples share.</summary>
internal static class LookParts
{
    private const int GrownUp = 14;
    private const int OldAge = 55;

    public static readonly Color[] Greys = Colors("D8D2C6", "BDB6AB", "A39B90", "E4DFD5");

    public static bool IsOld(int age) => age >= OldAge;

    public static Figure FigureOf(bool male, int age) => age switch
    {
        < GrownUp => male ? Figure.Boy : Figure.Girl,
        >= OldAge => male ? Figure.OldMan : Figure.OldWoman,
        _ => male ? Figure.Man : Figure.Woman,
    };

    public static float HeightOf(Figure figure, int age) => figure switch
    {
        Figure.Boy or Figure.Girl => 0.86f + (Mathf.Clamp(age - 3, 0, 11) * 0.066f),
        Figure.Man => 1.70f,
        Figure.OldMan => 1.65f,
        Figure.Woman => 1.61f,
        _ => 1.55f,
    };

    public static Color Vary(Color color, ref Dice random, float amount = 0.06f)
    {
        var light = random.Between(1 - amount, 1 + amount);
        var warm = random.Between(-amount, amount) * 0.3f;
        return new Color(Mathf.Clamp((color.R * light) + warm, 0, 1), Mathf.Clamp(color.G * light, 0, 1), Mathf.Clamp((color.B * light) - warm, 0, 1));
    }

    public static Color[] Colors(params string[] codes) => [.. codes.Select(code => new Color(code))];

    /// <summary>Random numbers from the number of the person. They have no effect on the rules.</summary>
    public struct Dice(int id)
    {
        private uint _state = ((uint)id * 2654435761u) ^ 0x9E3779B9u;

        public int Below(int limit) => (int)(Next() % (uint)limit);

        public float Between(float low, float high) => low + ((high - low) * (Next() & 0xFFFF) / 65535f);

        public T Pick<T>(T[] list) => list[Below(list.Length)];

        private uint Next()
        {
            _state += 0x6D2B79F5u;
            var mixed = (_state ^ (_state >> 15)) * (_state | 1);
            mixed ^= mixed + ((mixed ^ (mixed >> 7)) * (mixed | 61));
            return (mixed ^ (mixed >> 14)) >> 4;
        }
    }
}
