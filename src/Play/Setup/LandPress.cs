namespace Terra.Play.Setup;

/// <summary>What a double click or the key Enter does on a land of the list. Neither of them starts a game.</summary>
public enum LandPress
{
    /// <summary>The same as one click.</summary>
    Choose,

    /// <summary>The land stays chosen, and the keyboard goes to "Start", so the next Enter begins.</summary>
    GoToStart,

    /// <summary>A click that was meant for another page. It chooses nothing.</summary>
    Stray,
}

public static class LandPresses
{
    /// <param name="isEnter">The key that accepts.</param>
    /// <param name="isDoubleClick">The second click of a double click.</param>
    /// <param name="wasPressed">The first click was on this card too, and not on the page before.</param>
    public static LandPress Of(bool isEnter, bool isDoubleClick, bool wasPressed) =>
        isDoubleClick && !wasPressed ? LandPress.Stray : isEnter ? LandPress.GoToStart : LandPress.Choose;
}
