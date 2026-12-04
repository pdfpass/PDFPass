using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using PDFPass.Credentials;
using PDFPass.Preferences;

namespace PDFPass.Credentials.NativeTests;

internal static class Program
{
    private const string Fixture = "PDFPass fixture / Žluťoučký 🔑";
    private const int Workers = 4;

    private static async Task Main(string[] args)
    {
        if (args.Length is < 3 or > 4 || !Path.IsPathFullyQualified(args[1]) ||
            !Guid.TryParseExact(args[2], "N", out _))
        {
            throw new ArgumentException("Usage: <roundtrip|verify|failure|append> <absolute fixture directory> <fixture GUID in N format> [test keychain]");
        }

        var store = CreateStore(args);
        switch (args[0])
        {
            case "roundtrip":
                await RoundTripAsync(store, args);
                break;
            case "verify":
                VerifyPersisted(store);
                break;
            case "failure":
                await VerifyUnavailableAsync(store);
                break;
            case "append":
                store.UpdateOwnerPassword(current =>
                {
                    // Hold the cross-process lock while other workers contend for it.
                    Thread.Sleep(75);
                    return current + "!";
                });
                break;
            default:
                throw new ArgumentException("Invalid native credential test mode.");
        }
    }

    private static async Task RoundTripAsync(ISecretStore store, string[] arguments)
    {
        Check(store.ReadOwnerPassword() is null, "fresh native credential is missing");
        Check(store.UpdateOwnerPassword(_ => Fixture) == Fixture, "create native credential");
        Check(CreateStore(arguments).ReadOwnerPassword() == Fixture, "new adapter reads the credential");
        Check(store.UpdateOwnerPassword(current => current!) == Fixture, "unchanged update preserves the value");
        Check(store.UpdateOwnerPassword(_ => string.Empty) == string.Empty &&
            CreateStore(arguments).ReadOwnerPassword() == string.Empty, "empty secret round trips");
        Check(store.UpdateOwnerPassword(_ => Fixture) == Fixture, "replace native credential");

        try
        {
            store.UpdateOwnerPassword(_ => throw new FixtureException());
            throw new InvalidOperationException("The update callback exception was swallowed.");
        }
        catch (FixtureException)
        {
            Check(store.ReadOwnerPassword() == Fixture, "failed callback preserves the credential");
        }

        await Task.WhenAll(Enumerable.Range(0, Workers).Select(_ => AppendInChildAsync(arguments)));
        VerifyPersisted(CreateStore(arguments));
    }

    private static void VerifyPersisted(ISecretStore store) =>
        Check(store.ReadOwnerPassword() == Fixture + new string('!', Workers),
            "native store retained one atomic update per child process");

    private static async Task AppendInChildAsync(string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        start.ArgumentList.Add("append");
        foreach (var argument in arguments.Skip(1))
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Failed to start credential test child.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            try
            {
                process.Kill();
            }
            catch (InvalidOperationException) when (process.HasExited)
            {
                // The worker exited while the timeout was being handled.
            }

            await process.WaitForExitAsync();
            throw;
        }

        Check(process.ExitCode == 0, "child update succeeded");
    }

    private static async Task VerifyUnavailableAsync(ISecretStore store)
    {
        var settings = new SettingsState { owner_password = Fixture };
        Check(!await settings.TryLoadOwnerPasswordAsync(store), "unavailable store rejected the read");
        Check(!await settings.TrySaveOwnerPasswordAsync(store, string.Empty), "unavailable store rejected the update");
        Check(settings.owner_password == Fixture, "failure preserved the password in memory");
    }

    private static ISecretStore CreateStore(string[] args)
    {
        var fixture = "com.pdfpass.NativeTest." + args[2];
        var lockPath = Path.Combine(args[1], fixture + ".lock");
        if (OperatingSystem.IsWindows())
            return new DpapiSecretStore(Path.Combine(args[1], fixture + ".bin"));
        if (OperatingSystem.IsLinux())
            return new LinuxSecretServiceStore(lockPath, fixture);
        if (OperatingSystem.IsMacOS() && args.Length == 4 && Path.IsPathFullyQualified(args[3]))
            return new MacKeychainSecretStore(lockPath, fixture, args[3]);

        throw new ArgumentException("macOS tests require an explicit absolute path to a disposable test keychain.");
    }

    private static void Check(bool success, string scenario)
    {
        if (!success)
            throw new InvalidOperationException($"Native credential test failed: {scenario}.");

        Console.WriteLine($"Passed: {scenario}.");
    }

    private sealed class FixtureException : Exception;
}
