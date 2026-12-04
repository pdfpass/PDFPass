using System;
using System.IO;
using PDFPass.Preferences;

namespace PDFPass.Credentials;

/// <summary>Composes the desktop credential store for the current user.</summary>
public static class SecretStores
{
    private const string ServiceId = "com.pdfpass.PDFPass";

    public static ISecretStore ForCurrentUser()
    {
        if (OperatingSystem.IsWindows())
        {
            return new DpapiSecretStore(
                Path.Combine(JsonSettingsStore.CurrentUserDirectory(), "owner-password.bin"));
        }

        var lockPath = Path.Combine(JsonSettingsStore.CurrentUserDirectory(), "owner-password.lock");
        if (OperatingSystem.IsMacOS())
            return new MacKeychainSecretStore(lockPath, ServiceId);
        if (OperatingSystem.IsLinux())
            return new LinuxSecretServiceStore(lockPath, ServiceId);

        throw new PlatformNotSupportedException("No native credential store is available for this platform.");
    }
}
