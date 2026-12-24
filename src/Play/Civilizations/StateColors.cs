namespace Terra.Play.Civilizations;

/// <summary>
/// Green, amber and red for the state of a thing. They are the same for each civilization, because they have a meaning. A
/// text needs a darker one than a bar. A state also has a sign or a form, because not everybody sees these colors.
/// </summary>
public static class StateColors
{
    public const string Good = "4c6620";
    public const string Care = "854c00";
    public const string Bad = "a5331d";
    public const string GoodBar = "647f30";
    public const string CareBar = "ab6a08";
    public const string BadBar = "b03a24";

    public static IReadOnlyList<string> Texts { get; } = [Good, Care, Bad];

    public static IReadOnlyList<string> Bars { get; } = [GoodBar, CareBar, BadBar];
}
