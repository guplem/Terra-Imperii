using System.Numerics;
using System.Text.Json;
using Godot;
using Terra.Game.People;
using Terra.Play.Civilizations;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>Each people has its own clothes, and nobody wears a thing that the models do not have.</summary>
public sealed class LookTests
{
    private const Wear Hats = Wear.Hat | Wear.Cap | Wear.Veil;
    private const Wear Hair = Wear.Cropped | Wear.Curly | Wear.Bald | Wear.Bun | Wear.HighBun | Wear.Braid | Wear.Pigtails | Wear.Bob | Wear.Wig | Wear.LongWig | Wear.SideLock | Wear.HairCloth;

    public static TheoryData<Clothes> All => [.. Enum.GetValues<Clothes>()];

    [Fact]
    public void Each_neighbor_of_a_full_land_has_clothes_of_its_own() => Assert.Equal(GameChoices.MostNeighbors, Livery.Count);

    [Theory]
    [MemberData(nameof(All))]
    public void Each_person_wears_only_what_the_models_of_the_people_have(Clothes clothes)
    {
        var options = OptionsOf(clothes);
        foreach (var look in Crowd(clothes))
        {
            Assert.Equal(clothes, look.Clothes);
            Assert.Equal(Wear.None, look.Wear & ~options[look.Figure]);
        }
    }

    [Theory]
    [MemberData(nameof(All))]
    public void Some_person_wears_each_part_of_the_models(Clothes clothes)
    {
        // No Roman look has the hat. Only the picture of the works adds it.
        var forWork = clothes == Clothes.Roman ? Wear.Hat : Wear.None;
        foreach (var (figure, has) in OptionsOf(clothes))
        {
            var worn = Crowd(clothes).Where(look => look.Figure == figure).Aggregate(Wear.None, (all, look) => all | look.Wear | WearRules.InWinter(look, true));
            Assert.Equal(Wear.None, has & ~worn & ~forWork);
        }
    }

    [Theory]
    [MemberData(nameof(All))]
    public void In_winter_each_person_with_warm_clothes_shows_them_and_nobody_else_does(Clothes clothes)
    {
        const Wear warm = Wear.Cloak | Wear.Shawl | Wear.Drape;
        var options = OptionsOf(clothes);
        foreach (var look in Crowd(clothes))
        {
            var (dressed, bare) = (WearRules.InWinter(look, true), WearRules.InWinter(look, false));
            Assert.Equal(1, BitOperations.PopCount((uint)(dressed & warm)));
            Assert.Equal(Wear.None, dressed & ~options[look.Figure]);
            Assert.Equal(look.Wear & ~warm, bare);
        }
    }

    [Theory]
    [MemberData(nameof(All))]
    public void Nobody_has_two_kinds_of_hair_or_two_hats(Clothes clothes)
    {
        foreach (var look in Crowd(clothes))
        {
            Assert.InRange(BitOperations.PopCount((uint)(look.Wear & Hair)), 0, 1);
            Assert.InRange(BitOperations.PopCount((uint)(look.Wear & Hats)), 0, 1);
        }
    }

    // The list names what may stay, so a new part of the head fails here until it has its place.
    [Theory]
    [MemberData(nameof(All))]
    public void A_helmet_covers_the_whole_head_and_armor_has_no_wide_cloth_over_it(Clothes clothes)
    {
        const Wear underHelmet = Wear.Beard | Wear.LongBeard | Wear.Earrings | Wear.Cloak | Wear.Tunic | Wear.Helmet | Wear.Mail;
        foreach (var (_, has) in OptionsOf(clothes))
        {
            var shown = WearRules.Shown(has | Wear.Helmet | Wear.Mail, Parts(has), isArmored: true);
            Assert.Equal(Wear.None, shown & ~underHelmet);
            Assert.Equal(has & (Wear.Beard | Wear.LongBeard), shown & (Wear.Beard | Wear.LongBeard));
        }
    }

    [Fact]
    public void A_wig_goes_away_below_the_hat_only_when_the_person_has_a_hat()
    {
        Assert.Equal(Wear.Hat, WearRules.Shown(Wear.Wig | Wear.Hat, [Wear.Wig, Wear.Hat], isArmored: false));
        Assert.Equal(Wear.Wig, WearRules.Shown(Wear.Wig | Wear.Hat, [Wear.Wig], isArmored: false) & Wear.Wig);
        Assert.Equal(Wear.Hat | Wear.Cropped, WearRules.Shown(Wear.Cap | Wear.Cropped | Wear.Hat, [Wear.Cap, Wear.Cropped, Wear.Hat], isArmored: false));
    }

    [Theory]
    [MemberData(nameof(All))]
    public void The_skin_and_the_hair_differ_inside_a_people(Clothes clothes)
    {
        var adults = Crowd(clothes).Where(look => look.Figure is Figure.Man or Figure.Woman).ToList();
        var light = adults.Select(look => look.Skin.Luminance).ToList();
        Assert.True(light.Max() - light.Min() > 0.25f);
        Assert.True(adults.Select(look => look.Hair).Distinct().Count() >= 3);
    }

    [Theory]
    [MemberData(nameof(All))]
    public void The_same_person_always_looks_the_same_and_a_neighbor_wears_blue_or_green(Clothes clothes)
    {
        for (var id = 0; id < 200; id++)
        {
            var own = Looks.Of(clothes, id, id % 2 == 0, 30);
            var neighbor = Looks.Of(clothes, id, id % 2 == 0, 30, Livery.Of(0));
            Assert.Equal(own, Looks.Of(clothes, id, id % 2 == 0, 30));
            Assert.True(neighbor.Cloth.B > neighbor.Cloth.R, $"{id}: {neighbor.Cloth}");
            Assert.False(own.Cloth.B > own.Cloth.R + 0.2f, $"{id}: {own.Cloth}");
            Assert.Equal((own.Figure, own.Wear, own.Skin), (neighbor.Figure, neighbor.Wear, neighbor.Skin));
        }
    }

    // The numbers come from the game before the other peoples. A Roman must not change.
    [Fact]
    public void The_Romans_look_as_before()
    {
        var text = string.Concat(Crowd(Clothes.Roman).Concat(Enumerable.Range(0, 200).Select(id => Looks.Of(Clothes.Roman, id, id % 2 == 0, 30, Livery.Of(0)))).Select(look =>
            $"{look.Figure} {(int)look.Wear} {look.Skin.ToHtml()} {look.Hair.ToHtml()} {look.Cloth.ToHtml()} {look.Trim.ToHtml()} {look.Height * 1000:F0} {look.Width * 1000:F0};"));
        Assert.Equal("B15F0FCABCD51E45", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)))[..16]);
    }

    private static IEnumerable<Look> Crowd(Clothes clothes) =>
        Enumerable.Range(0, 1200).Select(id => Looks.Of(clothes, id, id % 2 == 0, 4 + (id / 2 % 75)));

    private static Wear[] Parts(Wear wear) => [.. Enum.GetValues<Wear>().Where(part => part != Wear.None && wear.HasFlag(part))];

    private static Dictionary<Figure, Wear> OptionsOf(Clothes clothes)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(folder.FullName, "src", "Game", "People", "Models")))
        {
            folder = folder.Parent ?? throw new DirectoryNotFoundException("The models are not above the test.");
        }
        var bytes = File.ReadAllBytes(Path.Combine(folder.FullName, "src", "Game", "People", "Models", $"{Looks.FileOf(clothes)}.glb"));
        using var file = JsonDocument.Parse(bytes.AsMemory(20, BitConverter.ToInt32(bytes, 12)));
        var facts = file.RootElement.GetProperty("nodes").EnumerateArray().First(node => node.TryGetProperty("extras", out var extras) && extras.TryGetProperty("options", out _));
        var options = JsonSerializer.Deserialize<Dictionary<string, string[]>>(facts.GetProperty("extras").GetProperty("options").GetString()!)!;
        return options.ToDictionary(item => Enum.Parse<Figure>(item.Key), item => item.Value.Select(Enum.Parse<Wear>).Aggregate(Wear.None, (all, one) => all | one));
    }
}
