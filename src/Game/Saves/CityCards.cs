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
    private const int Gap = 18;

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
    /// <param name="name">The field for the name of the player's imperium.</param>
    public CityCards(GameSetup setup, Texts texts, float width, Control name)
    {
        (_setup, _texts) = (setup, texts);
        Style.Quiet(this);
        AddThemeConstantOverride("separation", Gap);
        _mine = new(setup, null, texts, width, name);
        _neighbors = [.. Enumerable.Range(0, GameChoices.MostNeighbors).Select(place => new CityCard(setup, place, texts, width))];
        _add = new("menu.neighbors.add", texts["setup.neighbors.add"], Add, Style.Name, ButtonKind.Quiet) { IsFlush = true, Sign = Sign.Plus, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        ChoiceStrip.Explain(_add, () => new(texts["setup.neighbors.add"], setup.HelpOfAdd(texts)));
        _full = Style.Paragraph("", width, Style.Body, Style.SoftInk);
        AddChild(_mine);
        foreach (var (place, card) in _neighbors.Index())
        {
            card.Changed += () => Changed?.Invoke();
            card.Removed += () => Remove(place);
            card.Opened += () => Grew?.Invoke(card);
            card.Folded += Join;
            AddChild(card);
        }
        _mine.Changed += () => Changed?.Invoke();
        AddChild(_add);
        AddChild(_full);
    }

    /// <summary>The player chose something, or a neighbor came or went.</summary>
    public event Action? Changed;

    /// <summary>The list has something new, and the player wants to see this part.</summary>
    public event Action<Control>? Grew;

    /// <summary>The places where the list can stop, so that it begins with a whole card.</summary>
    public IEnumerable<Control> Stops => _neighbors.Prepend(_mine).Where(card => card.Visible);

    /// <summary>The first part below the cards. The keyboard goes there when the cards have nothing for it.</summary>
    public Control? Beyond { get; set; }

    /// <summary>The first part that the keyboard can reach.</summary>
    public Control? Holder => _mine.Holder ?? (_setup.NeighborCount > 0 ? _neighbors[0].Holder : null) ?? (_add.Visible ? _add : Beyond);

    /// <summary>For a robot: `neighbors=3`.</summary>
    public bool Shows(string option) => option == $"{GameSetup.Neighbors}={_neighbors.Count(card => card.Visible)}";

    /// <summary>Shows the cities of this moment.</summary>
    /// <param name="mine">The color of the player.</param>
    /// <param name="room">How many neighbors fit on the land, or null while nobody knows it.</param>
    public void Refresh(Color mine, int? room)
    {
        var held = IsInsideTree() ? GetViewport().GuiGetFocusOwner() : null;
        _mine.Refresh(CityFlag.Ours(mine.ToHtml(false)), true);
        foreach (var (place, card) in _neighbors.Index())
        {
            card.Visible = place < _setup.NeighborCount;
            card.Refresh(CityFlag.Of(place), room is null || place < room);
        }
        _full.Text = _setup.WhyFull(room, _texts);
        (_add.Visible, _full.Visible) = (_full.Text.Length == 0, _full.Text.Length > 0);

        Join();

        // The land can become ready while the keyboard is on a part that goes away. The next part is never a cross while
        // another one is there, because a player who still presses Enter would lose a neighbor.
        if (held is not null && IsAncestorOf(held) && !held.IsVisibleInTree())
        {
            var last = _neighbors.TakeWhile(card => !card.IsAncestorOf(held)).LastOrDefault(card => card.Visible && card.HasRoom);
            (last?.Holder ?? Holder)?.GrabFocus(!MenuLayer.IsByKey);
        }
    }

    // By itself, the engine looks for the nearest part and jumps over a short row at the right side.
    private void Join()
    {
        if (!IsInsideTree())
        {
            return;
        }
        var lines = _neighbors.Prepend(_mine).Where(card => card.Visible).SelectMany(card => card.Lines).ToList();
        lines.AddRange(((Control?[])[_add.Visible ? _add : null, Beyond]).OfType<Control>().Select(part => ((IReadOnlyList<Control>, Control))([part], part)));
        foreach (var (upper, lower) in lines.Zip(lines.Skip(1)))
        {
            foreach (var part in upper.Parts)
            {
                part.FocusNeighborBottom = lower.Holder.GetPath();
            }
            foreach (var part in lower.Parts)
            {
                part.FocusNeighborTop = upper.Holder.GetPath();
            }
        }
    }

    private void Add()
    {
        _neighbors[_setup.NeighborCount].IsOpen = false;
        _setup.Add();

        // The tip of the button would cover the new card.
        TipLayer.Show(null, _add);
        Changed?.Invoke();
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
            (place > 0 ? _neighbors[place - 1].Remover : Holder)?.GrabFocus(!MenuLayer.IsByKey);
        }
    }
}
