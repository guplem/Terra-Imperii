using System.Text.Json;
using System.Text.Json.Serialization;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Words;

/// <summary>What the list remembers of each row, and what the save keeps of it: the pins and the ✕.</summary>
public sealed partial class NoticeList
{
    // A save has a small header.
    private const int MostMarks = 60;

    private static readonly JsonSerializerOptions Options = new() { Converters = { new JsonStringEnumConverter() } };

    public NoticeList()
    {
    }

    /// <param name="marks">The <see cref="Marks"/> of a save. A text that is not good is no mark.</param>
    public NoticeList(string marks)
    {
        foreach (var mark in Read(marks))
        {
            _rows[mark.Id] = new()
            {
                IsPinned = mark.Pinned,
                IsGone = !mark.Pinned,
                Weight = mark.Weight,
                Since = mark.Since,
                Thing = mark.Thing,
                IsLack = mark.Lack,
                Source = mark.Words?.Source,
                Last = mark.Words,
            };
        }
    }

    /// <summary>The pinned and the removed rows, as one text. It changes only when a mark changes.</summary>
    public string Marks
    {
        get
        {
            Mark[] marks =
            [
                .. _rows.Where(item => item.Value.IsPinned || item.Value.IsGone).OrderByDescending(item => item.Value.IsPinned)
                    .ThenByDescending(item => item.Value.Since).ThenBy(item => item.Key, StringComparer.Ordinal).Take(MostMarks)
                    .Select(item => new Mark(item.Key, item.Value.IsPinned, item.Value.Weight, item.Value.Since, item.Value.Thing, item.Value.IsLack, item.Value.IsPinned ? item.Value.Last : null)),
            ];
            return marks.Length == 0 ? "" : JsonSerializer.Serialize(marks, Options);
        }
    }

    private static Mark[] Read(string marks)
    {
        try
        {
            return marks.Length == 0 ? [] : [.. (JsonSerializer.Deserialize<Mark?[]>(marks, Options) ?? []).OfType<Mark>().Where(mark => mark.Id is not null)];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    // A pinned row keeps its words, because the world can say other ones later.
    private sealed record Mark(string Id, bool Pinned, int Weight, long? Since, int Thing, bool Lack, Notice? Words);

    private sealed class Row
    {
        public Notice? Last
        {
            get;
            set
            {
                field = value;
                (Source, IsLack) = (value?.Source ?? Source, value?.IsLack ?? IsLack);
            }
        }

        public RuleNotice? Source { get; set; }

        public bool IsLack { get; set; }

        public double Age { get; set; }

        public bool IsPinned { get; set; }

        /// <summary>The player removed it, or its time is over.</summary>
        public bool IsGone { get; set; }

        public double GoneAt { get; set; }

        public int Weight { get; set; }

        public long? Since { get; set; }

        /// <summary>The thing of a pinned row.</summary>
        public int Thing { get; set; }

        /// <summary>The clock of the list when its row was not there any more.</summary>
        public double? MissedAt { get; set; }

        public double QuietUntil { get; set; }

        /// <summary>It was away since the player removed it.</summary>
        public bool HasEnded { get; set; }

        /// <summary>The clock of the list when a removed problem got better, or null.</summary>
        public double? BetterSince { get; set; }
    }
}
