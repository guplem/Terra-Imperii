using Godot;
using Terra.Game.People;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Game.Interface;

/// <summary>
/// The people of a building in the same two rows everywhere: who works there, and who uses it. Each row has its word, how
/// many of how many, a face for each person and an empty tile for each free place. A plus in it calls somebody.
/// </summary>
internal sealed partial class SelectionPanel
{
    // Without a limit, more people than these become a number, so each half of a site keeps its room. The number needs the
    // room of one face.
    private const int MostCarriers = 3;
    private const int MostCutters = 4;
    private const int ManyTiles = 9;

    private (long Tick, int Place, IReadOnlyList<PeopleRow> Rows) _people = (-1, 0, []);

    // One look for each tick is enough for all rows.
    private PeopleRow? RowOf(Entity place, PeoplePart part)
    {
        if (_people.Tick != World.Now || _people.Place != place.Id)
        {
            _people = (World.Now, place.Id, PlacePeople.Of(World, Texts, place));
        }
        return _people.Rows.FirstOrDefault(row => row.Part == part);
    }

    /// <param name="place">The building.</param>
    /// <param name="part">Which people.</param>
    /// <param name="room">The width for the faces.</param>
    /// <param name="link">What stands at the right end of the title, such as the way to a new order.</param>
    /// <param name="beside">What stands at the right of the faces, such as the choice of more or less work.</param>
    private VBoxContainer People(Entity place, PeoplePart part, float room, Control? link = null, params Control[] beside)
    {
        var title = Style.Text("", Style.Small, Style.TerracottaDark);
        var count = Style.Text("", Style.Small, Style.SoftInk);
        var head = Style.Row(Style.Near, TipLayer.For(Named(Style.Row(6, title, count), $"Title{part}"), () => new(RowOf(place, part) is { } row ? $"{row.Title}: {row.Count}" : "", RowOf(place, part)?.Help ?? "")));
        if (RowOf(place, part)?.Gives is { } gives)
        {
            head.AddChild(Push());
            head.AddChild(CardRows.Item(_studio, gives, Wide, Style.Small));
        }
        if (link is not null)
        {
            head.AddChild(Push());
            head.AddChild(link);
        }
        var all = Style.Column(3, head, Style.Row(Style.Near, [Faces(place, part, room), .. beside]));
        all.Name = $"People{part}";
        _live.Add(() =>
        {
            var row = RowOf(place, part);
            all.Visible = row is not null;
            (title.Text, count.Text) = (row?.Title ?? "", row?.Count ?? "");
        });
        return all;
    }

    private HBoxContainer Faces(Entity place, PeoplePart part, float wide)
    {
        var faces = Style.Row(0);
        var before = "";
        IReadOnlyList<Entity> shown = [];
        _live.Add(() =>
        {
            if (RowOf(place, part) is not { } row)
            {
                return;
            }
            shown = PlacePeople.Steady(shown, row.People);
            var now = $"|{row.Free}|{string.Join(',', shown.Select(person => $"{person.Id}{Looks.IsWarm(World, person.Id)}{HoldHere(person)}{Brings(person)}"))}";
            if (now == before)
            {
                return;
            }
            before = now;
            Style.Clear(faces);
            var room = part == PeoplePart.Carry ? MostCarriers : MostCutters;
            var most = !row.HasLimit && shown.Count > room ? room - 1 : shown.Count;
            var tiles = most + row.Free;
            var gap = tiles > ManyTiles ? 4 : 5;
            faces.AddThemeConstantOverride("separation", gap);
            var side = Mathf.Clamp(Mathf.Floor((wide - (gap * Math.Max(0, tiles - 1))) / Math.Max(1, tiles)), LeastTile, Tile.Side);
            foreach (var (person, number) in shown.Take(most).Select((person, number) => (person, number)))
            {
                var face = Face(person.Id, side);
                (face.Name, face.Flag) = ($"{NameOf(part)}{number}", FlagOf(HoldHere(person)));
                face.Corner = Brings(person) is not Good.None and var good ? _studio.Of(good) : null;
                faces.AddChild(face);
            }
            if (shown.Count > most)
            {
                faces.AddChild(TipLayer.For(Style.Text($"+{shown.Count - most}", Style.Body, Style.SoftInk), () => new($"{row.Title}: {row.Count}", row.Help)));
            }
            for (var i = 0; i < row.Free; i++)
            {
                faces.AddChild(TipLayer.For(new Tile(row.CanSend ? EmptyTile.Job : EmptyTile.Person, side, row.CanSend ? () => _play.Call(place) : null) { Name = $"{(part == PeoplePart.Work ? "FreeJob" : "FreeUse")}{shown.Count + i}" }, () => RowOf(place, part) is { } state ? new(state.FreeTip.Title, state.FreeTip.Help) : new("")));
            }
        });
        return faces;

        // Only who has the job here can be fixed in it. A builder has the own job somewhere else.
        JobHold HoldHere(Entity person) => World.TryGet<Job>(person, out var job) && job.Workplace == place.Id ? _play.HoldOf(person.Id) : JobHold.None;

        Good Brings(Entity person) => part == PeoplePart.Carry || (part == PeoplePart.Work && Storage.IsStore(World, place)) ? CarrierWords.Brings(World, person) : Good.None;
    }

    private static HBoxContainer Named(HBoxContainer row, string name)
    {
        row.Name = name;
        return row;
    }

    private static string NameOf(PeoplePart part) => part switch { PeoplePart.Work => "Worker", PeoplePart.Use => "User", _ => "Carrier" };
}
