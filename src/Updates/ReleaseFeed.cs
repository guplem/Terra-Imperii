using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Terra.Updates;

/// <summary>Finds the newest release on GitHub, downloads it and installs it.</summary>
public sealed class ReleaseFeed(string root, string publicKey, string running, HttpMessageHandler? handler = null, string? address = null) : IReleases
{
    // The player waits for a download that stands still, so it ends with an error after this time.
    private static readonly TimeSpan MostSilence = TimeSpan.FromSeconds(30);

    private const string Latest = "https://api.github.com/repos/guplem/Terra-Imperii/releases/latest";

    public static string AssetName => OfSystem(
        windows: "terra-imperii-windows-x64.zip", macos: "terra-imperii-macos-arm64.zip", linux: "terra-imperii-linux-x64.zip");

    public static string LauncherAsset => OfSystem(
        windows: "terra-imperii-launcher-windows-x64.exe",
        macos: "terra-imperii-launcher-macos-arm64",
        linux: "terra-imperii-launcher-linux-x64");

    public static string LauncherProgram => OperatingSystem.IsWindows() ? "TerraImperii.exe" : "TerraImperii";

    /// <summary>The program of the game in the folder of its version.</summary>
    public static string GameProgram => OfSystem(
        windows: "TerraImperiiGame.exe",
        macos: "TerraImperiiGame.app/Contents/MacOS/Terra Imperii",
        linux: "TerraImperiiGame.x86_64");

    private static string OfSystem(string windows, string macos, string linux) =>
        OperatingSystem.IsWindows() ? windows : OperatingSystem.IsMacOS() ? macos : linux;

    /// <summary>The newest version, or null when it is not newer, has no files for this system or cannot start here.</summary>
    public async Task<FoundRelease?> Find(CancellationToken cancel)
    {
        using var client = Client();
        // A test install reads its releases from a local server. The signature is still necessary.
        var feed = address ?? Environment.GetEnvironmentVariable("TERRA_UPDATE_FEED") ?? Latest;
        using var release = JsonDocument.Parse(await client.GetStringAsync(new Uri(feed), cancel));
        var version = release.RootElement.GetProperty("tag_name").GetString()!.TrimStart('v');
        if (GameVersion.Parse(version) <= GameVersion.Parse(running))
        {
            return null;
        }
        var versions = new InstalledVersions(root);
        if (!versions.Needs(version))
        {
            return versions.CanStart(version) ? new(version, true) : null;
        }
        var links = release.RootElement.GetProperty("assets").EnumerateArray().ToDictionary(
            asset => asset.GetProperty("name").GetString()!,
            asset => new Uri(asset.GetProperty("browser_download_url").GetString()!));
        // A release leaves out a system when its build failed. The player there keeps the version that runs, until the next one.
        return links.ContainsKey(AssetName) ? new(version, false) { Links = links } : null;
    }

    public async Task Install(FoundRelease release, Action<long, long> tell, CancellationToken cancel)
    {
        await using var turn = await TakeTurn(cancel);
        var (version, links) = (release.Version, release.Links);
        var versions = new InstalledVersions(root);
        if (!versions.Needs(version))
        {
            // Another copy of the game was faster.
            return;
        }
        using var client = Client();
        var repair = Directory.Exists(versions.FolderOf(version));
        var checksums = await client.GetStringAsync(links["SHA256SUMS"], cancel);
        var signature = await client.GetStringAsync(links["SHA256SUMS.sig"], cancel);
        var installer = new ReleaseInstaller(root, publicKey);
        await using (var zip = await Download(client, links[AssetName], version, tell, cancel))
        {
            installer.Install(version, AssetName, checksums, signature, zip);
        }
        if (repair)
        {
            versions.MarkRepaired(version);
        }
        if (!LauncherIsCurrent(checksums))
        {
            await using var file = new MemoryStream(await client.GetByteArrayAsync(links[LauncherAsset], cancel));
            installer.InstallLauncher(version, LauncherAsset, LauncherProgram, checksums, signature, file);
        }
    }

    private HttpClient Client()
    {
        var client = handler is null ? new HttpClient() : new HttpClient(handler, disposeHandler: false);
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("TerraImperii", running));
        client.Timeout = TimeSpan.FromMinutes(5);
        return client;
    }

    // Two copies of the game can run at the same time. Only one of them updates, and the other one waits for it.
    private async Task<FileStream> TakeTurn(CancellationToken cancel)
    {
        var path = Path.Combine(root, ".update-lock");
        while (true)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            }
            catch (IOException) when (File.Exists(path))
            {
                await Task.Delay(TimeSpan.FromSeconds(0.5), cancel);
            }
        }
    }

    private bool LauncherIsCurrent(string checksums)
    {
        var program = Path.Combine(root, LauncherProgram);
        if (!File.Exists(program))
        {
            return false;
        }
        using var file = File.OpenRead(program);
        return ReleaseInstaller.HasHash(checksums, LauncherAsset, file);
    }

    // A stopped download stays on the disk and continues later, for players with a slow connection.
    // The file goes away when it is closed after a full download, good or bad.
    private async Task<FileStream> Download(HttpClient client, Uri link, string version, Action<long, long> tell, CancellationToken cancel)
    {
        var path = Path.Combine(root, $"download-{version}.tmp");
        foreach (var other in Directory.GetFiles(root, "download-*.tmp").Where(file => file != path))
        {
            Files.TryDelete(other);
        }
        var done = File.Exists(path) ? new FileInfo(path).Length : 0;
        using var request = new HttpRequestMessage(HttpMethod.Get, link);
        request.Headers.Range = done > 0 ? new RangeHeaderValue(done, null) : null;
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel);
        // The file is complete already when the server has nothing after its end.
        if (response.StatusCode != HttpStatusCode.RequestedRangeNotSatisfiable)
        {
            response.EnsureSuccessStatusCode();
            var goesOn = response.StatusCode == HttpStatusCode.PartialContent;
            await using var file = new FileStream(path, goesOn ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None);
            await using var body = await response.Content.ReadAsStreamAsync(cancel);
            await Copy(body, file, goesOn ? done : 0, response.Content.Headers.ContentLength, tell, cancel);
        }
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.DeleteOnClose);
    }

    private static async Task Copy(Stream from, Stream to, long done, long? rest, Action<long, long> tell, CancellationToken cancel)
    {
        // Without the length, the player sees only that something comes.
        var whole = rest is { } length ? done + length : 0;
        var part = new byte[1 << 17];
        tell(done, whole);
        while (true)
        {
            using var silence = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            silence.CancelAfter(MostSilence);
            int read;
            try
            {
                read = await from.ReadAsync(part, silence.Token);
            }
            catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
            {
                throw new IOException("The download stands still.");
            }
            if (read == 0)
            {
                return;
            }
            await to.WriteAsync(part.AsMemory(0, read), cancel);
            done += read;
            tell(done, whole);
        }
    }
}
