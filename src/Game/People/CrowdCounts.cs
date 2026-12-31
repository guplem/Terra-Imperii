namespace Terra.Game.People;

public sealed partial class Crowd
{
    /// <summary>Counts the people of each step of detail. The last number counts the hidden ones.</summary>
    public void CountDetails(int[] counts)
    {
        foreach (var person in _people)
        {
            counts[person.Level.Now < 0 ? counts.Length - 1 : Math.Min(person.Level.Now, counts.Length - 2)]++;
        }
    }
}
