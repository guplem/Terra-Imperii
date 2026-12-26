namespace Terra.Play.Words;

/// <summary>A text that nobody wrote out yet: its key and its values. So one state has a whole sentence for a tip, and few words for a panel.</summary>
/// <param name="Key">The key of the sentence.</param>
/// <param name="Values">What stands in the places {0}, {1} and so on.</param>
internal sealed record Saying(string Key, params object[] Values)
{
    public string In(Texts texts) => Values.Length == 0 ? texts[Key] : texts[Key, Values];
}
