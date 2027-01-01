using Terra.Sim.Buildings;
using Terra.Sim.Cheats;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Cheats;

public sealed class CheatTests
{
    private static SmallTown Town(bool isOn = true, bool hasStore = true)
    {
        var town = new SmallTown();
        town.World.Set(town.World.Create(), GameChoices.Land(1) with { Cheats = isOn });
        if (hasStore)
        {
            town.Building(BuildingType.Store, 28, 28);
        }
        for (var i = 0; i < 6; i++)
        {
            town.Person(26 + i, 36);
        }
        town.Run(1);
        return town;
    }

    private static void Use(SmallTown town, CheatKind kind)
    {
        OrderSystem.Give(town.World, new Cheat(kind));
        town.Run(1);
    }

    private static int Lying(World world, Good good) => world.All<Pile>().Where(item => item.Component.Good == good).Sum(item => item.Component.Amount);

    private static int Stored(World world, Good good) => world.All<Stock>().Sum(item => item.Component.Held[good]);

    [Theory]
    [InlineData(CheatKind.Wood, Good.Wood)]
    [InlineData(CheatKind.Stone, Good.Stone)]
    public void Goods_go_into_the_stores_and_the_rest_lies_on_the_ground(CheatKind kind, Good good)
    {
        var town = Town();
        Use(town, kind);
        Use(town, kind);
        Assert.Equal(400, Stored(town.World, good) + Lying(town.World, good));
        Assert.True(Lying(town.World, good) > 0);
        foreach (var (store, _) in town.World.All<Stock>())
        {
            Assert.True(Storage.Room(town.World, store, good) >= 0);
        }
    }

    [Fact]
    public void Food_is_bread_for_one_season_and_lies_beside_the_people_without_a_store()
    {
        var town = Town(hasStore: false);
        Use(town, CheatKind.Food);

        // Six grown people eat 600 each in a day, and a loaf has 150.
        Assert.Equal(24 * Calendar.DaysPerSeason, Lying(town.World, Good.Bread));
    }

    [Fact]
    public void Coins_lie_in_the_chest()
    {
        var town = Town();
        var before = CoinRules.Of(town.World)?.Coins ?? 0;
        Use(town, CheatKind.Coins);
        Assert.Equal(before + (1_000 * CoinRules.Hundred), CoinRules.Of(town.World)!.Coins);
    }

    [Fact]
    public void Each_site_is_ready_as_its_builders_leave_it()
    {
        var town = Town();
        var hut = town.Site(BuildingType.Hut, 36, 30);
        town.Tree(36, 30);
        var camp = town.Site(BuildingType.WoodCamp, 40, 30);
        Use(town, CheatKind.Build);
        foreach (var site in (Entity[])[hut, camp])
        {
            Assert.False(town.World.Has<Site>(site));
            Assert.Equal(0, town.World.Get<Stock>(site).Held.Total);
        }
        Assert.Empty(town.World.All<Felling>());
        town.Run(2_000);
    }

    [Fact]
    public void One_piece_of_knowledge_is_complete()
    {
        var town = Town();
        var piece = CheatRules.Next(town.World);
        Assert.NotNull(piece);
        Use(town, CheatKind.Knowledge);
        Assert.True(KnowledgeRules.Knows(town.World, piece.Value));
    }

    [Fact]
    public void The_whole_land_stays_in_sight_of_the_city_that_asked()
    {
        var town = Town();
        town.World.Set(town.World.Create(), new Vision(false, true));
        Use(town, CheatKind.Map);
        town.Run(2 * SightSystem.Round);
        var map = town.World.All<SightMap>()[0].Component;
        Assert.True(map.Sees(SmallTown.At(2, 2)));
        Assert.True(map.Sees(SmallTown.At(62, 62)));
    }

    [Fact]
    public void A_game_with_cheats_off_refuses_each_one()
    {
        var town = Town(isOn: false);
        var sites = town.Site(BuildingType.Hut, 36, 30);
        foreach (var kind in Enum.GetValues<CheatKind>())
        {
            Use(town, kind);
        }
        Assert.Equal(0, Stored(town.World, Good.Wood) + Lying(town.World, Good.Wood) + Lying(town.World, Good.Bread));
        Assert.True(town.World.Has<Site>(sites));
        Assert.Null(CheatRules.Of(town.World));
        Assert.All(town.World.All<RefusedOrder>(), item => Assert.Equal(Refusal.NoCheats, item.Component.Reason));
    }

    [Fact]
    public void A_cheat_with_nothing_to_do_marks_no_city()
    {
        var town = Town();
        Use(town, CheatKind.Build);
        Assert.Null(CheatRules.Of(town.World));
    }

    [Fact]
    public void Two_games_stay_equal_and_a_load_remembers_the_first_cheat()
    {
        SmallTown[] towns = [Town(), Town()];
        foreach (var town in towns)
        {
            town.Site(BuildingType.Hut, 36, 30);
            foreach (var kind in Enum.GetValues<CheatKind>())
            {
                Use(town, kind);
            }
            town.Run(300);
        }
        Assert.Equal(towns[0].World.StateHash(), towns[1].World.StateHash());
        var loaded = SaveFile.Read(SaveFile.Write(towns[0].World, new() { Version = "1.0.0" }, []), GameRules.Systems());
        Assert.Equal(CheatRules.Of(towns[0].World), CheatRules.Of(loaded));
        Assert.True(CheatRules.IsOn(loaded));
    }
}
