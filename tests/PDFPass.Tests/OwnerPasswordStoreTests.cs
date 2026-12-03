using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;
using PDFPass.Preferences;
using Xunit;

namespace PDFPass.Tests;

public sealed class OwnerPasswordStoreTests : IDisposable
{
    private const string ValueName = "owner_password";
    private readonly string _keyName = $"PDFPass.Tests.{Guid.NewGuid():N}";
    private readonly string _directory = Directory.CreateTempSubdirectory("pdfpass-windows-settings-").FullName;
    private string SubKey => $"Software\\{_keyName}";
    private string RegistryPath => $"HKEY_CURRENT_USER\\{SubKey}";
    private string SettingsPath => Path.Combine(_directory, "settings.json");
    private string PasswordPath => Path.Combine(_directory, "owner-password.bin");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MigrationPreservesRegistryValuesAndProtectsPasswordInSeparateFile(bool protectedLegacyValue)
    {
        const string password = "  fixture-ž🔑  ";
        var legacyBytes = protectedLegacyValue
            ? ProtectedData.Protect(Encoding.UTF8.GetBytes(password), null, DataProtectionScope.CurrentUser)
            : null;
        Registry.SetValue(RegistryPath, ValueName, (object?)legacyBytes ?? password,
            protectedLegacyValue ? RegistryValueKind.Binary : RegistryValueKind.String);
        Registry.SetValue(RegistryPath, "encryption_type", 2, RegistryValueKind.DWord);
        Registry.SetValue(RegistryPath, "encrypt_metadata", 1, RegistryValueKind.DWord);
        Registry.SetValue(RegistryPath, "SHOW_FOLDER_AFTER", 1, RegistryValueKind.DWord);
        Registry.SetValue(RegistryPath, "language", "cs-CZ", RegistryValueKind.String);

        var legacy = new LegacyRegistrySettings(keyName: _keyName);
        var settings = new JsonSettingsStore(SettingsPath);
        var secrets = new DpapiSecretStore(PasswordPath);
        Assert.True(SettingsMigration.TryRun(settings, secrets, legacy.ReadPreferences, legacy.ReadOwnerPassword));

        var preferences = settings.ReadPreferences();
        Assert.Equal(LockAlgorithm.AES_128, preferences.lock_algorithm);
        Assert.True(preferences.lock_metadata);
        Assert.True(preferences.show_folder_after);
        Assert.Equal("cs-CZ", preferences.language);
        Assert.Equal(password, secrets.ReadOwnerPassword());
        var protectedPassword = File.ReadAllBytes(PasswordPath);
        Assert.Equal(password, Encoding.UTF8.GetString(
            ProtectedData.Unprotect(protectedPassword, null, DataProtectionScope.CurrentUser)));
        Assert.DoesNotContain("\"owner_password\"", File.ReadAllText(SettingsPath));
        Assert.DoesNotContain(password, File.ReadAllText(SettingsPath));

        using var key = Registry.CurrentUser.OpenSubKey(SubKey);
        Assert.NotNull(key);
        if (protectedLegacyValue)
            Assert.Equal(legacyBytes, Assert.IsType<byte[]>(key.GetValue(ValueName)));
        else
            Assert.Equal(password, key.GetValue(ValueName));
        Assert.Equal(RegistryValueKind.DWord, key.GetValueKind("encryption_type"));
        Assert.Equal(RegistryValueKind.String, key.GetValueKind("language"));
        Assert.Equal(2, key.GetValue("encryption_type"));
        Assert.Equal("cs-CZ", key.GetValue("language"));

        Assert.True(SettingsMigration.TryRun(settings, secrets,
            () => throw new InvalidOperationException(), () => throw new InvalidOperationException()));
    }

    [Fact]
    public void FreshProfileCreatesProtectedDefaultWithoutCreatingLegacyKey()
    {
        var legacy = new LegacyRegistrySettings(keyName: _keyName);
        var settings = new JsonSettingsStore(SettingsPath);
        var secrets = new DpapiSecretStore(PasswordPath);
        Assert.True(SettingsMigration.TryRun(settings, secrets, legacy.ReadPreferences, legacy.ReadOwnerPassword));

        var state = new SettingsState();
        Assert.True(state.TryLoadOwnerPassword(secrets));
        Assert.InRange(state.owner_password.Length, 20, 25);
        Assert.Equal(state.owner_password, new DpapiSecretStore(PasswordPath).ReadOwnerPassword());
        using var key = Registry.CurrentUser.OpenSubKey(SubKey);
        Assert.Null(key);
    }

    [Fact]
    public void InvalidLegacyDpapiValueLeavesMigrationPendingAndPreservesLegacyValue()
    {
        byte[] unreadable = [1, 2, 3];
        Registry.SetValue(RegistryPath, ValueName, unreadable, RegistryValueKind.Binary);
        Registry.SetValue(RegistryPath, "language", "fi-FI", RegistryValueKind.String);

        var legacy = new LegacyRegistrySettings(keyName: _keyName);
        var settings = new JsonSettingsStore(SettingsPath);
        var secrets = new DpapiSecretStore(PasswordPath);
        Assert.False(SettingsMigration.TryRun(settings, secrets, legacy.ReadPreferences, legacy.ReadOwnerPassword));

        Assert.Equal("fi-FI", settings.ReadPreferences().language);
        Assert.Null(secrets.ReadOwnerPassword());
        Assert.False(File.Exists(SettingsPath + ".migrated"));
        Assert.Equal(unreadable, Assert.IsType<byte[]>(Registry.GetValue(RegistryPath, ValueName, null)));
    }

    [Fact]
    public async Task DefaultPasswordInitializationIsAtomicAndCanBeUpdated()
    {
        var firstStore = new DpapiSecretStore(PasswordPath);
        var secondStore = new DpapiSecretStore(PasswordPath);
        var first = new SettingsState();
        var second = new SettingsState();
        await Task.WhenAll(
            Task.Run(() => Assert.True(first.TryLoadOwnerPassword(firstStore))),
            Task.Run(() => Assert.True(second.TryLoadOwnerPassword(secondStore))));

        Assert.Equal(first.owner_password, second.owner_password);
        Assert.InRange(first.owner_password.Length, 20, 25);
        Assert.True(second.TrySaveOwnerPassword(secondStore, "fixture-new-密碼"));
        Assert.Equal("fixture-new-密碼", firstStore.ReadOwnerPassword());
    }

    [Fact]
    public void InvalidDpapiFileIsPreservedWhenStorageIsUnavailable()
    {
        byte[] invalid = [1, 2, 3];
        File.WriteAllBytes(PasswordPath, invalid);
        var secrets = new DpapiSecretStore(PasswordPath);
        var state = new SettingsState();

        Assert.False(state.TryLoadOwnerPassword(secrets));
        Assert.False(state.TrySaveOwnerPassword(secrets, "fixture-new"));
        Assert.Empty(state.owner_password);
        Assert.Equal(invalid, File.ReadAllBytes(PasswordPath));
    }

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKey(SubKey, throwOnMissingSubKey: false);
        Directory.Delete(_directory, recursive: true);
    }
}
