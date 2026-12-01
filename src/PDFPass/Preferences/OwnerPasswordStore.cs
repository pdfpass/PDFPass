using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using PDFPass.Pdf;

namespace PDFPass.Preferences;

internal static class OwnerPasswordStore
{
    private const string ValueName = "owner_password";

    internal static string Load(string registryPath) => Access(registryPath, null);

    internal static void Save(string registryPath, string password) => Access(registryPath, password);

    private static string Access(string registryPath, string? passwordToSave)
    {
        // Hold the same lock for migration and saves so a second instance cannot
        // replace a newly saved password with the legacy value it just read.
        using var identity = WindowsIdentity.GetCurrent();
        using var mutex = new Mutex(false, $"Global\\PDFPass.OwnerPassword.{identity.User!.Value}");
        try
        {
            mutex.WaitOne();
        }
        catch (AbandonedMutexException)
        {
            // The lock is now held. The registry value was either replaced in full or left intact.
        }

        try
        {
            if (passwordToSave is not null)
            {
                WriteProtected(registryPath, passwordToSave);
                return passwordToSave;
            }

            var stored = Registry.GetValue(registryPath, ValueName, null);
            if (stored is byte[] protectedPassword)
            {
                var password = Unprotect(protectedPassword);
                if (password.Length != 0)
                    return password;
            }

            var ownerPassword = stored is string { Length: > 0 } legacyPassword
                ? legacyPassword
                : PdfUtils.GenerateRandomPassword(20, 25);
            WriteProtected(registryPath, ownerPassword);
            return ownerPassword;
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }

    private static string Unprotect(byte[] password)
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

    private static void WriteProtected(string registryPath, string password)
    {
        var plaintext = Encoding.UTF8.GetBytes(password);
        try
        {
            var protectedPassword = ProtectedData.Protect(plaintext, null, DataProtectionScope.CurrentUser);
            Registry.SetValue(registryPath, ValueName, protectedPassword, RegistryValueKind.Binary);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }
}
