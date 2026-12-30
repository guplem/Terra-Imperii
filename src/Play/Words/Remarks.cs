using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>What a building of ours waits for: goods, people or room. Nobody suffers from it.</summary>
internal static class Remarks
{
    private const int SiteWaits = 90 * World.TicksPerSecond;
    private const string NoWorkers = "notice.no-workers";
    private const string StoreFull = "notice.store-full";
    private const string GoodsWait = "notice.GoodsWait";

    /// <summary>
    /// One row for all places with nobody to work, and one for all that is full. The first of each kind is the one that a click
    /// finds.
    /// </summary>
    public static IReadOnlyList<Notice> Joined(Texts texts, IReadOnlyList<Notice> each)
    {
        var empty = each.Where(notice => notice.Key == NoWorkers).ToArray();
        var full = each.Where(notice => notice.Key is StoreFull or GoodsWait).OrderBy(notice => notice.Key != StoreFull).ToArray();
        var rows = each.Except(empty).Except(full).ToList();
        if (empty.Length > 0)
        {
            rows.Add(empty[0] with
            {
                Id = NoWorkers,
                Text = empty.Length == 1 ? empty[0].Text : string.Join(". ", empty.Select(notice => notice.Text).Distinct()),
                Line = empty.Length == 1 ? empty[0].Line : texts["short.no-workers.many", empty.Length],
                Since = empty.Min(notice => notice.Since),
            });
        }
        if (full.Length > 0)
        {
            rows.Add(full[0] with { Id = StoreFull, Build = full.Select(notice => notice.Build).FirstOrDefault(help => help is not null), Text = string.Join(". ", full.Select(notice => notice.Text).Distinct()), Since = full.Min(notice => notice.Since) });
        }
        return rows;
    }

    // The food comes first: with nobody at the bakery, a city has the largest problem.
    private static int NeedOf(World world, Building building) =>
        Culture.PeopleOf(world).FoodChain.ToList().IndexOf(building.Role) is >= 0 and var at ? at : int.MaxValue;

    // The place that needs people most is the first one.
    public static List<Notice> Of(World world, Texts texts)
    {
        List<Notice> notices = [];
        Amounts? there = null;
        foreach (var (entity, site) in world.Ours<Site>())
        {
            var building = world.Get<Building>(entity);
            var type = building.Type;
            if (BuildingKinds.IsOpen(type) || world.Now - site.Since < SiteWaits || Construction.CanBuild(world, entity) || !Construction.IsClear(world, entity))
            {
                continue;
            }
            var lacks = SiteWords.Lacks(world, entity, there ??= SiteWords.There(world));
            foreach (var good in GoodKinds.All.Where(good => lacks[good] > 0).Take(1))
            {
                var help = SiteWords.Maker(world, good) is { } maker && !SiteWords.HasMaker(world, maker) ? maker : (BuildingType?)null;

                // The camp needs wood itself, so without a first tree nothing goes on.
                var isStuck = building.Role == Role.Wood && good == Good.Wood && help is null
                    && !world.Ours<Building>().Any(item => item.Component.Role == Role.Wood && Storage.IsReady(world, item.Entity));
                notices.Add(new(
                    texts[isStuck ? "notice.needs.Tree" : good == Good.Straw ? "notice.needs.Straw" : help is null ? "notice.site-waits" : $"notice.needs.{help}", BuildingWords.Name(world, texts, building), texts[$"good.{good}"]], entity.Id, help, Key: "notice.site-waits")
                {
                    Id = $"site:{entity.Id}",
                    IsRemark = true,
                    Line = texts["short.site-waits", BuildingWords.Name(world, texts, building), texts[$"good.{good}"]],
                });
            }
        }
        foreach (var (entity, building) in world.Ours<Building>().OrderBy(item => NeedOf(world, item.Component)))
        {
            if (ImportanceWords.LacksPeople(world, entity))
            {
                notices.Add(new(texts["notice.no-workers", BuildingWords.Name(world, texts, building)], entity.Id, Key: NoWorkers)
                {
                    Line = texts["short.no-workers", BuildingWords.Name(world, texts, building)],
                    Id = $"no-workers:{entity.Id}",
                    IsRemark = true,
                });
            }
            else if (Storage.IsStore(world, entity))
            {
                // Another store can still have room, and enough logs need no more shelves.
                foreach (var good in GoodKinds.All.Where(good => GoodKinds.Of(good).Stored && building.Kind.Stores(good) && Storage.Held(world, entity, good) >= Storage.Capacity(world, entity, good) && NeedsRoom(world, good)).Take(1))
                {
                    var help = StoreChoice.IsPlanned(world, good) ? null : StoreChoice.For(world, good);
                    var text = texts["notice.store-full", texts[$"good.{good}"]];
                    notices.Add(new(help is null ? text : $"{text}. {texts[$"step.{help}"]}", entity.Id, help, Key: StoreFull)
                    {
                        Line = texts["short.store-full", texts[$"good.{good}"]],
                        Id = $"store-full:{entity.Id}",
                        IsRemark = true,
                    });
                }
            }
        }
        if (WoodRoom(world, texts) is { } advice)
        {
            notices.Add(advice);
        }
        return notices;
    }

    /// <summary>
    /// In autumn, the woodcutters stop when the stores are full. When that is less than the winter needs, the player hears it while a
    /// store for logs still helps. A few logs in empty stores have room enough, so there the notice about the fuel is the right one.
    /// </summary>
    private static Notice? WoodRoom(World world, Texts texts)
    {
        if (Clock.SeasonOf(world.Now) != Season.Autumn)
        {
            return null;
        }
        var (room, held, first) = (0, 0, 0);
        foreach (var (store, building) in world.Ours<Building>().Where(item => item.Component.Kind.Stores(Good.Wood) && Storage.IsStore(world, item.Entity)))
        {
            (room, held, first) = (room + Storage.Limit(world, store, Good.Wood), held + Storage.Held(world, store, Good.Wood), first == 0 ? store.Id : first);
        }
        var goal = Supply.Goal(world, Ownership.FirstCity, Good.Wood);
        return first == 0 || room >= goal || held * 2 < room || Supply.IsOwn(world, Ownership.FirstCity, Good.Wood) || StoreChoice.IsPlanned(world, Good.Wood)
            || StoreChoice.For(world, Good.Wood) is not { } help ? null
            : new($"{texts["notice.wood-room", texts["units.Wood", goal], room]}. {texts[$"step.{help}"]}", first, help, Key: "notice.wood-room")
            {
                Line = texts["short.wood-room"],
                IsRemark = true,
            };
    }

    private static bool NeedsRoom(World world, Good good) =>
        !world.Ours<Building>().Any(item => Storage.IsStore(world, item.Entity) && Storage.Room(world, item.Entity, good) > 0)
        && (SiteWords.Maker(world, good) is not { } maker || ImportanceWords.Enough(world, maker) is null);
}
