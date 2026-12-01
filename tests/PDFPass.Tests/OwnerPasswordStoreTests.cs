using System;
using System.Security.Cryptography;
using Microsoft.Win32;
using PDFPass.Preferences;
using Xunit;

namespace PDFPass.Tests;

public sealed class OwnerPasswordStoreTests : IDisposable
{
    private const string ValueName = "owner_password";
    private readonly string _keyName = $"Software\\PDFPass.Tests.{Guid.NewGuid():N}";
    private string RegistryPath => $"HKEY_CURRENT_USER\\{_keyName}";

    [Fact]
    public void Load_MigratesLegacyPasswordInPlace()
    {
        const string password = "  fixture-ž🔑  ";
        Registry.SetValue(RegistryPath, ValueName, password, RegistryValueKind.String);

        Assert.Equal(password, OwnerPasswordStore.Load(RegistryPath));
        using var key = Registry.CurrentUser.OpenSubKey(_keyName);
        Assert.NotNull(key);
        Assert.Equal(RegistryValueKind.Binary, key.GetValueKind(ValueName));
        Assert.Equal(password, OwnerPasswordStore.Load(RegistryPath));
    }

    [Fact]
    public void Save_ReplacesExistingPasswordWithProtectedValue()
    {
        const string password = "fixture-new-密碼";
        OwnerPasswordStore.Save(RegistryPath, "fixture-previous");
        OwnerPasswordStore.Save(RegistryPath, password);

        using var key = Registry.CurrentUser.OpenSubKey(_keyName);
        Assert.NotNull(key);
        Assert.Equal(RegistryValueKind.Binary, key.GetValueKind(ValueName));
        Assert.Equal(password, OwnerPasswordStore.Load(RegistryPath));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Load_GeneratesAndProtectsDefaultWhenPasswordIsMissingOrEmpty(bool exists, bool protectedValue)
    {
        if (protectedValue)
            OwnerPasswordStore.Save(RegistryPath, string.Empty);
        else if (exists)
            Registry.SetValue(RegistryPath, ValueName, string.Empty, RegistryValueKind.String);

        var password = OwnerPasswordStore.Load(RegistryPath);

        Assert.InRange(password.Length, 20, 25);
        using var key = Registry.CurrentUser.OpenSubKey(_keyName);
        Assert.NotNull(key);
        Assert.Equal(RegistryValueKind.Binary, key.GetValueKind(ValueName));
        Assert.Equal(password, OwnerPasswordStore.Load(RegistryPath));
    }

    [Fact]
    public void Load_PreservesUnreadableProtectedValue()
    {
        byte[] unreadable = [1, 2, 3];
        Registry.SetValue(RegistryPath, ValueName, unreadable, RegistryValueKind.Binary);

        Assert.Throws<CryptographicException>(() => OwnerPasswordStore.Load(RegistryPath));
        Assert.Equal(unreadable, Assert.IsType<byte[]>(Registry.GetValue(RegistryPath, ValueName, null)));
    }

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKey(_keyName, throwOnMissingSubKey: false);
    }
}
