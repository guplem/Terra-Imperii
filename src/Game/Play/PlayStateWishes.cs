using Godot;
using Terra.Play.Wishes;
using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Game.Play;

/// <summary>What the player does with the wishes that come after the first half hour.</summary>
internal sealed partial class PlayState
{
    /// <summary>The wishes of this city. A save gives the one that the player followed.</summary>
    public WishList Wishes { get; set; } = new();

    /// <summary>The plate of the wishes is open. A closed one leaves a small button.</summary>
    public bool HasWishes { get; private set; } = true;

    /// <summary>The wish for the save. A mark before it says that the plate is closed.</summary>
    public string WishMark => (HasWishes ? "" : ClosedMark) + Wishes.State;

    private const string ClosedMark = "-";

    public void ShowWishes(bool areThere) => HasWishes = areThere;

    /// <summary>Takes what <see cref="WishMark"/> wrote.</summary>
    public void ReadWishes(string mark)
    {
        HasWishes = !mark.StartsWith(ClosedMark, StringComparison.Ordinal);
        Wishes = new(HasWishes ? mark : mark[ClosedMark.Length..]);
    }

    /// <summary>A good place for the building at the pointer, or null. The player can choose another one.</summary>
    public Building? Suggested { get; private set; }

    /// <summary>The people got what they asked for, at this place in metres.</summary>
    public event Action<Vector2>? Granted;

    /// <summary>Goes to the place where the wish can come true, and gives the player the building.</summary>
    public void Show(PeopleWish wish)
    {
        if (wish.New != 0)
        {
            ShowGift(wish);
            return;
        }
        if (wish.Site(world) is { } site)
        {
            Selection.Set([site.Id]);
            GoTo([site.Id]);
            return;
        }
        Hold(wish.Build);
        Suggested = wish.Place;
        camera.GoTo(Metres(wish.Place));
        Turned?.Invoke(wish.Place.Degrees);
    }

    /// <summary>Gives the player the building that is missing, or shows the homes with no store near.</summary>
    public void Show(ComfortWish wish)
    {
        if (wish.Missing is { } build)
        {
            Hold(build);
            return;
        }
        Selection.Set(wish.Homes);
        GoTo(wish.Homes);
    }

    /// <summary>Goes to the thing that the people got.</summary>
    public void ShowGift(PeopleWish wish) => camera.GoTo(GiftOf(wish));

    public void Grant(PeopleWish wish) => Granted?.Invoke(GiftOf(wish));

    private Vector2 GiftOf(PeopleWish wish) => Metres(wish.Gift(world) ?? wish.Place);

    private static Vector2 Metres(Building building) => new(building.Middle.X / 1000f, building.Middle.Z / 1000f);
}
