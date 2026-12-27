using System.Runtime.CompilerServices;
using Terra.Play.Words;
using Xunit;

namespace Terra.Play.Tests;

public sealed class CreditTests
{
    private static readonly Texts English = Texts.Load("en");

    private static IEnumerable<CreditLink> Links =>
        Credits.All.SelectMany(credit => credit.License is { } license ? credit.Names.Append(license) : credit.Names);

    [Fact]
    public void Each_credit_says_what_it_is_for()
    {
        var keys = Credits.All.Select(credit => $"credits.for.{credit.Id}")
            .Concat(Credits.Groups.Select(group => $"credits.{group.Id}"))
            .Concat(Credits.Groups.Where(group => group.HasNote).Select(group => $"credits.{group.Id}.note"))
            .Append("credits.licenses");
        Assert.Equal([], keys.Where(key => !English.Has(key)));
    }

    [Fact]
    public void The_person_who_designs_the_game_comes_first() => Assert.Equal("Guillem Poy", Credits.All.First().Names[0].Name);

    // The game gives the address to the system, so it must be a web page and nothing else.
    [Fact]
    public void Each_link_is_a_safe_web_page() =>
        Assert.All(Links, link => Assert.True(Uri.TryCreate(link.Address, UriKind.Absolute, out var page) && page.Scheme == Uri.UriSchemeHttps, link.Address));

    [Fact]
    public void The_document_of_the_credits_has_the_same_links()
    {
        var document = File.ReadAllText(Path.Combine(Here(), "..", "..", "..", "docs", "credits.md"));
        Assert.Equal([], Links.Select(link => $"[{link.Name}]({link.Address})").Where(link => !document.Contains(link, StringComparison.Ordinal)));
    }

    // The path of an installed game has the name of the player, and a stream or a picture would show it.
    [Theory]
    [InlineData("https://godotengine.org/", "https://godotengine.org/")]
    [InlineData("C:/Users/Livia/TerraImperii/versions/1.0.0/LICENSES.txt", "LICENSES.txt")]
    public void The_tip_of_a_link_shows_a_web_page_or_only_the_name_of_a_file(string address, string tip) =>
        Assert.Equal(tip, new CreditLink("Name", address).Tip);

    [Theory]
    [InlineData("C:/Games/versions/1.0.0/TerraImperiiGame.exe", "C:/Games/versions/1.0.0/LICENSES.txt")]
    [InlineData("/home/livia/versions/1.0.0/TerraImperiiGame.x86_64", "/home/livia/versions/1.0.0/LICENSES.txt")]
    [InlineData("/Users/livia/versions/1.0.0/TerraImperiiGame.app/Contents/MacOS/Terra Imperii", "/Users/livia/versions/1.0.0/LICENSES.txt")]
    public void The_licenses_are_beside_the_game_and_never_inside_an_app(string program, string file) =>
        Assert.Equal(file, Credits.LicensesPath(program));

    private static string Here([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;
}
