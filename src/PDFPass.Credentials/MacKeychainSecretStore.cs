using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace PDFPass.Credentials;

[SupportedOSPlatform("macos")]
internal sealed class MacKeychainSecretStore(string lockPath, string service, string? keychainPath = null)
    : UnixSecretStore(lockPath)
{
    private const string SecurityFramework = "/System/Library/Frameworks/Security.framework/Security";
    private const string CoreFoundationFramework = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const int ItemNotFound = -25300;
    private const uint KeychainUnlocked = 1;
    private static readonly byte[] Account = Encoding.UTF8.GetBytes("owner-password");
    private static readonly object InteractionLock = new();
    private readonly byte[] _service = Encoding.UTF8.GetBytes(service);

    protected override string? ReadPassword() => WithKeychain(ReadPassword);

    protected override string UpdatePassword(Func<string?, string> update) => WithKeychain(keychain =>
    {
        var current = ReadPassword(keychain);
        var password = update(current);
        if (password != current)
            WritePassword(keychain, password);

        return password;
    });

    private string? ReadPassword(IntPtr keychain)
    {
        var status = FindPassword(keychain, (uint)_service.Length, _service, (uint)Account.Length, Account,
            out var length, out var data, IntPtr.Zero);
        try
        {
            if (status == ItemNotFound)
                return null;

            CheckStatus(status);
            var plaintext = new byte[checked((int)length)];
            try
            {
                if (plaintext.Length > 0)
                    Marshal.Copy(data, plaintext, 0, plaintext.Length);
                return Encoding.UTF8.GetString(plaintext);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }
        finally
        {
            if (data != IntPtr.Zero)
                SecKeychainItemFreeContent(IntPtr.Zero, data);
        }
    }

    private void WritePassword(IntPtr keychain, string password)
    {
        var length = Encoding.UTF8.GetByteCount(password);
        // A null native data pointer means "leave the value unchanged", even for length zero.
        var plaintext = new byte[Math.Max(length, 1)];
        try
        {
            Encoding.UTF8.GetBytes(password.AsSpan(), plaintext.AsSpan());
            var status = FindItem(keychain, (uint)_service.Length, _service, (uint)Account.Length, Account,
                IntPtr.Zero, IntPtr.Zero, out var item);
            try
            {
                if (status == ItemNotFound)
                {
                    CheckStatus(SecKeychainAddGenericPassword(keychain, (uint)_service.Length, _service,
                        (uint)Account.Length, Account, (uint)length, plaintext, IntPtr.Zero));
                }
                else
                {
                    CheckStatus(status);
                    CheckStatus(SecKeychainItemModifyAttributesAndData(item, IntPtr.Zero, (uint)length, plaintext));
                }
            }
            finally
            {
                if (item != IntPtr.Zero)
                    CFRelease(item);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    private T WithKeychain<T>(Func<IntPtr, T> operation)
    {
        // The file-based keychain may present an ACL prompt even with per-query no-UI flags.
        // Restore the previous Security.framework process setting after the synchronous call.
        lock (InteractionLock)
        {
            CheckStatus(SecKeychainGetUserInteractionAllowed(out var previous));
            CheckStatus(SecKeychainSetUserInteractionAllowed(0));
            try
            {
                var status = keychainPath is null
                    ? SecKeychainCopyDefault(out var keychain)
                    : SecKeychainOpen(keychainPath, out keychain);
                try
                {
                    CheckStatus(status);
                    CheckStatus(SecKeychainGetStatus(keychain, out var keychainStatus));
                    if ((keychainStatus & KeychainUnlocked) == 0)
                        throw new IOException("The macOS Keychain is locked.");

                    return operation(keychain);
                }
                finally
                {
                    if (keychain != IntPtr.Zero)
                        CFRelease(keychain);
                }
            }
            finally
            {
                CheckStatus(SecKeychainSetUserInteractionAllowed(previous));
            }
        }
    }

    private static void CheckStatus(int status)
    {
        if (status != 0)
            throw new IOException($"The macOS Keychain operation failed (OSStatus {status}).");
    }

    [DllImport(SecurityFramework)]
    private static extern int SecKeychainGetUserInteractionAllowed(out byte state);

    [DllImport(SecurityFramework)]
    private static extern int SecKeychainSetUserInteractionAllowed(byte state);

    [DllImport(SecurityFramework)]
    private static extern int SecKeychainCopyDefault(out IntPtr keychain);

    [DllImport(SecurityFramework)]
    private static extern int SecKeychainOpen([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out IntPtr keychain);

    [DllImport(SecurityFramework)]
    private static extern int SecKeychainGetStatus(IntPtr keychain, out uint status);

    [DllImport(SecurityFramework, EntryPoint = "SecKeychainFindGenericPassword")]
    private static extern int FindPassword(IntPtr keychain, uint serviceLength, byte[] service, uint accountLength,
        byte[] account, out uint passwordLength, out IntPtr password, IntPtr item);

    [DllImport(SecurityFramework, EntryPoint = "SecKeychainFindGenericPassword")]
    private static extern int FindItem(IntPtr keychain, uint serviceLength, byte[] service, uint accountLength,
        byte[] account, IntPtr passwordLength, IntPtr password, out IntPtr item);

    [DllImport(SecurityFramework)]
    private static extern int SecKeychainAddGenericPassword(IntPtr keychain, uint serviceLength, byte[] service,
        uint accountLength, byte[] account, uint passwordLength, byte[] password, IntPtr item);

    [DllImport(SecurityFramework)]
    private static extern int SecKeychainItemModifyAttributesAndData(IntPtr item, IntPtr attributes,
        uint passwordLength, byte[] password);

    [DllImport(SecurityFramework)]
    private static extern int SecKeychainItemFreeContent(IntPtr attributes, IntPtr data);

    [DllImport(CoreFoundationFramework)]
    private static extern void CFRelease(IntPtr reference);
}
