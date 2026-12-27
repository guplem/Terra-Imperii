using Godot;
using Terra.Game.Play;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Keys;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>
/// The part of the top bar for the other cities: a flag for each one that we know, with a face that tells how it is
/// between us. The flags are the ones of their houses, so the player knows whom each one means.
/// </summary>
internal sealed partial class NeighborFlags : MarblePlate
{
    private readonly PlayState _play;
    private readonly List<(SlotButton Flag, Glyph Face)> _signs = [];

    // The cities that we found. It is null before the first look, so an opened game has no old news.
    private HashSet<int>? _found;
    private Label? _name;
    private string _shape = "";

    public NeighborFlags(PlayState play)
        : base(0)
    {
        _play = play;
        Visible = false;
        CustomMinimumSize = new(0, TopBar.High);
    }

    public NeighborFlags()
        : this(null!)
    {
    }

    /// <summary>The bar has little room, so the name of the only neighbor goes away.</summary>
    public bool IsNarrow
    {
        get;
        set
        {
            field = value;
            _name?.Visible = !value;
        }
    }

    private Texts Texts => _play.Texts;

    public void Refresh()
    {
        var cities = _play.Neighbors;
        Visible = cities.Count > 0;
        var shape = string.Join(' ', cities.Select(city => (city, NeighborNews.IsMet(_play.Whole, city))));
        if (shape != _shape)
        {
            _shape = shape;
            Build(cities);
        }
        _name?.Text = NeighborNews.Name(_play.Whole, Texts, cities[0]);
        SayFound();
        foreach (var (city, sign) in cities.Zip(_signs))
        {
            var level = RelationWords.LevelOf(_play.Whole, city);
            sign.Face.Visible = NeighborNews.IsMet(_play.Whole, city);
            (sign.Face.Sign, sign.Face.Color) = (Style.FaceOf(level), Style.Of(level));
            sign.Flag.HasGuest = MessengerWords.Waiting(_play.Whole, city) is not null;
            sign.Flag.IsActive = _play.IsRelationOpen && _play.Neighbor == city;
        }
    }

    private void SayFound()
    {
        int[] found = [.. _play.Neighbors.Where(city => NeighborNews.Place(_play.Whole, city) is not null)];
        foreach (var city in found.Where(city => _found?.Contains(city) == false))
        {
            _play.Say(Texts["said.found", NeighborNews.Name(_play.Whole, Texts, city)]);
        }
        _found = [.. found];
    }

    private void Build(IReadOnlyList<int> cities)
    {
        Style.Clear(this);
        _signs.Clear();
        _name = null;
        var row = Style.Row(cities.Count == 1 ? 5 : 7);
        foreach (var (place, city) in cities.Index())
        {
            void Press()
            {
                _play.ToggleRelation(city);

                // The page comes to this place, and the tip would lie over its buttons.
                TipLayer.Show(null, _signs[place].Flag);
            }
            var flag = new SlotButton(TopBar.ButtonSide, "", Press, flag: NeighborNews.FlagOf(_play.Whole, city)) { Name = place == 0 ? "Neighbors" : $"Neighbors{place + 1}", Tip = () => TipOf(city) };
            flag.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var face = new Glyph(Sign.Calm, cities.Count == 1 ? TopBar.SignSide : 18);
            _signs.Add((flag, face));
            var state = Style.Row(5, face);
            if (cities.Count == 1)
            {
                _name = Style.Text(NeighborNews.Name(_play.Whole, Texts, city), Style.Lead);
                _name.Visible = !IsNarrow;
                state.AddChild(_name);
                state.MoveChild(_name, 0);
            }
            row.AddChild(Style.Row(cities.Count == 1 ? 5 : 2, flag, TipLayer.For(state, () => TipOf(city))));
        }
        AddChild(row);
    }

    private Tip TipOf(int city) =>
        new(NeighborNews.Name(_play.Whole, Texts, city), NeighborNews.Summary(_play.Whole, Texts, city), Texts["page.help"], Key: Texts.KeyOf(KeyActions.Neighbors));
}
