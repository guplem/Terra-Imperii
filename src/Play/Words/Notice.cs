using Terra.Play.Knowledge;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;

namespace Terra.Play.Words;

/// <summary>How long a notice matters.</summary>
public enum Length
{
    /// <summary>A small joy, or the end of something.</summary>
    Moment,

    /// <summary>It happened, and the player can want to know it for some minutes.</summary>
    News,

    /// <summary>It is there as long as it is true.</summary>
    Lasts,
}

/// <summary>One row of the list. It is about one thing, and a click selects that thing.</summary>
/// <param name="Text">The words of the tip, with what helps.</param>
/// <param name="Target">The person or the building, or 0 when nothing true is there.</param>
/// <param name="Build">The building that would help, or null.</param>
/// <param name="Severity">A danger looks different from a remark.</param>
/// <param name="At">The place for the camera, or null for the place of the target.</param>
/// <param name="Key">The kind of the notice, which is the key of its words.</param>
public sealed record Notice(
    string Text, int Target, BuildingType? Build = null, Severity Severity = Severity.Info, Position? At = null, string Key = "")
{
    /// <summary>Only what is wrong, without what helps.</summary>
    public string Problem { get; init; } = Text;

    /// <summary>At most five words for the row on the screen.</summary>
    public string Line { get; init; } = "";

    /// <summary>The same row keeps it, also when its words or its person change.</summary>
    public string Id { get; init; } = Key;

    /// <summary>Since when, or null when the rules do not know it. Then <see cref="NoticeList"/> looks.</summary>
    public long? Since { get; init; }

    /// <summary>How long it matters.</summary>
    public Length Length { get; init; } = Length.Lasts;

    /// <summary>The number of the neighbor that it is about, or null.</summary>
    public int? City { get; init; }

    /// <summary>What helps best against a lack of wood or food, or null.</summary>
    public WayOut? Way { get; init; }

    /// <summary>A good place for the building that would help, or null. The player can choose another one.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public Building? Place { get; init; }

    /// <summary>The piece of knowledge that it is about, or none.</summary>
    public Piece Piece { get; init; }

    /// <summary>It is about somebody whom the player remembers.</summary>
    public bool IsFavorite { get; init; }

    /// <summary>A building of ours waits for something. Many of these solve themselves.</summary>
    public bool IsRemark { get; init; }

    /// <summary>The player keeps it.</summary>
    public bool IsPinned { get; init; }

    /// <summary>For news: the tick when the rules stop to offer it, because it is old. Else null.</summary>
    public long? Until { get; init; }

    /// <summary>The notice of the rules behind the words, or null. With it, the list says a kept row again.</summary>
    public Sim.Notices.Notice? Source { get; init; }

    /// <summary>How bad it is. A removed row comes back when this grows.</summary>
    public int Weight { get; init; } = (int)Severity * 2;

    /// <summary>Only a row with a time has a pin. The others stay by themselves.</summary>
    public bool CanPin => Length != Length.Lasts;

    /// <summary>A good is missing.</summary>
    public bool IsLack => Key == "notice.site-waits";

    /// <summary>A click leads somewhere.</summary>
    public bool HasPlace => Target != 0 || At is not null;

    /// <summary>It never waits behind the others.</summary>
    public bool IsAlwaysShown => Severity == Severity.Danger || IsFavorite || IsPinned || Key == "notice.MessengerWaits";
}
