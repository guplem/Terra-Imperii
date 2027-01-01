using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace Terra.Updates;

/// <summary>
/// Checks a downloaded release and puts it in its own version folder. The signature covers
/// SHA256SUMS. That file names the version and the hash of each file.
/// </summary>
public sealed class ReleaseInstaller(string root, string publicKey)
{
    public void Install(string version, string asset, string checksums, string signature, Stream zip)
    {
        VerifySignature(version, checksums, signature);
        VerifyHash(asset, checksums, zip);
        var target = new InstalledVersions(root).FolderOf(version);
        var work = $"{target}.{Guid.NewGuid():N}.tmp";
        Directory.CreateDirectory(work);
        try
        {
            // ExtractToDirectory refuses a file that would land outside the folder.
            ZipFile.ExtractToDirectory(zip, work);
            if (Directory.Exists(target))
            {
                var damaged = $"{target}.{Guid.NewGuid():N}.old.tmp";
                Files.MoveFolder(target, damaged);
                Files.TryDelete(damaged);
            }
            Files.MoveFolder(work, target);
        }
        finally
        {
            Files.TryDelete(work);
        }
    }

    /// <summary>Puts a new launcher in place. The file name can be in use, so the old file moves away first.</summary>
    public void InstallLauncher(string version, string asset, string program, string checksums, string signature, Stream file)
    {
        VerifySignature(version, checksums, signature);
        VerifyHash(asset, checksums, file);
        var target = Path.Combine(root, program);
        var fresh = $"{target}.new.tmp";
        using (var output = File.Create(fresh))
        {
            file.CopyTo(output);
        }
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(fresh, (UnixFileMode)0b111_101_101);
        }
        var old = $"{target}.old.tmp";
        if (File.Exists(target))
        {
            File.Move(target, old, overwrite: true);
        }
        try
        {
            File.Move(fresh, target);
        }
        catch (Exception error) when (File.Exists(old) && (error is IOException or UnauthorizedAccessException))
        {
            // Without a launcher, the shortcut of the player opens nothing.
            File.Move(old, target, overwrite: true);
            throw;
        }
        Files.TryDelete(old);
    }

    public static bool HasHash(string checksums, string asset, Stream file)
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(file));
        return checksums.Split('\n').Contains($"{hash}  {asset}");
    }

    private void VerifySignature(string version, string checksums, string signature)
    {
        using var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
        var signed = key.VerifyData(
            Encoding.UTF8.GetBytes(checksums),
            Convert.FromBase64String(signature.Trim()),
            HashAlgorithmName.SHA256,
            DSASignatureFormat.Rfc3279DerSequence);
        if (!signed)
        {
            throw new InvalidDataException("The signature of the release is wrong.");
        }
        // The release name on GitHub is not signed. This line is.
        if (checksums.Split('\n')[0] != $"# version {version}")
        {
            throw new InvalidDataException($"The signed files are not version {version}.");
        }
    }

    private static void VerifyHash(string asset, string checksums, Stream file)
    {
        file.Position = 0;
        if (!HasHash(checksums, asset, file))
        {
            throw new InvalidDataException($"{asset} does not match its signed hash.");
        }
        file.Position = 0;
    }
}
