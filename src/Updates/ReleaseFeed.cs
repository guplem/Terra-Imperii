using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Terra.Updates;

/// <summary>Finds the newest release on GitHub, downloads it and installs it.</summary>
public sealed class ReleaseFeed(string root, string publicKey, HttpMessageHandler? handler = null, string? address = null)
{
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

    /// <summary>The version that it installed, or null when there is nothing to do.</summary>
    public async Task<string?> InstallNewest(string running, CancellationToken cancel)
    {
        using var turn = TakeTurn();
        if (turn is null)
        {
            return null;
        }
        using var client = handler is null ? new HttpClient() : new HttpClient(handler, disposeHandler: false);
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("TerraImperii", running));
        client.Timeout = TimeSpan.FromMinutes(5);
        // A test install reads its releases from a local server. The signature is still necessary.
        var feed = address ?? Environment.GetEnvironmentVariable("TERRA_UPDATE_FEED") ?? Latest;
        using var release = JsonDocument.Parse(await client.GetStringAsync(new Uri(feed), cancel));
        var version = release.RootElement.GetProperty("tag_name").GetString()!.TrimStart('v');
        var versions = new InstalledVersions(root);
        if (GameVersion.Parse(version) <= GameVersion.Parse(running) || !versions.Needs(version))
        {
            return null;
        }
        var repair = Directory.Exists(versions.FolderOf(version));
        var links = release.RootElement.GetProperty("assets").EnumerateArray().ToDictionary(
            asset => asset.GetProperty("name").GetString()!,
            asset => new Uri(asset.GetProperty("browser_download_url").GetString()!));
        // A release leaves out a system when its build failed. The player there keeps the version that runs, until the next one.
        if (!links.TryGetValue(AssetName, out var game) || !links.TryGetValue(LauncherAsset, out var launcher))
        {
            return null;
        }
        var checksums = await client.GetStringAsync(links["SHA256SUMS"], cancel);
        var signature = await client.GetStringAsync(links["SHA256SUMS.sig"], cancel);
        var installer = new ReleaseInstaller(root, publicKey);
        await using (var zip = await Download(client, game, version, cancel))
        {
            installer.Install(version, AssetName, checksums, signature, zip);
        }
        if (repair)
        {
            versions.MarkRepaired(version);
        }
        if (!LauncherIsCurrent(checksums))
        {
            await using var file = new MemoryStream(await client.GetByteArrayAsync(launcher, cancel));
            installer.InstallLauncher(version, LauncherAsset, LauncherProgram, checksums, signature, file);
        }
        return version;
    }

    // Two copies of the game can run at the same time. Only one of them updates.
    private FileStream? TakeTurn()
    {
        try
        {
            return new FileStream(
                Path.Combine(root, ".update-lock"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
        }
        catch (IOException)
        {
            return null;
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
    private async Task<FileStream> Download(HttpClient client, Uri link, string version, CancellationToken cancel)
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
            var mode = response.StatusCode == HttpStatusCode.PartialContent ? FileMode.Append : FileMode.Create;
            await using var file = new FileStream(path, mode, FileAccess.Write, FileShare.None);
            await using var body = await response.Content.ReadAsStreamAsync(cancel);
            await body.CopyToAsync(file, cancel);
        }
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.DeleteOnClose);
    }
}
