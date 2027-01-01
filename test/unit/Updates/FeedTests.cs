using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Terra.Updates;
using Xunit;

namespace Terra.Updates.Tests;

public sealed class FeedTests : IDisposable
{
    private static readonly byte[] Launcher = Encoding.UTF8.GetBytes("new launcher");
    private readonly string _root = Directory.CreateTempSubdirectory("terra-feed-").FullName;
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly FakeServer _server = new();

    public void Dispose()
    {
        _key.Dispose();
        _server.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private sealed class FakeServer : HttpMessageHandler
    {
        public Dictionary<string, byte[]> Files { get; } = [];

        public List<string> Asked { get; } = [];

        public Dictionary<string, int> Sent { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            Asked.Add(path);
            if (!Files.TryGetValue(path, out var body))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            }
            var from = (int)(request.Headers.Range?.Ranges.Single().From ?? 0);
            Sent[path] = body.Length - from;
            var status = from > 0 ? HttpStatusCode.PartialContent : HttpStatusCode.OK;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new ByteArrayContent(body[from..]) });
        }
    }

    private readonly List<(long Done, long Whole)> _told = [];

    private ReleaseFeed Feed(string running) =>
        new(_root, Convert.ToBase64String(_key.ExportSubjectPublicKeyInfo()), running, _server, "https://feed.test/latest");

    /// <summary>The version that it installed, or null when there was nothing to do.</summary>
    private async Task<string?> Install(string running)
    {
        var feed = Feed(running);
        if (await feed.Find(TestContext.Current.CancellationToken) is not { IsInstalled: false } found)
        {
            return null;
        }
        await feed.Install(found, (done, whole) => _told.Add((done, whole)), TestContext.Current.CancellationToken);
        return found.Version;
    }

    private void Publish(string version)
    {
        var zip = UpdatesTests.Zip();
        var sums = $"# version {version}\n{Convert.ToHexStringLower(SHA256.HashData(zip))}  {ReleaseFeed.AssetName}\n"
            + $"{Convert.ToHexStringLower(SHA256.HashData(Launcher))}  {ReleaseFeed.LauncherAsset}\n";
        var signature = Convert.ToBase64String(
            _key.SignData(Encoding.UTF8.GetBytes(sums), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence));
        _server.Files["/zip"] = zip;
        _server.Files["/launcher"] = Launcher;
        _server.Files["/sums"] = Encoding.UTF8.GetBytes(sums);
        _server.Files["/sig"] = Encoding.UTF8.GetBytes(signature);
        object Asset(string name, string path) => new { name, browser_download_url = $"https://feed.test{path}" };
        _server.Files["/latest"] = JsonSerializer.SerializeToUtf8Bytes(new
        {
            tag_name = $"v{version}",
            assets = new[] { Asset(ReleaseFeed.LauncherAsset, "/launcher"), Asset(ReleaseFeed.AssetName, "/zip"), Asset("SHA256SUMS", "/sums"), Asset("SHA256SUMS.sig", "/sig") },
        });
    }

    [Fact]
    public async Task A_newer_release_is_installed()
    {
        Publish("0.2.0");
        Assert.Equal("0.2.0", await Install("0.1.0"));
        Assert.True(File.Exists(Path.Combine(_root, "versions", "0.2.0", "game.txt")));
        Assert.Empty(Directory.GetFiles(_root, "*.tmp"));
        Assert.Equal("new launcher", File.ReadAllText(Path.Combine(_root, ReleaseFeed.LauncherProgram)));
    }

    [Theory]
    [InlineData("0.2.0")]
    [InlineData("0.3.0")]
    public async Task The_game_downloads_nothing_when_it_is_new_enough(string running)
    {
        Publish("0.2.0");
        Assert.Null(await Install(running));
        Assert.Equal(["/latest"], _server.Asked);
    }

    [Fact]
    public async Task A_release_with_no_files_for_this_system_changes_nothing()
    {
        Publish("0.2.0");
        _server.Files["/latest"] = Encoding.UTF8.GetBytes(
            Encoding.UTF8.GetString(_server.Files["/latest"]).Replace(ReleaseFeed.AssetName, "terra-imperii-other.zip", StringComparison.Ordinal));
        Assert.Null(await Install("0.1.0"));
        Assert.Equal(["/latest"], _server.Asked);
        Assert.False(Directory.Exists(Path.Combine(_root, "versions", "0.2.0")));
    }

    [Fact]
    public async Task An_update_that_waits_for_the_next_start_is_not_downloaded_again()
    {
        Publish("0.2.0");
        await Install("0.1.0");
        _server.Asked.Clear();
        Assert.Null(await Install("0.1.0"));
        Assert.Equal(["/latest"], _server.Asked);
    }

    [Fact]
    public async Task A_stopped_download_continues_where_it_ended()
    {
        Publish("0.2.0");
        var zip = _server.Files["/zip"];
        File.WriteAllBytes(Path.Combine(_root, "download-0.2.0.tmp"), zip[..^5]);
        Assert.Equal("0.2.0", await Install("0.1.0"));
        Assert.Equal(5, _server.Sent["/zip"]);
    }

    [Fact]
    public async Task A_damaged_download_starts_from_zero_the_next_time()
    {
        Publish("0.2.0");
        File.WriteAllBytes(Path.Combine(_root, "download-0.2.0.tmp"), [1, 2, 3]);
        await Assert.ThrowsAsync<InvalidDataException>(() => Install("0.1.0"));
        Assert.Equal("0.2.0", await Install("0.1.0"));
    }

    [Fact]
    public async Task Only_one_running_copy_updates_at_a_time()
    {
        Publish("0.2.0");
        var other = new FileStream(Path.Combine(_root, ".update-lock"), FileMode.Create, FileAccess.Write, FileShare.None);
        var install = Install("0.1.0");
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Equal(["/latest"], _server.Asked);
        await other.DisposeAsync();
        Assert.Equal("0.2.0", await install);
    }

    [Fact]
    public async Task A_version_that_cannot_start_is_downloaded_again_one_time()
    {
        Directory.CreateDirectory(Path.Combine(_root, "versions", "0.1.0"));
        Publish("0.2.0");
        var versions = new InstalledVersions(_root);
        async Task<string?> CrashTwiceThenUpdate()
        {
            versions.PickForStart();
            versions.PickForStart();
            return await Install("0.1.0");
        }
        await Install("0.1.0");
        Assert.Equal("0.2.0", await CrashTwiceThenUpdate());
        Assert.Null(await CrashTwiceThenUpdate());

        // A restart would open the old version again, so nobody may offer it.
        Assert.Null(await Feed("0.1.0").Find(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_version_that_waits_for_a_restart_is_found_as_installed()
    {
        Publish("0.2.0");
        await Install("0.1.0");
        var found = await Feed("0.1.0").Find(TestContext.Current.CancellationToken);
        Assert.Equal(("0.2.0", true), (found!.Version, found.IsInstalled));
    }

    [Fact]
    public async Task The_download_tells_how_far_it_is_also_when_it_continues()
    {
        Publish("0.2.0");
        var zip = _server.Files["/zip"];
        File.WriteAllBytes(Path.Combine(_root, "download-0.2.0.tmp"), zip[..^5]);
        await Install("0.1.0");
        Assert.Equal((zip.Length - 5, zip.Length), _told[0]);
        Assert.Equal((zip.Length, zip.Length), _told[^1]);
    }
}
