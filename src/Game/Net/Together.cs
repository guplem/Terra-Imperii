using System.Globalization;
using System.Net;
using Godot;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Net.Find;
using Terra.Net.Messages;
using Terra.Net.Sharing;
using Terra.Net.Wire;
using Terra.Play.Words;
using Terra.Sim.Orders;
using Terra.Sim.Saves;

namespace Terra.Game.Net;

/// <summary>
/// The connection to the other players. It lives longer than a scene, because a guest can get the city again in a new one.
/// Each other change of the scene ends it. `--shared=yes` opens the city of a picture or a test, and `--player=Livia` gives
/// the name.
/// </summary>
internal static class Together
{
    private static Party? _party;
    private static Beacon? _beacon;
    private static string? _anyName;
    private static string _lastWords = "";

    public static bool IsOn => _party is not null;

    public static bool IsGuest => _party is Guest;

    /// <summary>The name of the player. The first one is a Roman name, and never the one of the computer.</summary>
    public static string Name
    {
        get
        {
            if (Arguments.Value("player") is { } given)
            {
                return PlayerNames.Clean(given);
            }
            if (Settings.Text("together", "name") is { Length: > 0 } name)
            {
                return name;
            }
            if (_anyName is null)
            {
                _anyName = PersonWords.AnyName(Random.Shared.Next());
                if (Session.IsForPlayer)
                {
                    Name = _anyName;
                }
            }
            return _anyName;
        }
        set => Settings.Set("together", "name", value.Trim().Length == 0 ? "" : PlayerNames.Clean(value));
    }

    /// <summary>What a host tells a friend, or an empty text for a computer with no network.</summary>
    public static string Address { get; private set; } = "";

    /// <summary>Opens a city for the others. Without a free port it throws an <see cref="IOException"/>.</summary>
    public static Start Host(Start city)
    {
        KeepOnly(null);

        // Another computer never joins a robot or a picture. So Windows does not ask the person about its firewall.
        var only = Settings.IsOfPlayer ? null : IPAddress.Loopback;
        var door = new TcpDoor(only: only);
        var host = new Host(door, Name, Hud.Version, city: city.Header.City, imperium: city.Header.Imperium);
        host.Start();
        (_party, _beacon) = (host, new Beacon(host, Hud.Version, door.Port, only: only));
        Address = Finder.OwnAddresses().Select(address => door.Port == TcpWire.Port ? address : string.Create(CultureInfo.InvariantCulture, $"{address}:{door.Port}")).FirstOrDefault("");
        return city with { Turns = host };
    }

    public static Guest Join(IWire wire)
    {
        KeepOnly(null);
        var guest = new Guest(wire, Name, Hud.Version);
        guest.Start();
        _party = guest;
        return guest;
    }

    /// <summary>The city of the host, for a new scene. A bad one throws a <see cref="SaveException"/>.</summary>
    /// <param name="seen">What this player had before a repair: the camera, the hints and the wins.</param>
    public static Start Open(Guest guest, byte[] city, SaveHeader? seen = null)
    {
        var world = SaveFile.Read(city, []);
        using var file = new MemoryStream(city);
        var header = SaveFile.ReadHeader(file).Header;
        return new(world, (seen ?? new()) with { City = header.City, Imperium = header.Imperium, Speed = 1 }, Turns: guest);
    }

    /// <summary>The next scene has these players. All other connections end.</summary>
    public static void KeepOnly(ITurns? turns)
    {
        if (_party is null || _party == turns)
        {
            return;
        }
        _beacon?.Dispose();
        _party.Dispose();
        (_party, _beacon) = (null, null);
    }

    /// <summary>Why the party is over. The start menu says it once.</summary>
    public static void End(Party party, Reason? why = null) => _lastWords = WhyOver(party, why);

    public static string WhyOver(Party party, Reason? why = null)
    {
        // Without a name, the host never let us in.
        var reason = (why ?? party.Ended) is { } ended && (party.Players.Count > 0 || ended is Reason.Full or Reason.OtherVersion) ? ended : Reason.Damaged;
        return Language.Texts[$"together.end.{reason}", party.Players.Select(player => player.Name).FirstOrDefault(""), party.OtherVersion, Hud.Version];
    }

    public static string TakeLastWords()
    {
        (var words, _lastWords) = (_lastWords, "");
        return words;
    }

    /// <summary>Two worlds that should be equal are a mistake of ours. The files show where they differ.</summary>
    public static void Write(Difference difference)
    {
        var folder = Path.Combine(OS.GetUserDataDir(), "differences");
        try
        {
            // The last one is enough, and the disk of the player never fills.
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, $"mine{Terra.Play.Saves.SaveFolder.Extension}"), difference.Mine);
            File.WriteAllBytes(Path.Combine(folder, $"host{Terra.Play.Saves.SaveFolder.Extension}"), difference.Host);
            GD.PushWarning($"The worlds were different at tick {difference.Tick}. Both states are in {folder}.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"The worlds were different at tick {difference.Tick}, and their states were not saved: {error}");
        }
    }
}
