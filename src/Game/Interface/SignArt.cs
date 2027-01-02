namespace Terra.Game.Interface;

/// <summary>
/// The drawings of the signs, as parts of an SVG picture (shapes with true curves) of 24 x 24. They look carved, as on a
/// seal: {a} is the dark form with an edge of 1.6 or more, {b} is the side in the light, and {c} is a cut through to the
/// ground. A sign for less than 16 pixels stays simple. `--signs=all` shows them all. Only the coin has colors of its own.
/// </summary>
internal static class SignArt
{
    private const string Mallet = """
        <g transform="rotate(-42 12 12)"><path fill="{a}" d="M9.9 9h4.2l.6 13a2.7 2.7 0 0 1-5.4 0Z"/><path fill="{b}" d="M11.2 10h1.2l.2 12.4a.8.8 0 0 1-1.6-.4Z"/>
        <rect fill="{a}" x="3.4" y="1.4" width="17.2" height="9.2" rx="2"/><path fill="{b}" d="M5.8 2.9h12.4a1 1 0 0 1 1 1v2.7H4.8V3.9a1 1 0 0 1 1-1Z"/><path stroke="{a}" stroke-width="1.2" d="M8.2 2v8M15.8 2v8"/></g>
        """;

    private const string Heart = """
        <path fill="{a}" d="M12 22.2C5 17 1 13.1 1 8.5 1 4.8 3.8 2.2 7.2 2.2c2 0 3.7.9 4.8 2.5 1.1-1.6 2.8-2.5 4.8-2.5C20.2 2.2 23 4.8 23 8.5c0 4.6-4 8.5-11 13.7Z"/>
        <path fill="{b}" d="M10.6 17.8C5.4 13.7 2.8 11.4 2.8 8.5 2.8 5.8 4.8 4 7.2 4c2.2 0 3.8 1.3 4.8 3.7C13 5.3 14.6 4 16.8 4c1 0 1.9.3 2.6.9C14.6 6 10.6 11 10.6 17.8Z"/>
        """;

    private const string Star = """
        <path fill="{a}" stroke="{a}" stroke-width="2" stroke-linejoin="round" d="M12 1.8 15 8.4 22.2 9.2 16.9 14.1 18.3 21.2 12 17.6 5.7 21.2 7.1 14.1 1.8 9.2 9 8.4Z"/>
        <path fill="{b}" d="M11.4 4.8 9.6 9.4 4.9 10 8.4 13.2 7.8 17.4 11.4 12.2Z"/>
        """;

    private const string Shield = """
        <path fill="{a}" d="M12 1C14.7 3 17.6 3.7 21.2 3.7 21.7 13 19 19.4 12 23.2 5 19.4 2.3 13 2.8 3.7 6.4 3.7 9.3 3 12 1Z"/>
        <path fill="{b}" d="M11.6 3.3V21C6.6 17.8 4.5 12.7 4.5 5.3 7.2 5.1 9.5 4.5 11.6 3.3Z"/><circle cx="12" cy="11" r="3.5" fill="{a}"/><circle cx="12" cy="11" r="1.9" fill="{b}"/>
        """;

    private const string Cross = """<path fill="none" stroke="{a}" stroke-width="3" stroke-linecap="round" d="M5.5 5.5 18.5 18.5M18.5 5.5 5.5 18.5"/>""";

    // A sword with its point up. The crossed ones turn it.
    private const string Hilt = """<rect fill="{a}" x="6.6" y="16.8" width="10.8" height="3" rx="1.5"/><path fill="{a}" d="M10.6 19h2.8v4h-2.8Z"/><circle fill="{a}" cx="12" cy="24.2" r="2.4"/><circle fill="{b}" cx="12" cy="24.2" r="1.2"/>""";

    private const string House = """
        <path fill="{a}" d="M9.9 3.5a1.5 1.5 0 0 1 2 0L20.6 11.2 19 13.1 18 12.3V21.9H3.8V12.3L2.8 13.1 1.2 11.2Z"/><path fill="{b}" d="M10.9 6.2 16.3 11V20.2H5.5V11Z"/><path fill="{a}" d="M9 20.2V15.6a1.9 1.9 0 0 1 3.8 0v4.6Z"/>
        """;

    // In the middle of the square, where the other one leaves room for a plus.
    private const string House12 = $"""<g transform="translate(1.1 0)">{House}</g>""";

    private const string FaceGround = """<circle cx="12" cy="12" r="10.4" fill="{a}"/><path fill="{b}" d="M12 3.2A8.8 8.8 0 0 0 3.2 12c0 1.4.3 2.6.8 3.8C4.3 10 8.6 5 16.6 4.5A8.7 8.7 0 0 0 12 3.2Z"/><ellipse cx="8.5" cy="9.8" rx="1.5" ry="1.9" fill="{c}"/><ellipse cx="15.5" cy="9.8" rx="1.5" ry="1.9" fill="{c}"/>""";

    // Money is a thing that the city and the families own, so it is painted: one coin of gold and bronze with a head from
    // the side, and the light from the top left. The person chose the drawing (#631). The dark edge holds it on a gold button.
    private const string Coin = """
        <defs><linearGradient id="gold" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#ffe694"/><stop offset=".55" stop-color="#eab23f"/><stop offset="1" stop-color="#b9741f"/></linearGradient></defs>
        <circle cx="12.3" cy="12.4" r="11.5" fill="#5a330c"/><circle cx="11.5" cy="11.5" r="9.9" fill="url(#gold)"/><circle cx="11.5" cy="11.5" r="7.7" fill="none" stroke="#a96c1c" stroke-width=".9"/>
        <path fill="#83501a" d="M8.6 17.6C10 16.2 10 14.9 9 13.9 6.9 12 6.7 8.6 8.5 6.6 10.4 4.5 14.2 4.8 15.4 7.2 15.9 8.2 15.8 9 15.9 9.7L17.3 12C17.5 12.5 17 12.8 16.3 12.8L16.2 13.9C16.2 15 15.3 15.4 13.9 15.1L13.7 16C13.8 16.8 14.3 17.3 15 17.8 13.1 19.2 10.6 19.1 8.6 17.6Z"/>
        <g fill="none" stroke-linecap="round"><path stroke="#ffefb8" stroke-width="1.1" d="M9.4 7.7C10.8 6.2 13.2 6.2 14.6 7.6"/><path stroke="#fff8d6" stroke-width="1.5" d="M3.5 10.2A8.2 8.2 0 0 1 10 3.5"/></g>
        """;

    public static IReadOnlyDictionary<Sign, string> All { get; } = new Dictionary<Sign, string>
    {
        // The time.
        [Sign.Pause] = """<rect x="4.8" y="4" width="5.8" height="16" rx="1.5" fill="{a}"/><rect x="13.4" y="4" width="5.8" height="16" rx="1.5" fill="{a}"/><path stroke="{b}" stroke-width="1.7" stroke-linecap="round" d="M7 6.3v11M15.6 6.3v11"/>""",
        [Sign.Slow] = Speed(6.5f),
        [Sign.Middle] = Speed(1.8f) + Speed(11.6f),
        [Sign.Fast] = """<g transform="translate(.7 1.7) scale(.86)">""" + Speed(-0.9f) + Speed(7.5f) + Speed(15.9f) + "</g>",

        // People.
        [Sign.Person] = Bust(12, 0),
        [Sign.People] = Pair,
        [Sign.Free] = Bust(8.8f, 0) + Plus(19.2f, 12),
        [Sign.Idle] = Bust(8.8f, 1.5f) + """<path fill="none" stroke="{a}" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" d="M16.2 2.8h5.4l-5.4 6.2h5.4"/>""",
        [Sign.ShowWorkers] = Trio,
        [Sign.TakeControl] = """
            <path stroke="{a}" stroke-width="2.1" stroke-linecap="round" d="M18.3 2.5V22.3"/><path fill="{a}" d="M18 1.5H23.6V8.3L20.8 6.9 18 8.3Z"/>
            <circle cx="10.2" cy="4.2" r="3.6" fill="{a}"/><path fill="none" stroke="{a}" stroke-width="3.6" stroke-linecap="round" stroke-linejoin="round" d="M10.6 15.5 13.4 18.3 13.5 21.3M8.3 15.5 7 18.6 3.3 21.2"/><path fill="none" stroke="{a}" stroke-width="2.8" stroke-linecap="round" stroke-linejoin="round" d="M11.5 10.4 14.2 13 18 11.6"/>
            <path fill="{a}" d="M5.6 10.6C6 8.8 7.6 8.3 9.6 8.3S13 9 13.3 10.6L13.8 17.2H4.9Z"/><path fill="{b}" d="M7.2 11C7.4 10.2 8.3 9.9 9.6 9.9L9.4 15.6H6.7Z"/>
            """,
        [Sign.Follow] = """
            <path fill="{a}" d="M.5 12.2C4.4 6.4 8 3.8 12 3.8s7.6 2.6 11.5 8.4C19.6 18 16 20.2 12 20.2S4.4 18 .5 12.2Z"/><path fill="{c}" d="M3.3 12.4C6.2 8.7 9 7.1 12 7.1s5.8 1.6 8.7 5.3C17.8 16.5 15 18.2 12 18.2s-5.8-1.7-8.7-5.8Z"/>
            <circle cx="12" cy="12.3" r="5" fill="{a}"/><circle cx="12" cy="12.3" r="3.5" fill="{b}"/><circle cx="12" cy="12.3" r="1.7" fill="{a}"/><circle cx="10.5" cy="10.6" r="1.2" fill="{c}"/>
            """,
        [Sign.Feet] = Sole(7, 11.3f, -8) + Sole(16.8f, 8.2f, 8),
        [Sign.Happy] = FaceGround + """<path fill="none" stroke="{c}" stroke-width="2" stroke-linecap="round" d="M7.3 14.2C9.3 17.7 14.7 17.7 16.7 14.2"/>""",
        [Sign.Calm] = FaceGround + """<path fill="none" stroke="{c}" stroke-width="2" stroke-linecap="round" d="M8 15.7H16"/>""",
        [Sign.Sad] = FaceGround + """<path fill="none" stroke="{c}" stroke-width="2" stroke-linecap="round" d="M7.5 17.2C9.5 13.9 14.5 13.9 16.5 17.2"/>""",

        // Commands.
        [Sign.Build] = Mallet,
        [Sign.GiveWork] = Mallet,
        [Sign.Close] = Cross,
        [Sign.CancelSite] = Cross,
        [Sign.Lock] = """<path fill="none" stroke="{a}" stroke-width="2.8" d="M7.3 12V8a4.7 4.7 0 0 1 9.4 0v4"/>""" + Chest,
        [Sign.PutDown] = """
            <path fill="{a}" d="M9 2.6A1.1 1.1 0 0 1 10.1 1.5H13.9A1.1 1.1 0 0 1 15 2.6V8.2H18.2A1 1 0 0 1 18.9 9.9L12.8 16.2A1.1 1.1 0 0 1 11.2 16.2L5.1 9.9A1 1 0 0 1 5.8 8.2H9Z"/><path fill="{b}" d="M10.7 3.2H12.2V13.4L8.2 9.9H10.7Z"/>
            <path fill="none" stroke="{a}" stroke-width="2.8" stroke-linecap="round" d="M3 21H21"/>
            """,
        [Sign.BuildAnother] = $"""<g transform="translate(-.7 2.2) scale(.84 .9)">{House}</g>""" + Plus(19.3f, 5.4f),
        [Sign.KeepBuilding] = House12,
        [Sign.First] = """
            <path stroke="{a}" stroke-width="3" stroke-linecap="round" d="M4.5 3H19.5"/><path fill="{a}" d="M11.2 6.3A1.1 1.1 0 0 1 12.8 6.3L19.9 13.7A1 1 0 0 1 19.2 15.4H15.4V21.2A1.1 1.1 0 0 1 14.3 22.3H9.7A1.1 1.1 0 0 1 8.6 21.2V15.4H4.8A1 1 0 0 1 4.1 13.7Z"/><path fill="{b}" d="M12 8.3V20.6H10.3V13.7H7Z"/>
            """,
        [Sign.Replace] = """
            <g fill="none" stroke="{a}" stroke-width="2.6" stroke-linecap="round"><path d="M2.3 11A9.8 9.8 0 0 1 17.6 4M21.7 13A9.8 9.8 0 0 1 6.4 20"/></g><path fill="{a}" d="M21.9.5 22.4 8.6 14.3 7.2ZM2.1 23.5 1.6 15.4 9.7 16.8Z"/>
            <path fill="{a}" d="M12 6.6 18 12.2H16.3V17H7.7V12.2H6Z"/><path fill="{b}" d="M12 9.2 14.7 11.7V15.4H9.3V11.7Z"/>
            """,
        [Sign.Demolish] = Without("""<path fill="none" stroke="black" stroke-width="2.2" stroke-linejoin="miter" d="M14.6 0 10.2 8 14.6 12.4 9.8 16.6 12.8 24"/><path fill="black" d="M12.2 2H18.5L11.6 9Z"/>""", House12),
        [Sign.ChangeImportance] = Triangle(7, 6.6f, .82f, false) + Triangle(17, 17.4f, .82f, true),
        [Sign.Center] = """
            <path fill="{a}" d="M9.2 2.6A1.4 1.4 0 0 1 10.6 1.2H11.4A1.4 1.4 0 0 1 12.8 2.6V20.2H16V22.8H6V20.2H9.2Z"/><path fill="{a}" d="M2 5.2A1.4 1.4 0 0 1 3.4 3.8H17.2L22.9 9 17.2 14.2H3.4A1.4 1.4 0 0 1 2 12.8Z"/><path fill="{b}" d="M3.7 5.5H16.5L20.3 9H3.7Z"/>
            """,
        [Sign.Remember] = Star,
        [Sign.Trust] = Heart,
        [Sign.Attack] = $"""
            <g transform="rotate(-45 12 12)"><path fill="{Dark}" d="M12-3.6 14.8.6V9H9.2V.6ZM9.2 15h5.6v2.4H9.2Z"/><path fill="{Light}" d="M12-.8V9h-1.5V1.1ZM10.5 15H12v2h-1.5Z"/>{Hilt}</g>
            <g transform="rotate(45 12 12)"><path fill="{Dark}" d="M12-3.6 14.8.6V17.4H9.2V.6Z"/><path fill="{Light}" d="M12-.8V17h-1.5V1.1Z"/>{Hilt}</g>
            """,
        [Sign.Hold] = Shield,
        [Sign.Fear] = Shield,

        // News and states.
        [Sign.Warning] = """<circle cx="12" cy="12" r="10.4" fill="{a}"/><path fill="{b}" d="M12 3.2A8.8 8.8 0 0 0 3.2 12c0 1.4.3 2.6.8 3.8C4.3 10 8.6 5 16.6 4.5A8.7 8.7 0 0 0 12 3.2Z"/><path fill="{c}" d="M10 5.7H14L13.3 14.2H10.7Z"/><circle cx="12" cy="17.6" r="1.8" fill="{c}"/>""",
        [Sign.Danger] = """<path fill="{a}" d="M10.5 2.2A1.7 1.7 0 0 1 13.5 2.2L23.3 19.7A1.7 1.7 0 0 1 21.8 22.2H2.2A1.7 1.7 0 0 1 .7 19.7Z"/><path fill="{c}" d="M10.2 8H13.8L13.2 15H10.8Z"/><circle cx="12" cy="18.2" r="1.7" fill="{c}"/>""",
        [Sign.News] = """<circle cx="12" cy="12" r="9.3" fill="none" stroke="{a}" stroke-width="2.4"/><circle cx="12" cy="7.5" r="1.8" fill="{a}"/><path stroke="{a}" stroke-width="3" stroke-linecap="round" d="M12 12V16.6"/>""",
        [Sign.Done] = """<path fill="none" stroke="{a}" stroke-width="3.4" stroke-linecap="round" stroke-linejoin="round" d="M4.2 12.8 9.6 18.2 20 6"/>""",
        [Sign.Up] = Triangle(12, 11.5f, 1.250f, false),
        [Sign.Down] = Triangle(12, 12.5f, 1.250f, true),
        [Sign.Coin] = Coin,
        [Sign.Feast] = """
            <path fill="none" stroke="{a}" stroke-width="2" stroke-linecap="round" d="M12 8V1.6"/><path fill="{a}" d="M12.6 6.6C13 2.6 17 .6 21.8 1.6 21.4 5.8 17.4 8 12.6 6.6Z"/><path fill="{b}" d="M14.4 5.6C15.4 3.6 17.4 2.8 19.8 2.9 18.6 4.8 16.8 5.8 14.4 5.6Z"/>
            <g fill="{a}"><circle cx="6.2" cy="10.4" r="3.3"/><circle cx="12" cy="10.4" r="3.3"/><circle cx="17.8" cy="10.4" r="3.3"/><circle cx="9.1" cy="15" r="3.3"/><circle cx="14.9" cy="15" r="3.3"/><circle cx="12" cy="19.7" r="3.3"/></g><g fill="{b}"><circle cx="5.3" cy="9.5" r="1.3"/><circle cx="11.1" cy="9.5" r="1.3"/><circle cx="16.9" cy="9.5" r="1.3"/><circle cx="8.2" cy="14.1" r="1.3"/><circle cx="14" cy="14.1" r="1.3"/><circle cx="11.1" cy="18.8" r="1.3"/></g>
            """,
        [Sign.Wish] = """
            <path fill="{a}" stroke="{a}" stroke-width="1.6" stroke-linejoin="round" d="M12 1.8 15 8.8 22.6 9.5 16.9 14.5 18.6 22 12 18 5.4 22 7.1 14.5 1.4 9.5 9 8.8Z"/><path fill="{b}" d="M12 3.3V12.6L9.7 9.9ZM12 12.6 7.9 14.1 3.2 10.2ZM12 12.6V17L6.5 20.4ZM12 12.6 14.3 9.9 20.8 10.2Z"/>
            """,

        // The needs.
        [Sign.Food] = """
            <path fill="{a}" d="M1.3 11.6A1.2 1.2 0 0 1 2.5 10.4H21.5A1.2 1.2 0 0 1 22.7 11.6C22.7 15.7 20.4 18.9 16.8 20.3L17.2 22.5H6.8L7.2 20.3C3.6 18.9 1.3 15.7 1.3 11.6Z"/><path fill="{b}" d="M3.2 12.2H13C10.6 14 9.3 16.2 9.2 19 5.7 17.9 3.6 15.5 3.2 12.2Z"/>
            <path fill="none" stroke="{a}" stroke-width="2" stroke-linecap="round" d="M8.6 7.8C6.8 6 10 4.3 8.3 2.2M14.6 7.8C12.8 6 16 4.3 14.3 2.2"/>
            """,
        [Sign.Water] = """<path fill="{a}" d="M12 1C15.6 6 19.6 10.4 19.6 15.3A7.6 7.6 0 0 1 4.4 15.3C4.4 10.4 8.4 6 12 1Z"/><path fill="{b}" d="M11.3 5C8.7 8.6 6.2 11.9 6.2 15.2c0 2.5 1.5 4.5 3.5 5.3C7.9 15.4 9.5 10.2 11.3 5Z"/>""",
        [Sign.Sleep] = """<path fill="{a}" d="M9.2 1.8A10.6 10.6 0 1 0 22.2 14.8 9 9 0 0 1 9.2 1.8Z"/><path fill="{b}" d="M7 5A8.9 8.9 0 0 0 8.2 20.1C5.6 15.4 5.2 10.2 7 5Z"/>""",
        [Sign.Warmth] = """
            <path fill="{a}" d="M12.8.8C13.4 4.6 15.6 6 17.6 8.7 19.3 11 20.4 13 20.4 15.5 20.4 20 16.8 23.2 12 23.2S3.6 20 3.6 15.5C3.6 12.2 5.4 9.6 7.4 7.6 7.5 9.3 8.2 10.4 9.3 10.9 8.9 7 10.2 3.2 12.8.8Z"/>
            <path fill="{b}" d="M12.7 11.4C13 13.3 16.3 14.6 16.3 17.7 16.3 19.9 14.5 21.3 12.1 21.3S7.8 19.9 7.8 17.7C7.8 16.3 8.5 15.3 9.3 14.5 9.7 15.3 10.1 15.7 10.8 15.9 10.7 14.2 11.4 12.5 12.7 11.4Z"/>
            """,
        [Sign.Bed] = """
            <path fill="{a}" d="M.8 4.4A1.4 1.4 0 0 1 3.6 4.4V11H20.7A2.5 2.5 0 0 1 23.2 13.5V20.6A1.3 1.3 0 0 1 20.5 20.6V19H3.6V20.6A1.4 1.4 0 0 1 .8 20.6Z"/><circle cx="7.3" cy="7.5" r="2.9" fill="{a}"/><path fill="{b}" d="M10.8 12.7H20.6A1 1 0 0 1 21.6 13.7V15.3H10.8Z"/>
            """,
        [Sign.Breath] = """<path fill="none" stroke="{a}" stroke-width="3" stroke-linecap="round" d="M2 8.2H14.5A3 3 0 1 0 11.7 4.2M2 18H11.5A2.6 2.6 0 1 1 9.2 21.6"/><path fill="none" stroke="{b}" stroke-width="3" stroke-linecap="round" d="M4.5 13.1H19.2A2.7 2.7 0 1 0 17 9"/>""",

        // The city and its neighbors.
        [Sign.Pennant] = """
            <path stroke="{a}" stroke-width="2.6" stroke-linecap="round" d="M4.3 2.4V21.8"/><path fill="{a}" stroke="{a}" stroke-width="1.4" stroke-linejoin="round" d="M5.5 3.2H21.8L17.6 8.7 21.8 14.2H5.5Z"/><path fill="{b}" d="M6.5 4.5H19L16.6 7.8H6.5Z"/>
            """,
        [Sign.Trade] = """
            <path fill="{a}" d="M2.6 5.4H13.5V2.2A.9.9 0 0 1 15 1.5L21.7 6.7A.9.9 0 0 1 21.7 8.1L15 13.3A.9.9 0 0 1 13.5 12.6V9.4H2.6A1.2 1.2 0 0 1 1.4 8.2V6.6A1.2 1.2 0 0 1 2.6 5.4Z"/>
            <path fill="{b}" stroke="{a}" stroke-width="1.5" stroke-linejoin="round" d="M21.8 15.1H10.2V11.7L2.5 17 10.2 22.3V18.9H21.8Z"/>
            """,
        [Sign.Grievances] = """
            <path fill="{a}" d="M3.3 1.8H20.7A2.3 2.3 0 0 1 23 4.1V14.7A2.3 2.3 0 0 1 20.7 17H12.6L7.2 22.3A.8.8 0 0 1 5.9 21.7V17H3.3A2.3 2.3 0 0 1 1 14.7V4.1A2.3 2.3 0 0 1 3.3 1.8Z"/><path fill="{b}" d="M2.7 9V4.2A.8.8 0 0 1 3.5 3.5H20.5A.8.8 0 0 1 21.3 4.2V5C13 5 7 6 2.7 9Z"/><path fill="{c}" d="M10.3 4.2H13.7L13.1 10.4H10.9Z"/><circle cx="12" cy="13.3" r="1.7" fill="{c}"/>
            """,
        [Sign.Chart] = """<path fill="{b}" d="M4.5 20V15.2L10 9.3 15 13.2 21 6V20Z"/><path fill="none" stroke="{a}" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round" d="M2.6 2.5V21.4H22"/><path fill="none" stroke="{a}" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" d="M5.6 14.6 10.2 9.3 15 13 21 4.5"/>""",
        [Sign.Knowledge] = """
            <path fill="{a}" d="M4.2 4H19.8V20H4.2Z"/><path fill="{b}" d="M6 6H18V18H6Z"/><rect x="1" y="1.5" width="22" height="5" rx="2.5" fill="{a}"/><rect x="1" y="17.5" width="22" height="5" rx="2.5" fill="{a}"/><path stroke="{a}" stroke-width="1.7" stroke-linecap="round" d="M8.5 9.6H15.5M8.5 12.2H15.5M8.5 14.8H13"/>
            """,

        [Sign.Laurel] = """
            <path fill="none" stroke="{a}" stroke-width="1.4" stroke-linecap="round" stroke-linejoin="round" d="M10.4 21.4L9 19.5L7.6 17.5L6.4 15.6L5.5 13.7L4.8 11.8L4.4 9.8L4.3 7.9L4.6 6M13.6 21.4L15 19.5L16.4 17.5L17.6 15.6L18.5 13.7L19.2 11.8L19.6 9.8L19.7 7.9L19.4 6"/><path fill="{a}" d="M9 19.6Q7.5 15.9 3.9 18.5 6.2 22.4 9 19.6ZM6.2 15.2Q5.3 11.4 1.3 13.5 3.1 17.6 6.2 15.2ZM4.6 10.9Q4.8 7 0.4 7.8 0.8 12.3 4.6 10.9ZM4.4 7.1Q7.8 5.2 4.9 1.9 1.4 4.6 4.4 7.1ZM15 19.6Q17.8 22.4 20.1 18.5 16.5 15.9 15 19.6ZM17.8 15.2Q20.9 17.6 22.7 13.5 18.7 11.4 17.8 15.2ZM19.4 10.9Q23.2 12.3 23.6 7.8 19.2 7 19.4 10.9ZM19.6 7.1Q22.6 4.6 19.1 1.9 16.2 5.2 19.6 7.1Z"/>
            <path fill="{b}" stroke="{a}" stroke-width=".8" stroke-linejoin="round" d="M9 19.6Q12.2 18.3 10.1 15 6.7 17 9 19.6ZM6.2 15.2Q9.5 14.4 7.9 10.9 4.3 12.4 6.2 15.2ZM4.6 10.9Q8 11.1 7.5 7.3 3.6 7.6 4.6 10.9ZM15 19.6Q17.3 17 13.9 15 11.8 18.3 15 19.6ZM17.8 15.2Q19.7 12.4 16.1 10.9 14.5 14.4 17.8 15.2ZM19.4 10.9Q20.4 7.6 16.5 7.3 16 11.1 19.4 10.9Z"/>
            """,

        // Arrows.
        [Sign.Left] = Chevron("M15.5 4.5 8 12 15.5 19.5"),
        [Sign.Right] = Chevron("M8.5 4.5 16 12 8.5 19.5"),
        [Sign.More] = Chevron("M4.5 8.5 12 16 19.5 8.5"),
        [Sign.Less] = Chevron("M4.5 15.5 12 8 19.5 15.5"),
        [Sign.Plus] = """<path stroke="{a}" stroke-width="3.4" stroke-linecap="round" d="M12 4V20M4 12H20"/>""",
        [Sign.Minus] = """<path stroke="{a}" stroke-width="3.4" stroke-linecap="round" d="M4 12H20"/>""",
        [Sign.Into] = """<path fill="{a}" d="M2 10.6H14.6V6.6A.9.9 0 0 1 16.1 5.9L22.7 11.3A.9.9 0 0 1 22.7 12.7L16.1 18.1A.9.9 0 0 1 14.6 17.4V13.4H2A1.4 1.4 0 0 1 2 10.6Z"/>""",

        // What a land has.
        [Sign.Fields] = """
            <path stroke="{a}" stroke-width="2" stroke-linecap="round" d="M12 22.5V9"/><path fill="{a}" d="M12 .8C14.6 3.4 14.6 6.6 12 9.2 9.4 6.6 9.4 3.4 12 .8Z"/><g fill="{a}"><path d="M12.6 12.6C12.8 9.2 15 7.2 19 7 19 10.6 16.6 12.8 12.6 12.6ZM12.6 17.8C12.8 14.4 15 12.4 19 12.2 19 15.8 16.6 18 12.6 17.8Z"/></g><g fill="{b}" stroke="{a}" stroke-width="1.2"><path d="M11.4 12.6C11.2 9.2 9 7.2 5 7 5 10.6 7.4 12.8 11.4 12.6ZM11.4 17.8C11.2 14.4 9 12.4 5 12.2 5 15.8 7.4 18 11.4 17.8Z"/></g>
            """,
        [Sign.Woods] = """
            <path fill="{a}" d="M10.5 12H13.5L14.3 22.5H9.7Z"/><path fill="{a}" d="M12 1.2C15 1.2 17.2 3.2 17.4 5.8 20 6.3 21.7 8.3 21.7 10.8 21.7 13.7 19.4 15.9 16.5 15.9H7.5C4.6 15.9 2.3 13.7 2.3 10.8 2.3 8.3 4 6.3 6.6 5.8 6.8 3.2 9 1.2 12 1.2Z"/><path fill="{b}" d="M12.4 3C10 3 8.4 4.7 8.4 7.3 5.7 7.2 4 8.8 4 10.9 4 12.3 4.8 13.4 6 13.9 6.5 10.5 11.8 10.5 11.3 7.3 11.2 5.4 11.5 4 12.4 3Z"/>
            """,
        [Sign.Rock] = """<path fill="{a}" stroke="{a}" stroke-width="1.6" stroke-linejoin="round" d="M1.8 20.5 4.5 11.5 10 5.5 14.2 9.5 17.8 9.8 21.2 13.8 22.2 20.5Z"/><path fill="{b}" d="M3.8 18.8 6 12.3 10 7.9 9 13 11.3 18.8ZM14.6 11.4 17 11.6 15.5 14.3 16.2 18.8H13.6Z"/>""",

        // What a building gives.
        [Sign.Home] = Move(1.1f, 0, House),
        [Sign.Store] = """
            <path fill="{a}" d="M1.6 2.6A1.2 1.2 0 0 1 4.2 2.6V10H19.8V2.6A1.2 1.2 0 0 1 22.4 2.6V21.6A1.2 1.2 0 0 1 19.8 21.6V20.6H4.2V21.6A1.2 1.2 0 0 1 1.6 21.6ZM4.2 12.4V18.2H19.8V12.4Z"/>
            <path fill="{a}" d="M5.4 4.4H11V10.4H5.4ZM15.4 3.4C17.4 3.4 18.6 5.4 18.6 7.4S17.8 10.4 15.4 10.4 12.2 9.4 12.2 7.4 13.4 3.4 15.4 3.4ZM12.8 13.6H18.6V18.6H12.8Z"/><circle cx="8.4" cy="15.9" r="2.8" fill="{a}"/><path fill="{b}" d="M6.4 5.4H9.4V8.6H6.4ZM13.4 7.6C13.4 5.8 14.2 4.6 15.4 4.5 14.6 5.8 14.4 7.2 14.8 9 13.8 8.8 13.4 8.4 13.4 7.6ZM13.8 14.6H16.8V17.4H13.8Z"/>
            """,
        [Sign.Road] = """
            <path fill="{a}" d="M7.6 1.5H16.4L23.4 22.5H.6Z"/><path fill="{b}" d="M9 3H11.4L11.1 7H7.7ZM7.1 8.8H13.4L13.8 13.6H5.5ZM13.6 15.4H18.9L20.6 20.8H14.1Z"/><path fill="none" stroke="{c}" stroke-width="1.3" d="M6 7.9H18M4.1 14.5H20M12.2 1.5 12 7.9M14.4 7.9 14.8 14.5M9.6 14.5 8.8 22.5"/>
            """,
        [Sign.Bridge] = """
            <path fill="{a}" d="M.8 9.6C6 4.4 18 4.4 23.2 9.6V19.4H18.7A6.7 6.7 0 0 0 5.3 19.4H.8Z"/><path fill="{b}" d="M2.4 10.4C7 6.6 14 6.2 18.6 8.4 11 7.8 6.4 9.6 3.6 13.6 3 14.6 2.6 15.8 2.4 17.6Z"/><path fill="none" stroke="{a}" stroke-width="2" stroke-linecap="round" d="M7.2 22.4H10.4M13.6 22.4H16.8"/>
            """,
        [Sign.Canal] = """
            <path fill="{a}" d="M.6 3.4H5.4V21H.6ZM18.6 3.4H23.4V21H18.6ZM.6 19.4H23.4V22.4H.6Z"/><path fill="{b}" d="M1.8 4.8H3V19.4H1.8ZM19.8 4.8H21V19.4H19.8Z"/>
            <path fill="none" stroke="{a}" stroke-width="2.2" stroke-linecap="round" d="M7.4 9.4C8.9 7.2 10.5 7.2 12 9.4S15.1 11.6 16.6 9.4M7.4 15C8.9 12.8 10.5 12.8 12 15S15.1 17.2 16.6 15"/>
            """,
        [Sign.Animals] = """
            <g fill="{a}"><ellipse cx="6.9" cy="5.6" rx="2.5" ry="5.6" transform="rotate(-24 6.9 5.6)"/><ellipse cx="17.1" cy="5.6" rx="2.5" ry="5.6" transform="rotate(24 17.1 5.6)"/><path d="M12 6.6C16 6.6 17.8 9.2 17.2 12.8L16.2 18.4C15.6 21.6 14.2 23.2 12 23.2S8.4 21.6 7.8 18.4L6.8 12.8C6.2 9.2 8 6.6 12 6.6Z"/></g>
            <g fill="{b}"><ellipse cx="6.7" cy="5.4" rx="1" ry="3.6" transform="rotate(-24 6.7 5.4)"/><ellipse cx="17.3" cy="5.4" rx="1" ry="3.6" transform="rotate(24 17.3 5.4)"/><ellipse cx="12" cy="19.4" rx="2.9" ry="2.4"/></g><g fill="{c}"><circle cx="9.3" cy="12.4" r="1.2"/><circle cx="14.7" cy="12.4" r="1.2"/></g>
            """,

        [Sign.Pin] = Pin,
        [Sign.Edit] = """<path fill="{a}" d="m3.2 20.8 1.5-5.9 4.4 4.4Z"/><path fill="{b}" d="M5.8 13.7 15.9 3.6l4.5 4.5L10.3 18.2Z"/><path fill="{a}" d="m17 2.5 1-1a1.8 1.8 0 0 1 2.5 0l2 2a1.8 1.8 0 0 1 0 2.5l-1 1Z"/>""",
        [Sign.Release] = Without("""<path stroke="black" stroke-width="5.4" d="M1 3 21 23"/>""", Pin) + """<path stroke="{a}" stroke-width="2.4" stroke-linecap="round" d="M2.4 4.4 19.6 21.6"/>""",
    };

    // It leans to the right, as if somebody just pushed it in. The person chose this drawing (#523). It has its own colors, see Glyph.
    private const string Pin = """
        <g transform="rotate(32 12 12)"><path fill="{a}" d="M10.4 14H13.6L12.4 26.2H11.6Z"/>
        <path fill="{b}" stroke="{a}" stroke-width="1.7" stroke-linejoin="round" d="M8.1-2H15.9A1.9 1.9 0 0 1 15.9 1.9H15.3V6.9C18 8.2 19.8 11 20 14.6H4C4.2 11 6 8.2 8.7 6.9V1.9H8.1A1.9 1.9 0 0 1 8.1-2Z"/>
        <path fill="none" stroke="{c}" stroke-width="1.5" stroke-linecap="round" d="M11 3.6V8.2"/></g>
        """;
    private const string Dark = "{a}";
    private const string Light = "{b}";
    private const string Chest = """<rect x="3.6" y="10.6" width="16.8" height="11.8" rx="2" fill="{a}"/><path fill="{b}" d="M5.3 12.9A.7.7 0 0 1 6 12.2H18A.7.7 0 0 1 18.7 12.9V15H5.3Z"/><circle cx="12" cy="16.6" r="1.7" fill="{c}"/><path stroke="{c}" stroke-width="1.5" d="M12 16.5V20"/>""";

    private static string Move(float x, float y, string art) => FormattableString.Invariant($"""<g transform="translate({x} {y})">""") + art + "</g>";

    // The point is at the right, and the upper side is in the light.
    private static string Speed(float x) => Move(x, 0, """<path fill="{a}" d="M1 5A1.2 1.2 0 0 1 2.9 4L10.3 11.1A1.2 1.2 0 0 1 10.3 12.9L2.9 20A1.2 1.2 0 0 1 1 19Z"/><path fill="{b}" d="M2.5 6 8.7 12H2.5Z"/>""");

    // One person before another one. Two small ones side by side were too small for a tab.
    private static string Pair => Without(Move(-4.1f, .8f, """<circle cx="12" cy="6.8" r="6.3"/><path d="M2.4 23C2.4 15 6 11.4 12 11.4S21.6 15 21.6 23Z"/>"""), Bust(16.2f, -1.2f)) + Bust(7.9f, .8f);

    // A team: two behind and one before them.
    private static string Trio => """<g transform="translate(2.5 3.4) scale(.79)">""" + Without(Move(0, .8f, """<circle cx="12" cy="6.8" r="6.3"/><path d="M2.4 23C2.4 15 6 11.4 12 11.4S21.6 15 21.6 23Z"/>"""), Bust(5.2f, -2.2f) + Bust(18.8f, -2.2f)) + Bust(12, .8f) + "</g>";

    private static string Bust(float x, float y) => Move(x - 12, y, """
        <circle cx="12" cy="6.8" r="5" fill="{a}"/><path fill="{a}" d="M3.7 21C3.7 16 7 12.7 12 12.7S20.3 16 20.3 21A1.2 1.2 0 0 1 19.1 22.2H4.9A1.2 1.2 0 0 1 3.7 21Z"/><path fill="{b}" d="M11.7 3.3A3.5 3.5 0 0 0 10 9.6C9.5 7.2 10 4.9 11.7 3.3ZM10.4 14.4C7.5 15 5.6 17.3 5.4 20.5H8.7C8.5 18.2 9 16.1 10.4 14.4Z"/>
        """);

    // Cuts a form out of a drawing, so any ground shows through it.
    private static string Without(string cut, string art) => $"""<mask id="cut"><rect width="24" height="24" fill="white"/>{cut}</mask><g mask="url(#cut)">{art}</g>""";

    private static string Plus(float x, float y) => Move(x - 12, y - 12, """<path stroke="{a}" stroke-width="2.7" stroke-linecap="round" d="M12 8.7V15.3M8.7 12H15.3"/>""");

    private static string Sole(float x, float y, float turn) => Move(x, y, FormattableString.Invariant($"""<g transform="rotate({turn})">""") + """
        <path fill="{a}" d="M0-8.5C2.8-8.5 4.2-5.8 4.1-2.7 4-.2 3 2 2.9 4.5 2.8 7.7 2 9.5 0 9.5S-2.8 7.7-2.9 4.5C-3-.0-4-.2-4.1-2.7-4.2-5.8-2.8-8.5 0-8.5Z"/><path stroke="{c}" stroke-width="1.5" d="M-4.5 2.3H4.5"/><path fill="{b}" d="M-.2-6.9C-1.8-6.7-2.6-4.9-2.5-2.9-2.4-1.5-2-.3-1.7.8-1.5-1.8-1.3-4.6-.2-6.9Z"/></g>
        """);

    private static string Triangle(float x, float y, float size, bool isDown) => FormattableString.Invariant($"""<g transform="translate({x} {y}) scale({size} {(isDown ? -size : size)})">""") + """
        <path fill="{a}" stroke="{a}" stroke-width="2" stroke-linejoin="round" d="M0-5.5 6 4.8H-6Z"/><path fill="{b}" d="M-.2-4.2V4.4H-5.1Z"/></g>
        """;

    private static string Chevron(string line) => $"""<path fill="none" stroke="{Dark}" stroke-width="2.8" stroke-linecap="round" stroke-linejoin="round" d="{line}"/>""";
}
