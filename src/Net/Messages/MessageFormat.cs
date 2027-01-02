namespace Terra.Net.Messages;

/// <summary>Messages as bytes: one byte for the kind, and then the parts. There is no format that can make any type.</summary>
internal static class MessageFormat
{
    /// <summary>Raise it with each change of a message or an order.</summary>
    public const int Version = 15;

    /// <summary>The largest message.</summary>
    public const int MostBytes = 64 << 10;

    /// <summary>The largest order. So the turn that has it stays below the limit of a message.</summary>
    public const int MostOrderBytes = 6 << 10;

    public const int MostTurnBytes = 48 << 10;
    public const int MostTurnOrders = 2_000;
    public const int PartBytes = 32 << 10;
    public const int MostCityBytes = 64 << 20;
    public const int MostPlayers = 4;
    public const int MostNameBytes = 80;
    private const int MostVersionBytes = 60;
    private const int MostLeaders = 16;

    // An old game reads the first two of a new game. So their numbers and their parts can never change.
    private const byte HelloKind = 1;
    private const byte ClosedKind = 2;
    private static readonly byte[] Mark = "TERRANET"u8.ToArray();

    public static byte[] Write(Message message)
    {
        var to = new ByteWriter();
        switch (message)
        {
            case Hello hello:
                to.Byte(HelloKind);
                to.Raw(Mark);
                to.Number(hello.Format);
                to.Text(hello.Version);
                to.Text(hello.Name);
                break;
            case Closed closed:
                to.Byte(ClosedKind);
                to.Byte((int)closed.Reason);
                to.Text(closed.Version);
                break;
            case Welcome welcome:
                to.Byte(3);
                to.Number(welcome.Player);
                break;
            case PlayerList list:
                to.Byte(4);
                to.List(list.Players, player =>
                {
                    to.Number(player.Id);
                    to.Text(player.Name);
                });
                break;
            case CityStart start:
                to.Byte(5);
                to.Number(start.City);
                to.Number(start.Tick);
                to.Number(start.Size);
                to.Byte(start.IsAgain ? 1 : 0);
                to.List(start.Leaders, leader =>
                {
                    to.Number(leader.Person);
                    to.Number(leader.Player);
                });
                break;
            case CityPart part:
                to.Byte(6);
                to.Block(part.Bytes);
                break;
            case Turn turn:
                to.Byte(7);
                to.Number(turn.Tick);
                to.List(turn.Orders, given =>
                {
                    to.Number(given.Player);
                    OrderFormat.Write(to, given.Order);
                });
                break;
            case Wish wish:
                to.Byte(8);
                OrderFormat.Write(to, wish.Order);
                break;
            case Reached reached:
                to.Byte(9);
                to.Number(reached.City);
                to.Number(reached.Tick);
                break;
            case HashOf hash:
                to.Byte(10);
                to.Number(hash.City);
                to.Number(hash.Tick);
                to.Whole(hash.Value);
                break;
            case WaitFor wait:
                to.Byte(11);
                to.List(wait.Players, player => to.Number(player));
                break;
            case Ping:
                to.Byte(12);
                break;
            default:
                throw new NotSupportedException(message.ToString());
        }
        return to.ToArray();
    }

    /// <summary>Reads one message. Bytes that make no sense throw a <see cref="DamagedException"/>.</summary>
    public static Message Read(ReadOnlyMemory<byte> bytes)
    {
        var from = new ByteReader(bytes);
        var kind = from.Byte();
        Message message = kind switch
        {
            HelloKind => Hello(from),
            ClosedKind => new Closed(ReasonOf(from.Byte()), from.Text(MostVersionBytes)),
            3 => new Welcome(from.Count(int.MaxValue)),
            4 => new PlayerList(from.List(MostPlayers, () => new Player(from.Count(int.MaxValue), PlayerNames.Clean(from.Text(MostNameBytes))))),
            5 => new CityStart(from.Count(int.MaxValue), from.Tick(), from.Count(MostCityBytes), from.Flag(), from.List(MostLeaders, () => new Leader(from.Int(), from.Count(int.MaxValue)))),
            6 => new CityPart(from.Block(PartBytes).ToArray()),
            7 => new Turn(from.Tick(), from.List(MostTurnOrders, () => new Given(from.Count(int.MaxValue), OrderFormat.Read(from)))),
            8 when bytes.Length <= MostOrderBytes => new Wish(OrderFormat.Read(from)),
            9 => new Reached(from.Count(int.MaxValue), from.Tick()),
            10 => new HashOf(from.Count(int.MaxValue), from.Tick(), from.Whole()),
            11 => new WaitFor(from.List(MostPlayers, () => from.Count(int.MaxValue))),
            12 => new Ping(),
            _ => throw new DamagedException($"The message {kind} is not known."),
        };
        from.End();
        return message;
    }

    private static Hello Hello(ByteReader from)
    {
        foreach (var part in Mark)
        {
            if (from.Byte() != part)
            {
                throw new DamagedException("This is not a game of Terra Imperii.");
            }
        }
        return new(from.Int(), from.Text(MostVersionBytes), PlayerNames.Clean(from.Text(MostNameBytes)));
    }

    // A newer game can have a reason that this one does not know.
    private static Reason ReasonOf(byte value) => Enum.IsDefined((Reason)value) ? (Reason)value : Reason.Left;
}
