using Godot;
using Terra.Game.Interface;
using Terra.Play.Cities;
using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>The cities on the page of a new game: the card of the player, one for each neighbor, and a button for one more.</summary>
internal sealed partial class CityCards : VBoxContainer
{
    private const int Gap = 10;

    private readonly GameSetup _setup = null!;
    private readonly Texts _texts = null!;
    private readonly CityCard _mine = null!;
    private readonly CityCard[] _neighbors = [];
    private readonly StoneButton _add = null!;
    private readonly Label _full = null!;

    public CityCards()
    {
    }

    /// <param name="setup">The choices of the page.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="width">The width of each card.</param>
    public CityCards(GameSetup setup, Texts texts, float width)
    {
        (_setup, _texts) = (setup, texts);
        Style.Quiet(this);
        AddThemeConstantOverride("separation", Gap);
        _mine = new(setup, null, texts, width);
        _neighbors = [.. Enumerable.Range(0, GameChoices.MostNeighbors).Select(place => new CityCard(setup, place, texts, width))];
        _add = new("menu.neighbors.add", texts["setup.neighbors.add"], Add, Style.Name, ButtonKind.Quiet) { IsFlush = true, Sign = Sign.Plus, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        ChoiceStrip.Explain(_add, () => new(texts["setup.neighbors.add"], texts["setup.neighbors.help"]));
        _full = Style.Paragraph("", width, Style.Body, Style.SoftInk);
        AddChild(_mine);
        foreach (var (place, card) in _neighbors.Index())
        {
            card.Changed += () => Changed?.Invoke();
            card.Removed += () => Remove(place);
            AddChild(card);
        }
        _mine.Changed += () => Changed?.Invoke();
        AddChild(_add);
        AddChild(_full);
    }

    /// <summary>The player chose something, or a neighbor came or went.</summary>
    public event Action? Changed;

    /// <summary>A card came at the end, and the player wants to see this part.</summary>
    public event Action<Control>? Grew;

    /// <summary>The first part that the keyboard can reach.</summary>
    public Control Holder => _mine.Holder ?? (_setup.NeighborCount > 0 ? _neighbors[0].Holder : null) ?? _add;

    /// <summary>For a robot: `neighbors=3`.</summary>
    public bool Shows(string option) => option == $"{GameSetup.Neighbors}={_neighbors.Count(card => card.Visible)}";

    /// <summary>Shows the cities of this moment.</summary>
    /// <param name="mine">The color of the player.</param>
    /// <param name="room">How many neighbors fit on the land, or null while nobody knows it.</param>
    public void Refresh(Color mine, int? room)
    {
        _mine.Refresh(CityFlag.Ours(mine.ToHtml(false)), true);
        foreach (var (place, card) in _neighbors.Index())
        {
            card.Visible = place < _setup.NeighborCount;
            card.Refresh(CityFlag.Of(place), room is null || place < room);
        }
        _full.Text = _setup.WhyFull(room, _texts);
        (_add.Visible, _full.Visible) = (_full.Text.Length == 0, _full.Text.Length > 0);
    }

    private void Add()
    {
        var card = _neighbors[_setup.NeighborCount];
        card.IsOpen = false;
        _setup.Add();

        // The tip of the button would cover the new card.
        TipLayer.Show(null, _add);
        Changed?.Invoke();
        if (!_add.Visible)
        {
            card.Holder?.GrabFocus(!MenuLayer.IsByKey);
        }
        Grew?.Invoke(_add.Visible ? _add : _full);
    }

    // The cards stay, and their choices move up. So the keyboard is on the same button of the next neighbor.
    private void Remove(int place)
    {
        for (var at = place; at < _setup.NeighborCount - 1; at++)
        {
            _neighbors[at].IsOpen = _neighbors[at + 1].IsOpen;
        }
        _setup.Remove(place);
        Changed?.Invoke();
        if (place == _setup.NeighborCount)
        {
            (place > 0 ? _neighbors[place - 1].Remover! : _add).GrabFocus(!MenuLayer.IsByKey);
        }
    }
}
