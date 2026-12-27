namespace Terra.Play.Details;

/// <summary>
/// The lowest ground of each part of the land. A shadow ends there. Without it, the shadow of a tree on a hill goes on
/// below the ground, and the card draws many trees whose shadow nobody can see.
/// </summary>
public sealed class LowGround
{
    private const float Side = 64;
    private const float Step = 8;

    // The bed of a canal is lower than the ground, and a small hole can lie between two steps.
    private const float Room = 4;

    private readonly float _from;
    private readonly int _count;
    private readonly float[] _low;

    /// <param name="heightAt">The height of the ground at a place, in metres.</param>
    /// <param name="from">The first place in both directions.</param>
    /// <param name="to">The last place in both directions.</param>
    public LowGround(Func<float, float, float> heightAt, float from, float to)
    {
        (_from, _count) = (from, (int)MathF.Ceiling((to - from) / Side));
        _low = new float[_count * _count];
        Parallel.For(0, _low.Length, i =>
        {
            var low = float.MaxValue;
            for (var z = 0f; z <= Side; z += Step)
            {
                for (var x = 0f; x <= Side; x += Step)
                {
                    low = MathF.Min(low, heightAt(from + (i % _count * Side) + x, from + (i / _count * Side) + z));
                }
            }
            _low[i] = low - Room;
        });
    }

    /// <summary>A height that no ground near a place is below.</summary>
    public float Near(float x, float z, float reach)
    {
        int Part(float place) => Math.Clamp((int)MathF.Floor((place - _from) / Side), 0, _count - 1);
        var low = float.MaxValue;
        for (var row = Part(z - reach); row <= Part(z + reach); row++)
        {
            for (var column = Part(x - reach); column <= Part(x + reach); column++)
            {
                low = MathF.Min(low, _low[(row * _count) + column]);
            }
        }
        return low;
    }
}
