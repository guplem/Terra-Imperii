using Terra.Play.Keys;
using Terra.Play.Selections;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Money;
using Xunit;

namespace Terra.Play.Tests.Keys;

public sealed class KeyChoiceTests
{
    private static readonly KeyAction Center = KeyActions.Of(Command.Center);
    private static readonly KeyAction GiveWork = KeyActions.Of(Command.GiveWork);
    private static readonly KeyAction ShowWorkers = KeyActions.Of(Command.ShowWorkers);

    [Fact]
    public void Two_actions_of_the_same_moment_never_share_a_first_key()
    {
        AssertNoneCollide(KeyChoice.Default);
        Assert.All(KeyActions.All, action => Assert.True(KeyNames.IsFree(action.Key), action.Name));
        Assert.All(KeyActions.All, action => Assert.NotEqual(KeyTime.None, action.At));
    }

    // Its action is away while the switch of the coins is off. When the switch turns on, its key must be free.
    [Fact]
    public void The_page_of_the_chest_waits_for_the_coins_and_has_a_free_key()
    {
        Assert.Equal(CoinRules.IsOn, KeyActions.All.Contains(KeyActions.Chest));
        Assert.All(KeyActions.All.Where(action => action != KeyActions.Chest && action.Meets(KeyActions.Chest)), action => Assert.NotEqual(KeyActions.Chest.Key, action.Key));
    }

    [Fact]
    public void The_key_of_the_full_screen_is_not_free()
    {
        Assert.False(KeyNames.IsFree(KeyNames.Screen));
        Assert.Equal(Center.Key, KeyChoice.Read(name => name == Center.Name ? KeyNames.Screen : "")[Center]);
    }

    [Fact]
    public void A_free_key_changes_only_its_action()
    {
        var choice = KeyChoice.Default.With(Center, "J");
        Assert.Equal(("J", "H"), (choice[Center], choice[KeyActions.Home]));
        Assert.Equal((Center, null), (choice.At("J", KeyTime.People), choice.At("F", KeyTime.People)));
        Assert.Equal(KeyActions.GoToStone, choice.At("F", KeyTime.Placing));
        Assert.True(choice.With(Center, "F").IsDefault);
    }

    [Fact]
    public void Two_actions_swap_their_keys()
    {
        var swap = KeyChoice.Default.Swap(KeyActions.Rotate, "F");
        Assert.Equal([KeyActions.Rotate], swap.Come);
        Assert.Equal([KeyActions.GoToStone], swap.Go);

        // To go home works also while the pointer holds a building, so the keys F of that moment and of the menu must leave too.
        swap = KeyChoice.Default.Swap(KeyActions.Home, "F");
        Assert.Equal([KeyActions.Home], swap.Come);
        Assert.Equal([Center, KeyActions.GoToStone, .. KeyActions.All.Where(action => action.Name is "Shrine" or "Sheepfold" or "Temple")], swap.Go);
        var choice = KeyChoice.Default.With(KeyActions.Home, "F");
        Assert.Equal(("F", "H", "H"), (choice[KeyActions.Home], choice[Center], choice[KeyActions.GoToStone]));
    }

    [Fact]
    public void A_swap_takes_the_others_of_the_old_key_with_it()
    {
        // The pause works always. When it gets R, all that had R must leave R.
        var swap = KeyChoice.Default.Swap(GiveWork, "Space");
        Assert.Equal([KeyActions.Pause], swap.Go);
        Assert.Equal([GiveWork, ShowWorkers, KeyActions.Of(Command.First), KeyActions.Rotate, KeyActions.Of(BuildingType.Canal)!, KeyActions.Of(BuildingType.Road)!, KeyActions.Of(new Design(BuildingType.BrickHouse, Civilization.Egypt))!], swap.Come);
        AssertNoneCollide(KeyChoice.Default.With(GiveWork, "Space"));
    }

    [Fact]
    public void No_change_ever_makes_a_collision()
    {
        var chance = new Random(88);
        var keys = KeyActions.All.Select(action => action.Key).Append("G").Append("J").Distinct().ToArray();
        var choice = KeyChoice.Default;
        for (var i = 0; i < 400; i++)
        {
            var (action, key) = (KeyActions.All[chance.Next(KeyActions.All.Count)], keys[chance.Next(keys.Length)]);
            choice = choice.With(action, key);
            Assert.Equal(key, choice[action]);
            AssertNoneCollide(choice);
        }
    }

    [Fact]
    public void The_keys_are_the_same_after_a_restart()
    {
        Dictionary<string, string> file = [];
        var choice = KeyChoice.Default.With(Center, "H").With(KeyActions.Pause, KeyNames.Plus);
        choice.Write(file.Add);
        var again = KeyChoice.Read(name => file.GetValueOrDefault(name, ""));
        Assert.All(KeyActions.All, action => Assert.Equal(choice[action], again[action]));
        Assert.False(again.IsDefault);

        KeyChoice.Default.Write((name, key) => file[name] = key);
        Assert.True(KeyChoice.Read(name => file.GetValueOrDefault(name, "")).IsDefault);
    }

    [Theory]
    [InlineData("")]
    [InlineData("banana")]
    [InlineData("Escape")]
    [InlineData("Key1")]
    [InlineData("Shift")]
    [InlineData("Left")]
    [InlineData("w")]
    public void A_broken_value_gives_the_first_key(string value) =>
        Assert.True(KeyChoice.Read(_ => value).IsDefault);

    [Fact]
    public void A_file_with_a_collision_loses_only_the_keys_that_collide()
    {
        Dictionary<string, string> file = new() { ["Center"] = "H", ["Pause"] = "J", ["Unknown"] = "U" };
        var choice = KeyChoice.Read(name => file.GetValueOrDefault(name, ""));
        Assert.Equal(("F", "H", "J"), (choice[Center], choice[KeyActions.Home], choice[KeyActions.Pause]));

        // All keys are the same key: nothing stays, and nothing waits for ever.
        AssertNoneCollide(KeyChoice.Read(_ => "G"));
    }

    private static void AssertNoneCollide(KeyChoice choice) =>
        Assert.Equal([], KeyActions.All.SelectMany(one => KeyActions.All.Where(other => one.Meets(other) && choice[one] == choice[other]).Select(other => $"{one.Name}, {other.Name}: {choice[one]}")));
}
