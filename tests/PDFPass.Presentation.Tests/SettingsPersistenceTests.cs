using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using PDFPass.Preferences;
using Xunit;

namespace PDFPass.Presentation.Tests;

public sealed class SettingsPersistenceTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("pdfpass-settings-").FullName;
    private string SettingsPath => Path.Combine(_directory, "settings.json");

    [Fact]
    public void MissingFileKeepsDefaultsAndDoesNotCreateStorageOnRead()
    {
        var store = new JsonSettingsStore(SettingsPath);
        var state = new SettingsState { lock_algorithm = LockAlgorithm.AES_128, language = "en" };

        state.Load(store);

        Assert.Equal(new SettingsPreferences(), store.ReadPreferences());
        Assert.Equal(LockAlgorithm.AES_256, state.lock_algorithm);
        Assert.Equal("sk-SK", state.language);
        Assert.True(state.always_default_owner_password);
        Assert.Empty(state.owner_password);
        Assert.False(File.Exists(SettingsPath));
    }

    [Theory]
    [InlineData(1, LockAlgorithm.RC4_128)]
    [InlineData(2, LockAlgorithm.AES_128)]
    [InlineData(3, LockAlgorithm.AES_256)]
    public void SchemaVersionOnePreservesNumericLockAlgorithm(int persistedValue, LockAlgorithm expected)
    {
        File.WriteAllText(SettingsPath,
            $$"""
            {
                "schema_version": 1,
                "preferences": { "encryption_type": {{persistedValue}}, "encrypt_metadata": true }
            }
            """);
        var store = new JsonSettingsStore(SettingsPath);
        var state = new SettingsState();

        state.Load(store);
        Assert.Equal(expected, state.lock_algorithm);
        Assert.True(state.lock_metadata);

        state.allow_copying = true;
        state.Save(store);

        using var saved = JsonDocument.Parse(File.ReadAllText(SettingsPath));
        Assert.Equal(1, saved.RootElement.GetProperty("schema_version").GetInt32());
        var preferences = saved.RootElement.GetProperty("preferences");
        Assert.True(preferences.GetProperty("allow_copying").GetBoolean());
        Assert.Equal(persistedValue, preferences.GetProperty("encryption_type").GetInt32());
        Assert.True(preferences.GetProperty("encrypt_metadata").GetBoolean());
    }

    [Fact]
    public void PreferencesRoundTripWithoutSerializingCredentials()
    {
        var store = new JsonSettingsStore(SettingsPath);
        var state = new SettingsState
        {
            run_after = true,
            run_after_file = "sample tool",
            run_after_arguments = "--sample",
            password_confirm = true,
            close_after = true,
            show_folder_after = true,
            open_after = true,
            confirmation_dialog_after = true,
            lock_algorithm = LockAlgorithm.RC4_128,
            lock_metadata = true,
            allow_printing = true,
            allow_degraded_printing = true,
            allow_modifying = true,
            allow_modifying_annotations = true,
            allow_copying = true,
            allow_form_fill = true,
            allow_assembly = true,
            allow_screenreaders = true,
            always_default_owner_password = false,
            owner_password = "owner-secret-fixture"
        };
        state.SaveLanguage(store, "cs-CZ");
        state.Save(store);
        store.Write("owner_password", state.owner_password);

        var text = File.ReadAllText(SettingsPath);
        using var json = JsonDocument.Parse(text);
        Assert.Equal(1, json.RootElement.GetProperty("schema_version").GetInt32());
        var document = json.RootElement.GetProperty("preferences");
        foreach (var preference in document.EnumerateObject())
        {
            if (preference.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                Assert.Equal(preference.Name != "always_default_owner_password", preference.Value.GetBoolean());
        }
        Assert.Equal(20, document.EnumerateObject().Count());
        Assert.DoesNotContain("\"owner_password\"", text);
        Assert.DoesNotContain(state.owner_password, text);
        Assert.DoesNotContain(state.owner_password, JsonSerializer.Serialize(state));

        var reloaded = new SettingsState();
        reloaded.Load(new JsonSettingsStore(SettingsPath));
        Assert.Equal(state.run_after_file, reloaded.run_after_file);
        Assert.Equal(state.run_after_arguments, reloaded.run_after_arguments);
        Assert.Equal(state.lock_algorithm, reloaded.lock_algorithm);
        Assert.Equal(state.language, reloaded.language);
        Assert.Empty(reloaded.owner_password);
    }

    [Fact]
    public void CorruptJsonUsesDefaultsAndExplicitSaveRepairsIt()
    {
        File.WriteAllText(SettingsPath, "{ broken");
        var store = new JsonSettingsStore(SettingsPath);
        var state = new SettingsState();

        state.Load(store);
        Assert.Equal("sk-SK", state.language);
        Assert.Equal("{ broken", File.ReadAllText(SettingsPath));

        state.SaveLanguage(store, "fi-FI");
        Assert.Equal("fi-FI", new JsonSettingsStore(SettingsPath).ReadPreferences().language);
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    [Fact]
    public void PartialJsonUsesDefaultsAndNormalizesInvalidValues()
    {
        File.WriteAllText(SettingsPath, """
            {"schema_version":1,"preferences":{"encryption_type":999,"run_after_file":null,"allow_copying":true}}
            """);
        var settings = new JsonSettingsStore(SettingsPath).ReadPreferences();

        Assert.Equal(LockAlgorithm.AES_256, settings.lock_algorithm);
        Assert.Empty(settings.run_after_file);
        Assert.True(settings.allow_copying);
        Assert.True(settings.always_default_owner_password);
        Assert.Equal("sk-SK", settings.language);
    }

    [Fact]
    public void UnsupportedVersionAndInaccessiblePathUseDefaults()
    {
        const string future = """{"schema_version":12,"preferences":"future format"}""";
        File.WriteAllText(SettingsPath, future);
        var store = new JsonSettingsStore(SettingsPath);
        Assert.Equal(new SettingsPreferences(), store.ReadPreferences());
        Assert.Throws<NotSupportedException>(() => store.Write("language", "en"));
        Assert.Equal(future, File.ReadAllText(SettingsPath));

        var blocked = new JsonSettingsStore(Path.Combine(SettingsPath, "child.json"));
        Assert.Equal(new SettingsPreferences(), blocked.ReadPreferences());
        Assert.ThrowsAny<IOException>(() => blocked.Write("language", "en"));
        Assert.Equal(future, File.ReadAllText(SettingsPath));
    }

    [Fact]
    public async Task ConcurrentWritersPreserveIndependentChangesAndReadersSeeWholeDocuments()
    {
        var initial = new JsonSettingsStore(SettingsPath);
        initial.WritePreferences(new SettingsPreferences { allow_copying = true });
        var writers = new[]
        {
            Task.Run(() =>
            {
                var store = new JsonSettingsStore(SettingsPath);
                for (var i = 0; i < 30; i++)
                    store.WritePreferences(new SettingsPreferences { allow_copying = true, open_after = i == 29 });
            }),
            Task.Run(() =>
            {
                var store = new JsonSettingsStore(SettingsPath);
                for (var i = 0; i < 30; i++)
                    store.Write("language", i == 29 ? "fi-FI" : "en");
            }),
            Task.Run(() =>
            {
                var store = new JsonSettingsStore(SettingsPath);
                for (var i = 0; i < 60; i++)
                    Assert.True(store.ReadPreferences().allow_copying);
            })
        };
        await Task.WhenAll(writers);

        var stored = initial.ReadPreferences();
        Assert.True(stored.open_after);
        Assert.Equal("fi-FI", stored.language);
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    [Fact]
    public async Task ConcurrentEditsFromTheSameBaselinePreserveChangesToDifferentFields()
    {
        var baseline = new SettingsPreferences();
        var first = new JsonSettingsStore(SettingsPath);
        var second = new JsonSettingsStore(SettingsPath);
        await Task.WhenAll(
            Task.Run(() => first.WriteChanges(baseline, baseline with { open_after = true })),
            Task.Run(() => second.WriteChanges(baseline, baseline with { allow_copying = true })),
            Task.Run(() => second.Write("language", "fi-FI")));

        Assert.Equal(baseline with { open_after = true, allow_copying = true, language = "fi-FI" },
            first.ReadPreferences());
    }

    [Fact]
    public async Task ConcurrentStartupMigratesLegacyDataOnce()
    {
        var store = new JsonSettingsStore(SettingsPath);
        var secrets = new MemorySecretStore();
        var preferenceReads = 0;
        var passwordReads = 0;
        SettingsPreferences ReadLegacyPreferences()
        {
            Interlocked.Increment(ref preferenceReads);
            return new SettingsPreferences { allow_copying = true };
        }
        string ReadLegacyPassword()
        {
            Interlocked.Increment(ref passwordReads);
            return "legacy-fixture";
        }

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
            Assert.True(SettingsMigration.TryRun(new JsonSettingsStore(SettingsPath), secrets,
                ReadLegacyPreferences, ReadLegacyPassword)))));

        Assert.Equal(1, preferenceReads);
        Assert.Equal(1, passwordReads);
        Assert.True(store.ReadPreferences().allow_copying);
        Assert.Equal("legacy-fixture", secrets.ReadOwnerPassword());
    }

    [Fact]
    public void FreshProfileSkipsPasswordMigrationAndChecksLegacyOnlyOnce()
    {
        var store = new JsonSettingsStore(SettingsPath);
        var secrets = new MemorySecretStore { Unavailable = true };
        Assert.True(SettingsMigration.TryRun(store, secrets, () => null, Unexpected<string?>));
        Assert.True(SettingsMigration.TryRun(store, secrets, Unexpected<SettingsPreferences?>, Unexpected<string?>));

        var state = new SettingsState();
        Assert.False(state.TryLoadOwnerPassword(secrets));
        Assert.Empty(state.owner_password);
        Assert.Equal(new SettingsPreferences(), store.ReadPreferences());
    }

    [Fact]
    public void LegacyPreferencesAndPasswordAreMigratedAndNeverReimportedAfterCompletion()
    {
        var store = new JsonSettingsStore(SettingsPath);
        var secrets = new MemorySecretStore();
        var legacyPreferences = new SettingsPreferences { language = "en", allow_printing = true };
        const string legacyPassword = "legacy-owner-fixture";

        Assert.True(SettingsMigration.TryRun(store, secrets, () => legacyPreferences, () => legacyPassword));

        Assert.Equal(legacyPreferences, store.ReadPreferences());
        Assert.Equal(legacyPassword, secrets.ReadOwnerPassword());
        Assert.DoesNotContain(legacyPassword, File.ReadAllText(SettingsPath));

        File.WriteAllText(SettingsPath, "invalid");
        Assert.True(SettingsMigration.TryRun(store, secrets, Unexpected<SettingsPreferences?>, Unexpected<string?>));
        Assert.Equal("invalid", File.ReadAllText(SettingsPath));
    }

    [Fact]
    public void RetryAfterLegacyPreferencesWereInaccessibleCombinesEditsWithImportedValues()
    {
        var store = new JsonSettingsStore(SettingsPath);
        var secrets = new MemorySecretStore();
        Assert.False(SettingsMigration.TryRun(store, secrets, () => throw new UnauthorizedAccessException(),
            Unexpected<string?>));
        Assert.False(File.Exists(SettingsPath + ".migrated"));

        var baseline = store.ReadPreferences();
        store.WriteChanges(baseline, baseline with { open_after = true });
        store.Write("language", "fi-FI");
        store.Write("language", "sk-SK");

        var legacy = new SettingsPreferences { allow_copying = true, language = "en" };
        Assert.True(SettingsMigration.TryRun(store, secrets, () => legacy, () => "legacy-fixture"));

        Assert.Equal(legacy with { open_after = true, language = "sk-SK" }, store.ReadPreferences());
        Assert.Equal("legacy-fixture", secrets.ReadOwnerPassword());
        Assert.DoesNotContain("legacy_preference_overrides", File.ReadAllText(SettingsPath));
    }

    [Fact]
    public void RetryAfterCredentialFailurePreservesUpdatedPreferences()
    {
        var store = new JsonSettingsStore(SettingsPath);
        var secrets = new MemorySecretStore { Unavailable = true };
        var legacy = new SettingsPreferences { language = "en", allow_copying = true };

        Assert.False(SettingsMigration.TryRun(store, secrets, () => legacy, () => "legacy-fixture"));
        Assert.Equal(legacy, store.ReadPreferences());
        store.Write("language", "cs-CZ");

        var state = new SettingsState();
        Assert.False(state.TrySaveOwnerPassword(secrets, "new-fixture"));
        Assert.Empty(state.owner_password);

        secrets.Unavailable = false;
        Assert.True(SettingsMigration.TryRun(store, secrets, Unexpected<SettingsPreferences?>, () => "legacy-fixture"));
        Assert.Equal("legacy-fixture", secrets.ReadOwnerPassword());
        Assert.Equal("cs-CZ", store.ReadPreferences().language);
    }

    [Fact]
    public void MigrationRequiresCredentialReadBackAndPreservesAnExistingPasswordOnRetry()
    {
        var store = new JsonSettingsStore(SettingsPath);
        var secrets = new MemorySecretStore { MisreportRead = true };
        Assert.False(SettingsMigration.TryRun(store, secrets, () => new SettingsPreferences(), () => "legacy-fixture"));
        Assert.False(File.Exists(SettingsPath + ".migrated"));

        secrets.MisreportRead = false;
        secrets.UpdateOwnerPassword(_ => "updated-fixture");
        Assert.True(SettingsMigration.TryRun(store, secrets, Unexpected<SettingsPreferences?>, () => "legacy-fixture"));
        Assert.Equal("updated-fixture", secrets.ReadOwnerPassword());
    }

    [Fact]
    public void FailedLegacyReadCanBeRetriedWithoutGeneratingAReplacement()
    {
        var store = new JsonSettingsStore(SettingsPath);
        var secrets = new MemorySecretStore();
        var state = new SettingsState();

        Assert.False(SettingsMigration.TryRun(store, secrets, () => new SettingsPreferences(),
            () => throw new CryptographicException()));
        Assert.True(state.TryLoadOwnerPassword(secrets, createIfMissing: false));
        Assert.Null(secrets.ReadOwnerPassword());

        Assert.True(SettingsMigration.TryRun(store, secrets, Unexpected<SettingsPreferences?>, () => "legacy-fixture"));
        Assert.True(state.TryLoadOwnerPassword(secrets));
        Assert.Equal("legacy-fixture", state.owner_password);
    }

    [Fact]
    public async Task ConcurrentDefaultPasswordInitializationUsesTheSamePassword()
    {
        var store = new MemorySecretStore();
        var first = new SettingsState();
        var second = new SettingsState();
        await Task.WhenAll(
            Task.Run(() => Assert.True(first.TryLoadOwnerPassword(store))),
            Task.Run(() => Assert.True(second.TryLoadOwnerPassword(store))));

        Assert.InRange(first.owner_password.Length, 20, 25);
        Assert.Equal(first.owner_password, second.owner_password);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CredentialOperationReturnsControlWhileStoreIsUnresponsive(bool save)
    {
        using var release = new ManualResetEventSlim();
        var store = new UnresponsiveSecretStore(release);
        var state = new SettingsState { owner_password = "existing-fixture" };
        var start = Task.Factory.StartNew(
            () => save ? state.TrySaveOwnerPasswordAsync(store, "new-fixture") : state.TryLoadOwnerPasswordAsync(store),
            CancellationToken.None, TaskCreationOptions.None, TaskScheduler.Default);

        Task<bool> pending;
        try
        {
            pending = await start.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(pending.IsCompleted);
        }
        finally
        {
            release.Set();
        }

        Assert.False(await pending.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal("existing-fixture", state.owner_password);
    }

    private sealed class UnresponsiveSecretStore(ManualResetEventSlim release) : ISecretStore
    {
        public string? ReadOwnerPassword() => FailAfterRelease();
        public string UpdateOwnerPassword(Func<string?, string> update) => FailAfterRelease();

        private string FailAfterRelease()
        {
            if (!release.Wait(TimeSpan.FromSeconds(10)))
                throw new TimeoutException();
            throw new IOException("Credential store unavailable.");
        }
    }

    private static T Unexpected<T>() => throw new InvalidOperationException("The legacy source should not be read.");

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}

internal sealed class MemorySecretStore(string? password = null) : ISecretStore
{
    private readonly object _gate = new();
    public bool Unavailable { get; set; }
    public bool MisreportRead { get; set; }

    public string? ReadOwnerPassword()
    {
        lock (_gate)
            return Unavailable ? throw new CryptographicException() : MisreportRead ? null : password;
    }

    public string UpdateOwnerPassword(Func<string?, string> update)
    {
        lock (_gate)
        {
            if (Unavailable)
                throw new CryptographicException();

            password = update(password);
            return password;
        }
    }
}
