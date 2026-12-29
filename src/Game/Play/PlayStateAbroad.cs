using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>What the player does with the other cities.</summary>
internal sealed partial class PlayState
{
    private readonly Dictionary<int, DealDraft> _drafts = [];
    private int _chosen;
    private bool _isPageBelow;
    private IReadOnlyList<int> _known = [];
    private (SimWorld? Of, long Tick) _knownAt;

    /// <summary>The other cities that we know: see <see cref="NeighborNews.Known"/>.</summary>
    /// <remarks>The screen asks many times in each picture, and only a tick can change the answer.</remarks>
    public IReadOnlyList<int> Neighbors
    {
        get
        {
            var now = (Whole, Whole.Now);
            if (_knownAt != now)
            {
                (_knownAt, _known) = (now, NeighborNews.Known(Whole));
            }
            return _known;
        }
    }

    /// <summary>The neighbor of the page: the last one that the player opened, or the first one. It is null for a city that is alone.</summary>
    public int? Neighbor => Neighbors is { Count: > 0 } known ? known.Contains(_chosen) ? _chosen : known[0] : null;

    /// <summary>
    /// Also what our people do not see. Only the words about the relation read it. The name, the place and the age of our news
    /// must come from <see cref="NeighborNews"/>, which tells no secret.
    /// </summary>
    public SimWorld Whole => clock.Whole;

    /// <summary>The page about the neighbor is on the screen.</summary>
    public bool IsRelationOpen
    {
        get;
        set
        {
            field = value;
            CloseDeals();

            // All pages have the same place on the screen.
            IsLifeOpen &= !value;
            IsKnowledgeOpen &= !value;
            IsChestOpen &= !value;
        }
    }

    /// <summary>The window of a deal takes the place of the page about the neighbor.</summary>
    public bool IsDealsOpen { get; private set; }

    /// <summary>The window shows the offer of their messenger, and not our own new one.</summary>
    public bool IsOfferOpen { get; private set; }

    /// <summary>The board with all that can go on one side is open: true for what we offer, false for what we ask for.</summary>
    public bool? Board { get; set; }

    /// <summary>The deal that the player puts together with the neighbor of the page. It stays when the page closes, and each neighbor has its own.</summary>
    public DealDraft Draft
    {
        get
        {
            var city = Neighbor ?? 0;
            if (!_drafts.TryGetValue(city, out var draft))
            {
                _drafts[city] = draft = new(city);
            }
            return draft;
        }
    }

    /// <summary>The square of our city, the first one of them, or null.</summary>
    private Entity? Square => Squares.Of(world, Ownership.FirstCity).Select(square => (Entity?)square).FirstOrDefault();

    /// <summary>The city has no square and builds none, so the way to the first deal is to build one.</summary>
    public bool CanBuildSquare => !world.Ours<Building>().Any(item => item.Component.Role == Role.Square);

    /// <summary>
    /// Opens the window for a new deal of ours with this neighbor. The deal is an order at the square, so the square is selected below it,
    /// and its panel shows the order after the send.
    /// </summary>
    public void OpenDeals(int city)
    {
        var isPage = IsRelationOpen && !IsDealsOpen;
        if (!SelectSquare())
        {
            return;
        }
        OpenRelation(city);
        (IsDealsOpen, IsOfferOpen, Board, _isPageBelow) = (true, false, null, isPage);
    }

    /// <summary>Opens the window with the offer that a messenger of this neighbor brought.</summary>
    /// <param name="city">The neighbor.</param>
    /// <param name="fromSquare">The panel of the square comes back after it, and not the page of the neighbor.</param>
    public void OpenOffer(int city, bool fromSquare = false)
    {
        ClosePages();
        OpenRelation(city);
        (IsDealsOpen, IsOfferOpen, Board, _isPageBelow) = (true, true, null, !fromSquare);
    }

    /// <summary>Back to where the window came from: the page about the neighbor, or the panel of the square.</summary>
    public void CloseDeals()
    {
        var closesPage = IsDealsOpen && !_isPageBelow;
        (IsDealsOpen, IsOfferOpen, Board) = (false, false, null);
        if (closesPage)
        {
            IsRelationOpen = false;
        }
    }

    /// <summary>Selects the square, so its panel shows the orders and their answers. It is false when the city has none.</summary>
    public bool SelectSquare()
    {
        if (Square is not { } square)
        {
            return false;
        }
        ClosePages();
        if (Selection.Items is not [var only] || !Squares.Of(world, Ownership.FirstCity).Any(item => item.Id == only))
        {
            StopFollowing();
            Selection.Set([square.Id]);
        }
        return true;
    }

    /// <summary>Gives the player a square to build.</summary>
    public void BuildSquare()
    {
        ClosePages();
        Hold(BuildingType.Square);
    }

    /// <summary>Opens the page about a neighbor from the panel of the square.</summary>
    public void ShowRelation(int city)
    {
        ClosePages();
        OpenRelation(city);
    }

    /// <summary>The key closes the page, or opens the one that matters most now: see <see cref="NeighborNews.ToOpen"/>.</summary>
    public void ToggleRelation()
    {
        var city = IsRelationOpen ? null : NeighborNews.ToOpen(Whole, _chosen);
        (_chosen, IsRelationOpen) = (city ?? _chosen, city is not null);
    }

    /// <summary>Opens the page about this neighbor.</summary>
    public void OpenRelation(int city) => (_chosen, IsRelationOpen) = (city, true);

    /// <summary>The flag of a neighbor opens its page, and closes it when it is there already.</summary>
    public void ToggleRelation(int city)
    {
        if (IsRelationOpen && Neighbor == city)
        {
            IsRelationOpen = false;
            return;
        }
        OpenRelation(city);
    }

    /// <summary>Goes to the messenger of this neighbor who waits. The panel of the selection shows the words and the answers.</summary>
    public void Talk(int city)
    {
        if (MessengerWords.Waiting(world, city) is { } person)
        {
            IsRelationOpen = false;
            Selection.Set([person]);
            GoTo([person]);
        }
    }

    /// <summary>Tells the messenger the answer. The own city of the messenger hears it only later.</summary>
    public void Reply(int person, Choice choice)
    {
        Give([MessengerWords.Answer(person, choice)]);
        Say(texts["said.answer"]);

        // The messenger goes home now, and the camera stays here. The square stays selected, because its panel shows what goes on.
        StopFollowing();
        if (Selection.Items.Contains(person))
        {
            Selection.Click(0, false);
        }
    }

    /// <summary>Moves the camera to another city, where we last saw it.</summary>
    public void Visit(int city)
    {
        if (NeighborNews.Place(Whole, city) is { } place)
        {
            LookAt(place);
        }
    }

    public void LookAt(Position at) => camera.GoTo(new(at.X / 1000f, at.Z / 1000f));
}
