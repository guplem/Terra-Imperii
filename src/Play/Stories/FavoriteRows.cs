using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Notices;

namespace Terra.Play.Stories;

/// <summary>What a notice of the rules says about people: whose row it is, and which events of their lives it tells.</summary>
internal static class FavoriteRows
{
    /// <summary>The thing of the row, its words if they change, if it has the star, and another place for the camera.</summary>
    public static (int Target, string? Line, bool IsFavorite, Position? At) Of(World world, Texts texts, Sim.Notices.Notice notice, int target)
    {
        var favorites = new Favorites(world, texts);
        var own = favorites.Has(target) || (world.TryGet<Grave>(new(target), out var at) && at.WasRemembered);
        switch (notice.Kind)
        {
            case NoticeKind.Birth when There(world, notice.Place) is not 0 and var child:
                var isHis = world.TryGet<Citizen>(new(child), out var born) ? born.Sex == Sex.Male : world.Get<Grave>(new(child)).Name.Sex == Sex.Male;
                var parents = Family.Of(world, new(notice.Place));
                return (target, texts[$"short.Birth.{(isHis ? Sex.Male : Sex.Female)}", favorites.Name(child)],
                    favorites.Knows(notice.Place) || favorites.Has(parents.Mother) || favorites.Has(parents.Father), null);
            case NoticeKind.Wedding when There(world, notice.Place) is not 0 and var bride && There(world, notice.Then) is not 0 and var groom:
                // A favorite and the new partner need no words about the family: the row says who married whom.
                var isOwn = favorites.Has(notice.Place) || favorites.Has(notice.Then);
                return (target, texts["short.Wedding.names", isOwn ? PersonWords.Name(world, texts, bride) : favorites.Name(bride), isOwn ? PersonWords.Name(world, texts, groom) : favorites.Name(groom)],
                    isOwn || favorites.Knows(notice.Place) || favorites.Knows(notice.Then), null);
            case >= NoticeKind.DiedOfAge and <= NoticeKind.DiedInCombat when Dead(world, favorites, notice) is not 0 and var grave:
                var its = world.Get<Grave>(new(grave));
                var isFamily = its.WasRemembered || favorites.Knows(its.Name.Id);
                var line = notice.Kind == NoticeKind.DiedOfAge ? texts["short.DiedOfAge.name", favorites.Name(grave)]
                    : isFamily ? Several(texts, $"{notice.Kind}", favorites.Subject(grave), notice.Count - 1)
                    : null;
                // Not the newest one: the camera goes to where this one died.
                return (grave, line, isFamily, grave == notice.Place ? null : its.Place);
            case NoticeKind.FamilyLeft or NoticeKind.LittleFood or NoticeKind.Thirsty or NoticeKind.Freezing or NoticeKind.Unhappy or NoticeKind.NoPay:
                var sufferer = favorites.People.FirstOrDefault(person => Suffers(world, notice, new(person)));
                return sufferer == 0 ? (target, null, own, null)
                    : (sufferer, Several(texts, notice.Kind == NoticeKind.LittleFood ? "Hungry" : $"{notice.Kind}", PersonWords.Name(world, texts, sufferer), notice.Count - 1), true, null);
            default:
                return (target, null, own, null);
        }
    }

    /// <summary>The events that this notice tells already, so no second row says them.</summary>
    public static IEnumerable<string> Events(World world, Sim.Notices.Notice notice) => notice.Kind switch
    {
        NoticeKind.Birth => [$"born:{notice.Place}"],
        NoticeKind.Wedding => [$"wed:{notice.Place}", $"wed:{notice.Then}"],

        // Only the first death of old age is in a notice. The others of the same day are not in its count.
        NoticeKind.DiedOfAge => world.TryGet<Grave>(new(notice.Place), out var grave) ? [$"died:{grave.Name.Id}"] : [],
        >= NoticeKind.DiedOfHunger and <= NoticeKind.DiedInCombat => Counted(world, notice).Select(item => $"died:{item.Grave.Name.Id}"),
        _ => [],
    };

    private static IEnumerable<(Entity Entity, Grave Grave)> Counted(World world, Sim.Notices.Notice notice)
    {
        var cause = notice.Kind switch
        {
            NoticeKind.DiedOfHunger => DeathCause.Hunger,
            NoticeKind.DiedOfThirst => DeathCause.Thirst,
            NoticeKind.DiedOfCold => DeathCause.Cold,
            _ => DeathCause.Combat,
        };
        return world.Ours<Grave>().Where(item => item.Component.Cause == cause && item.Component.Died >= notice.Since);
    }

    // The person, or the grave of the person, so that a kept row still names who it was. Else 0.
    private static int There(World world, int person) => world.Has<Citizen>(new(person)) ? person
        : world.All<Grave>().Where(item => item.Component.Name.Id == person).Select(item => item.Entity.Id).FirstOrDefault();

    // The grave that the row names: a favorite, then the family of one, then the newest one.
    private static int Dead(World world, Favorites favorites, Sim.Notices.Notice notice)
    {
        var newest = world.Has<Grave>(new(notice.Place)) ? notice.Place : 0;
        if (notice.Kind == NoticeKind.DiedOfAge || favorites.People.Count == 0 && newest == 0)
        {
            return newest;
        }
        var all = Counted(world, notice).ToArray();
        var own = all.FirstOrDefault(item => item.Grave.WasRemembered).Entity.Id;
        own = own != 0 ? own : all.FirstOrDefault(item => favorites.Knows(item.Grave.Name.Id)).Entity.Id;
        return own != 0 ? own : newest;
    }

    private static bool Suffers(World world, Sim.Notices.Notice notice, Entity person) =>
        notice.Kind == NoticeKind.FamilyLeft ? world.Has<Leaving>(person)
            : (notice.Kind != NoticeKind.LittleFood || notice.Count > 0) && NoticeRules.Suffers(world, notice.Kind, person);

    // Such as "Livia and 3 others are freezing".
    private static string Several(Texts texts, string what, string name, int others) =>
        texts[others <= 0 ? $"short.own.{what}" : others == 1 ? $"short.own.{what}.two" : $"short.own.{what}.more", name, others];
}
