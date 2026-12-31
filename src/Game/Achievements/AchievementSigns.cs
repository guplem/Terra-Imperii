using Godot;
using Terra.Game.Interface;
using Terra.Sim.Achievements;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;

namespace Terra.Game.Achievements;

/// <summary>The picture of each achievement: the painted building or good that it is about, and a drawn sign for all others.</summary>
internal static class AchievementSigns
{
    public static Control Picture(IconStudio studio, PeopleKind people, Achievement achievement, float size)
    {
        var kind = AchievementKinds.Of(achievement);
        var picture = PlaceOf(kind) is { } role ? TopBar.Picture(studio.Of(new Design(people.First(role))), size)
            : kind.Building is { } type ? TopBar.Picture(studio.Of(new Design(type)), size)
            : GoodOf(achievement) is var good and not Good.None ? TopBar.Picture(studio.Of(good), size)
            : (Control)new Glyph(Of(achievement), size * 0.72f, Style.TerracottaDark);
        picture.CustomMinimumSize = new(size, size);
        return picture;
    }

    private static Role? PlaceOf(AchievementKind kind) => kind.Achievement switch
    {
        Achievement.FreshWater => Role.Water,
        Achievement.GoodLife => Role.Temple,
        Achievement.FirstCamp => Role.Wood,
        Achievement.FirstSchool => Role.School,
        _ => null,
    };

    private static Good GoodOf(Achievement achievement) => achievement switch
    {
        Achievement.WinterWood => Good.Wood,
        Achievement.FullStores or Achievement.OwnBread => Good.Bread,
        _ => Good.None,
    };

    private static Sign Of(Achievement achievement) => achievement switch
    {
        Achievement.SafeYear => Sign.Home,
        Achievement.RoofForAll => Sign.Bed,
        Achievement.HappyPeople or Achievement.HappyCity => Sign.Happy,
        Achievement.FirstChild or Achievement.TenChildren or Achievement.Grandparent => Sign.Person,
        Achievement.Newcomers or Achievement.Village or Achievement.Town or Achievement.City => Sign.People,
        Achievement.AllCrafts => Sign.GiveWork,
        Achievement.PavedRoads => Sign.Road,
        Achievement.Master => Sign.Knowledge,
        _ => Sign.Laurel,
    };
}
