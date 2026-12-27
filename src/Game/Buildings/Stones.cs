using Godot;

namespace Terra.Game.Buildings;

/// <summary>Finds the closed things in a mesh, such as the stones of a wall. Two things share no corner.</summary>
internal static class Stones
{
    /// <summary>For each triangle, the middle of the thing that has it. The middle is the one of the box around it.</summary>
    /// <param name="corners">Three corners for each triangle.</param>
    public static Vector3[] MiddleOfEach(IReadOnlyList<Vector3> corners)
    {
        var places = new Dictionary<Vector3I, int>();
        var above = new List<int>();
        int Top(int one)
        {
            while (above[one] != one)
            {
                one = above[one] = above[above[one]];
            }
            return one;
        }
        var ids = new int[corners.Count];
        for (var i = 0; i < corners.Count; i++)
        {
            var key = (Vector3I)(corners[i] * 5000).Round();
            if (!places.TryGetValue(key, out ids[i]))
            {
                places[key] = ids[i] = above.Count;
                above.Add(ids[i]);
            }
            if (i % 3 != 0)
            {
                above[Top(ids[i])] = Top(ids[i - 1]);
            }
        }
        var boxes = new Dictionary<int, Aabb>();
        for (var i = 0; i < corners.Count; i++)
        {
            var top = Top(ids[i]);
            boxes[top] = boxes.TryGetValue(top, out var box) ? box.Expand(corners[i]) : new(corners[i], Vector3.Zero);
        }
        return [.. Enumerable.Range(0, corners.Count / 3).Select(i => boxes[Top(ids[i * 3])].GetCenter())];
    }

    /// <summary>The middle of each thing.</summary>
    public static Vector3[] Of(IReadOnlyList<Vector3> corners) => [.. MiddleOfEach(corners).Distinct()];
}
