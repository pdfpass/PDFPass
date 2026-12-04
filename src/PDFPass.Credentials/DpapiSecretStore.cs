using System;
using System.IO;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace PDFPass.Preferences;

[SupportedOSPlatform("windows")]
internal sealed class DpapiSecretStore(string path) : ISecretStore
{
    private readonly string _path = Path.GetFullPath(path);

    public string? ReadOwnerPassword()
    {
        try
        {
            using var stream = File.Open(_path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return Unprotect(buffer.ToArray());
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }

    public string UpdateOwnerPassword(Func<string?, string> update)
    {
        using var writeLock = SettingsFile.AcquireLock(_path);
        var current = ReadOwnerPassword();
        var password = update(current);
        if (password == current)
            return password;

        var plaintext = Encoding.UTF8.GetBytes(password);
        try
        {
            var protectedPassword = ProtectedData.Protect(plaintext, null, DataProtectionScope.CurrentUser);
            SettingsFile.Replace(_path, stream => stream.Write(protectedPassword));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }

        return password;
    }

    internal static string Unprotect(byte[] password)
    {
        var plaintext = ProtectedData.Unprotect(password, null, DataProtectionScope.CurrentUser);
        try
        {
            return Encoding.UTF8.GetString(plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }
}
