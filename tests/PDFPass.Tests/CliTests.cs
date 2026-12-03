using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using iText.Kernel.Exceptions;
using iText.Kernel.Pdf;
using PDFPass.Infrastructure;
using Xunit;
using static PDFPass.TestSupport.PdfFixture;

namespace PDFPass.Tests;

public sealed class CliTests : IDisposable
{
    private const string USER_PASSWORD = "test user $' 123";
    private const string OWNER_PASSWORD = "test owner $' 456";
    private const string ENV_USER_PASSWORD = "alternate user 789";
    private const string ENV_OWNER_PASSWORD = "alternate owner 321";
    private const string WRONG_PASSWORD = "definitely wrong 654";
    private const string WATERMARK = "Príliš žltý kôň";
    private const int OPTIONAL_PERMISSIONS = EncryptionConstants.ALLOW_PRINTING |
        EncryptionConstants.ALLOW_MODIFY_CONTENTS | EncryptionConstants.ALLOW_COPY |
        EncryptionConstants.ALLOW_MODIFY_ANNOTATIONS | EncryptionConstants.ALLOW_FILL_IN |
        EncryptionConstants.ALLOW_SCREENREADERS | EncryptionConstants.ALLOW_ASSEMBLY |
        EncryptionConstants.ALLOW_DEGRADED_PRINTING;

    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("pdfpassc skúška ");

    [Fact]
    public async Task RunAfterCommandPassesOutputPdfAsOneArgument()
    {
        var source = CreatePdf("desktop output.pdf");
        var locked = FilePath("command output.pdf");
        var arguments =
            $"lock -o \"{locked}\" --user-password \"{USER_PASSWORD}\" --owner-password \"{OWNER_PASSWORD}\" -i";
        using var process = WindowsOutputShell.StartRunAfterCommand(GetExecutablePath(), arguments, source);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }

            throw;
        }

        Assert.Equal(0, process.ExitCode);
        Assert.True(File.Exists(locked));
        AssertProtectedPdf(locked, OWNER_PASSWORD, fullPermissions: true);
    }

    [Fact]
    public async Task LockAndUnlockPreserveContentAndSetRequestedProtection()
    {
        var input = CreatePdf();
        var locked = FilePath("uzamknutý dokument.pdf");
        var unlocked = FilePath("odomknutý dokument.pdf");

        AssertSuccess(await RunAsync("lock", "-i", input, "-o", locked,
            "--user-password", USER_PASSWORD, "--owner-password", OWNER_PASSWORD), locked);
        AssertProtectedPdf(locked, OWNER_PASSWORD, fullPermissions: true);
        AssertProtectedPdf(locked, USER_PASSWORD, fullPermissions: false);
        AssertBadPassword(locked, null);

        AssertSuccess(await RunAsync("unlock", "--input", locked, "--output", unlocked,
            "--password", OWNER_PASSWORD), unlocked);
        AssertPlainPdf(unlocked);
        AssertPlainPdf(input);
    }

    [Theory]
    [InlineData("--user-password", true)]
    [InlineData("--owner-password", false)]
    [InlineData("--user-password-stdin", true)]
    [InlineData("--owner-password-stdin", false)]
    public async Task EitherSinglePasswordCanUnlockAsOwner(string passwordFlag, bool requiresOpenPassword)
    {
        var input = CreatePdf();
        var locked = FilePath("single-password.pdf");
        var unlocked = FilePath("single-password-plain.pdf");

        var lockArguments = new[] { "lock", "-i", input, "-o", locked, passwordFlag };
        var result = passwordFlag.EndsWith("-stdin", StringComparison.Ordinal)
            ? await RunAsync(null, Encoding.UTF8.GetBytes(OWNER_PASSWORD), lockArguments)
            : await RunAsync([.. lockArguments, OWNER_PASSWORD]);
        AssertSuccess(result, locked);
        AssertProtectedPdf(locked, OWNER_PASSWORD, fullPermissions: true);
        if (requiresOpenPassword)
        {
            AssertBadPassword(locked, null);
        }
        else
        {
            AssertProtectedPdf(locked, null, fullPermissions: false);
        }

        AssertSuccess(await RunAsync("unlock", "-i", locked, "-o", unlocked, "--password", OWNER_PASSWORD),
            unlocked);
        AssertPlainPdf(unlocked);
    }

    [Fact]
    public async Task WrongPasswordLimitedPasswordAndPlainInputFailUnlocking()
    {
        var plain = CreatePdf();
        var protectedPdf = CreateProtectedPdf(USER_PASSWORD);
        var output = FilePath("failed-unlocking.pdf");

        AssertError(await RunAsync("unlock", "-i", protectedPdf, "-o", output, "--password", WRONG_PASSWORD), 1,
            "password");
        AssertError(await RunAsync("unlock", "-i", protectedPdf, "-o", output, "--password", USER_PASSWORD), 1,
            "owner");
        AssertError(await RunAsync("unlock", "-i", plain, "-o", output, "--password", OWNER_PASSWORD), 1,
            "lock");
        Assert.False(File.Exists(output));
    }

    [Fact]
    public async Task RecoveryWithOpenPasswordPreservesSourceAndRespectsOverwrite()
    {
        var source = CreateProtectedPdf(USER_PASSWORD);
        var sourceBytes = File.ReadAllBytes(source);
        var output = FilePath("recovered.pdf");
        var existingPlainPdf = CreatePdf();
        await File.WriteAllTextAsync(output, "existing output");
        string[] args = ["unlock", "--recovery", "-i", source, "-o", output];

        AssertError(await RunAsync([.. args, "--password", USER_PASSWORD]), 1, "--force");
        AssertError(await RunAsync([.. args, "--password", WRONG_PASSWORD, "--force"]), 1, "open password");
        AssertError(await RunAsync([.. args, "--force"]), 1, "open password");
        AssertError(await RunAsync("unlock", "--recovery", "-i", source, "-o", source, "--force"), 2, "different");
        AssertError(await RunAsync("unlock", "--recovery", "-i", existingPlainPdf, "-o", output, "--force"),
            1, "unlocked");
        Assert.Equal("existing output", await File.ReadAllTextAsync(output));

        var environment = new Dictionary<string, string> { ["PDFPASSC_PASSWORD"] = WRONG_PASSWORD };
        AssertSuccess(await RunAsync(environment, [.. args, "--password", USER_PASSWORD, "--force"]), output);
        AssertPlainPdf(output);
        Assert.Equal(sourceBytes, File.ReadAllBytes(source));
    }

    [Theory]
    [InlineData(null, "omitted")]
    [InlineData(null, "stdin")]
    [InlineData("  ", "stdin")]
    [InlineData(USER_PASSWORD, "environment")]
    public async Task RecoveryAcceptsTheOpenPasswordThroughCliInputSources(string? openPassword, string passwordSource)
    {
        var input = CreateProtectedPdf(openPassword);
        var output = FilePath("recovered.pdf");
        string[] args = ["unlock", "--recovery", "-i", input, "-o", output];
        var result = passwordSource switch
        {
            "stdin" => await RunAsync(new Dictionary<string, string> { ["PDFPASSC_PASSWORD"] = WRONG_PASSWORD },
                Encoding.UTF8.GetBytes($"{openPassword}\n"), [.. args, "--password-stdin"]),
            "environment" => await RunAsync(new Dictionary<string, string> { ["PDFPASSC_PASSWORD"] = openPassword! },
                args),
            _ => await RunAsync(args)
        };

        AssertSuccess(result, output);
        AssertPlainPdf(output);
        AssertProtectedPdf(input, openPassword, fullPermissions: false);
    }

    [Fact]
    public async Task RecoveryRejectsMissingInvalidOrConflictingStdin()
    {
        var input = CreateProtectedPdf(null);
        var output = FilePath("failed-recovery.pdf");
        string[] args = ["unlock", "--recovery", "-i", input, "-o", output, "--password-stdin"];

        AssertError(await RunAsync(args), 2, "standard input");
        AssertError(await RunAsync(null, [0xff, 0x0a], args), 2, "standard input");
        AssertError(await RunAsync([.. args, "--password", OWNER_PASSWORD]), 2, "cannot be combined");
        AssertError(await RunAsync(null, Encoding.UTF8.GetBytes(WRONG_PASSWORD), args), 1, "open password");
        Assert.False(File.Exists(output));
    }

    [Fact]
    public async Task PasswordFlagsOverrideTheCorrespondingEnvironmentVariables()
    {
        var input = CreatePdf();
        var envOutput = FilePath("locked-with-env.pdf");
        var flagOutput = FilePath("locked-with-flags.pdf");
        var envUnlocked = FilePath("unlocked-with-env.pdf");
        var flagUnlocked = FilePath("unlocked-with-flag.pdf");
        var lockingEnvironment = new Dictionary<string, string>
        {
            ["PDFPASSC_USER_PASSWORD"] = ENV_USER_PASSWORD,
            ["PDFPASSC_OWNER_PASSWORD"] = ENV_OWNER_PASSWORD
        };

        AssertSuccess(await RunAsync(lockingEnvironment, "lock", "-i", input, "-o", envOutput), envOutput);
        AssertProtectedPdf(envOutput, ENV_USER_PASSWORD, fullPermissions: false);
        AssertProtectedPdf(envOutput, ENV_OWNER_PASSWORD, fullPermissions: true);

        AssertSuccess(await RunAsync(lockingEnvironment, "lock", "-i", input, "-o", flagOutput,
            "--user-password", USER_PASSWORD, "--owner-password", OWNER_PASSWORD), flagOutput);
        AssertProtectedPdf(flagOutput, USER_PASSWORD, fullPermissions: false);
        AssertProtectedPdf(flagOutput, OWNER_PASSWORD, fullPermissions: true);
        AssertBadPassword(flagOutput, ENV_USER_PASSWORD);
        AssertBadPassword(flagOutput, ENV_OWNER_PASSWORD);

        var unlockingEnvironment = new Dictionary<string, string> { ["PDFPASSC_PASSWORD"] = ENV_OWNER_PASSWORD };
        AssertSuccess(await RunAsync(unlockingEnvironment, "unlock", "-i", envOutput, "-o", envUnlocked),
            envUnlocked);
        AssertSuccess(await RunAsync(unlockingEnvironment, "unlock", "-i", flagOutput, "-o", flagUnlocked,
            "--password", OWNER_PASSWORD), flagUnlocked);
        AssertPlainPdf(envUnlocked);
        AssertPlainPdf(flagUnlocked);
    }

    [Fact]
    public async Task StdinPasswordsOverrideEnvironmentAndPreserveUnicodeAndSpaces()
    {
        var input = CreatePdf();
        var locked = FilePath("locked-with-stdin.pdf");
        var unlocked = FilePath("unlocked-with-stdin.pdf");
        var user = $" Ž {USER_PASSWORD} ";
        var owner = $" {OWNER_PASSWORD} ľ ";
        var environment = new Dictionary<string, string>
        {
            ["PDFPASSC_USER_PASSWORD"] = ENV_USER_PASSWORD,
            ["PDFPASSC_OWNER_PASSWORD"] = ENV_OWNER_PASSWORD,
            ["PDFPASSC_PASSWORD"] = ENV_OWNER_PASSWORD
        };

        AssertSuccess(await RunAsync(environment, Encoding.UTF8.GetBytes($"{user}\r\n{owner}\n"),
            "lock", "-i", input, "-o", locked, "--owner-password-stdin", "--user-password-stdin"), locked);
        AssertProtectedPdf(locked, user, fullPermissions: false);
        AssertProtectedPdf(locked, owner, fullPermissions: true);
        AssertBadPassword(locked, user.Trim());
        AssertBadPassword(locked, owner.Trim());
        AssertBadPassword(locked, ENV_USER_PASSWORD);
        AssertBadPassword(locked, ENV_OWNER_PASSWORD);

        AssertSuccess(await RunAsync(environment, Encoding.UTF8.GetBytes(owner),
            "unlock", "-i", locked, "-o", unlocked, "--password-stdin"), unlocked);
        AssertPlainPdf(unlocked);
    }

    [Fact]
    public async Task InvalidStdinDoesNotFallBackToEnvironmentOrCreateOutput()
    {
        var input = CreatePdf();
        var protectedPdf = CreateProtectedPdf(USER_PASSWORD);
        var output = FilePath("invalid-stdin.pdf");
        var environment = new Dictionary<string, string>
        {
            ["PDFPASSC_OWNER_PASSWORD"] = OWNER_PASSWORD,
            ["PDFPASSC_PASSWORD"] = OWNER_PASSWORD
        };

        AssertError(await RunAsync(environment, "unlock", "-i", protectedPdf, "-o", output, "--password-stdin"),
            2, "standard input");
        AssertError(await RunAsync(environment, Encoding.UTF8.GetBytes(" \t\n"),
            "unlock", "-i", protectedPdf, "-o", output, "--password-stdin"), 2, "standard input");
        AssertError(await RunAsync(environment, [0xff, 0x0a],
            "unlock", "-i", protectedPdf, "-o", output, "--password-stdin"), 2, "standard input");
        AssertError(await RunAsync(environment, Encoding.UTF8.GetBytes($"{USER_PASSWORD}\n"),
            "lock", "-i", input, "-o", output, "--user-password-stdin", "--owner-password-stdin"),
            2, "standard input");
        Assert.False(File.Exists(output));
    }

    [Theory]
    [InlineData("lock", "--user-password")]
    [InlineData("lock", "--owner-password")]
    [InlineData("unlock", "--password")]
    public async Task StdinAndValueFlagsForTheSamePasswordConflict(string command, string flag)
    {
        var input = CreatePdf();
        var output = FilePath("password-conflict.pdf");

        AssertError(await RunAsync(command, "-i", input, "-o", output, flag, OWNER_PASSWORD, $"{flag}-stdin"),
            2, "cannot be combined");
        Assert.False(File.Exists(output));
    }

    [Theory]
    [InlineData("lock", "--user-password", "PDFPASSC_USER_PASSWORD", "")]
    [InlineData("lock", "--owner-password", "PDFPASSC_OWNER_PASSWORD", "  ")]
    [InlineData("unlock", "--password", "PDFPASSC_PASSWORD", "  ")]
    public async Task BlankPasswordFlagsAndEnvironmentValuesAreInvalid(string command, string option,
        string variable, string blank)
    {
        var input = CreatePdf();
        var output = FilePath("blank-password.pdf");
        var fallback = new Dictionary<string, string> { [variable] = ENV_OWNER_PASSWORD };
        var blankEnvironment = new Dictionary<string, string> { [variable] = blank };

        AssertError(await RunAsync(fallback, command, "-i", input, "-o", output, option, blank), 2, "password");
        AssertError(await RunAsync(blankEnvironment, command, "-i", input, "-o", output), 2, "password");
        Assert.False(File.Exists(output));
    }

    [Fact]
    public async Task HelpVersionAndParsingErrorsUseExpectedStreamsWithoutExposingPasswords()
    {
        var help = await RunAsync("--help");
        Assert.Equal(0, help.ExitCode);
        Assert.Contains("lock", help.Stdout, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("unlock", help.Stdout, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("--recovery", help.Stdout);
        Assert.Contains("watermark", help.Stdout, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("--opacity", help.Stdout);
        Assert.Empty(help.Stderr);

        var commandHelp = await RunAsync("lock", "--owner-password", OWNER_PASSWORD, "--help");
        Assert.Equal(0, commandHelp.ExitCode);
        Assert.Contains("--owner-password", commandHelp.Stdout);
        Assert.Empty(commandHelp.Stderr);

        var version = await RunAsync("--version");
        var versionInfo = FileVersionInfo.GetVersionInfo(GetExecutablePath());
        var expected = new Version(versionInfo.FileMajorPart, versionInfo.FileMinorPart, versionInfo.FileBuildPart,
            versionInfo.FilePrivatePart);
        Assert.Equal(0, version.ExitCode);
        Assert.Equal(expected, Version.Parse(version.Stdout.Trim()));
        Assert.Empty(version.Stderr);

        AssertError(await RunAsync("lock", "--owner-password", OWNER_PASSWORD, "--user-password", USER_PASSWORD), 2,
            "--help");
        AssertError(await RunAsync("lock", "-i", "input.pdf", "-o", "output.pdf"), 2, "password");
        AssertError(await RunAsync("unlock", "-i", "input.pdf", "-o", "output.pdf"), 2, "password");
        AssertError(await RunAsync("lock", "--unknown", WRONG_PASSWORD), 2, "--help");
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, null)]
    [InlineData(false, 35)]
    [InlineData(true, 65)]
    [InlineData(false, 0)]
    [InlineData(true, 100)]
    public async Task WatermarkIsDiagonalOnAllPagesAndPreservesOriginalContent(bool lockOutput, int? opacityPercent)
    {
        var input = CreatePdf();
        var output = FilePath("dôverný dokument.pdf");

        string[] arguments = lockOutput
            ? ["lock", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD, "--watermark", WATERMARK]
            : ["watermark", "-i", input, "-o", output, "--text", WATERMARK];
        if (opacityPercent is int percent)
        {
            arguments = [.. arguments, "--opacity", percent.ToString(CultureInfo.InvariantCulture)];
        }

        AssertSuccess(await RunAsync(arguments), output);
        AssertWatermark(output, lockOutput ? OWNER_PASSWORD : null, WATERMARK, (opacityPercent ?? 20) / 100f);
        AssertPlainPdf(input);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WatermarkAndLockRejectLockedInputEvenWhenItOpensWithoutPassword(bool hasUserPassword)
    {
        var input = CreateProtectedPdf(hasUserPassword ? USER_PASSWORD : null);
        var output = FilePath("unexpected-output.pdf");

        AssertError(await RunAsync("watermark", "-i", input, "-o", output, "--text", WATERMARK), 1, "lock");
        AssertError(await RunAsync("lock", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD), 1,
            "lock");
        Assert.False(File.Exists(output));
    }

    [Fact]
    public async Task EmptyOrWhitespaceWatermarkTextIsInvalid()
    {
        var input = CreatePdf();
        var output = FilePath("blank-watermark.pdf");

        AssertError(await RunAsync("watermark", "-i", input, "-o", output, "--text", ""), 2, "text");
        AssertError(await RunAsync("lock", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD,
            "--watermark", "  "), 2, "watermark");
        Assert.False(File.Exists(output));
    }

    [Fact]
    public async Task LockRejectsOpacityWithoutWatermark()
    {
        var input = CreatePdf();
        var output = FilePath("opacity-without-watermark.pdf");

        AssertError(await RunAsync("lock", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD,
            "--opacity", "35"), 2, "--opacity requires --watermark");
        Assert.False(File.Exists(output));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("101")]
    [InlineData("35.5")]
    public async Task WatermarkCommandsRejectInvalidOpacity(string opacity)
    {
        var input = CreatePdf();
        var output = FilePath("invalid-opacity.pdf");

        AssertError(await RunAsync("watermark", "-i", input, "-o", output, "--text", WATERMARK, "--opacity", opacity), 2);
        AssertError(await RunAsync("lock", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD,
            "--watermark", WATERMARK, "--opacity", opacity), 2);
        Assert.False(File.Exists(output));
    }

    [Fact]
    public async Task MissingInputAndOutputDirectoryAreRejected()
    {
        var input = CreatePdf();
        var output = FilePath("output.pdf");
        var missingDirectory = FilePath("missing-directory");

        AssertError(await RunAsync("watermark", "-i", "missing.pdf", "-o", output, "--text", WATERMARK), 1, "input");
        AssertError(await RunAsync("watermark", "-i", input, "-o", Path.Combine(missingDirectory, "output.pdf"),
            "--text", WATERMARK), 1, "directory");
        Assert.False(File.Exists(output));
        Assert.False(Directory.Exists(missingDirectory));
    }

    [Fact]
    public async Task EquivalentWindowsPathsAreRejectedEvenWithForce()
    {
        var input = CreatePdf();
        var original = File.ReadAllBytes(input);
        var extendedPath = input.StartsWith(@"\\", StringComparison.Ordinal)
            ? @"\\?\UNC\" + input[2..]
            : @"\\?\" + input;

        foreach (var alias in new[] { @".\SOURCE DOCUMENT.PDF", input + ".", extendedPath })
        {
            AssertError(await RunAsync("watermark", "-i", input, "-o", alias, "--text", WATERMARK, "--force"), 2,
                "different");
            Assert.Equal(original, File.ReadAllBytes(input));
        }
    }

    [Theory]
    [InlineData("lock", "--owner-password", OWNER_PASSWORD)]
    [InlineData("unlock", "--password", OWNER_PASSWORD)]
    [InlineData("watermark", "--text", WATERMARK)]
    public async Task ExistingOutputRequiresForce(string command, string option, string value)
    {
        var input = command == "unlock" ? CreateProtectedPdf(USER_PASSWORD) : CreatePdf();
        var output = FilePath("existing.pdf");
        byte[] previous = [1, 2, 3];
        File.WriteAllBytes(output, previous);

        AssertError(await RunAsync(command, "-i", input, "-o", output, option, value), 1, "--force");
        Assert.Equal(previous, File.ReadAllBytes(output));
        AssertSuccess(await RunAsync(command, "-i", input, "-o", output, option, value, "--force"), output);

        if (command == "lock")
        {
            AssertProtectedPdf(output, OWNER_PASSWORD, fullPermissions: true);
        }
        else
        {
            AssertPlainPdf(output, command == "watermark" ? WATERMARK : null);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ForcedUnlockingPreservesTheDestinationAccessList(bool protectedAccessList)
    {
        var input = CreateProtectedPdf(USER_PASSWORD);
        var original = File.ReadAllBytes(input);
        var output = new FileInfo(FilePath("restricted.pdf"));
        File.WriteAllBytes(output.FullName, [1, 2, 3]);
        var security = output.GetAccessControl(AccessControlSections.Access);
        security.SetAccessRuleProtection(protectedAccessList, preserveInheritance: false);
        using var identity = WindowsIdentity.GetCurrent();
        security.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.FullControl,
            AccessControlType.Allow));
        security.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinGuestsSid, null),
            FileSystemRights.Read, AccessControlType.Deny));
        output.SetAccessControl(security);
        var expectedAccessList = GetAccessRules(output.GetAccessControl(AccessControlSections.Access)).ToArray();

        AssertSuccess(await RunAsync("unlock", "-i", input, "-o", output.FullName, "--password", OWNER_PASSWORD,
            "--force"), output.FullName);

        AssertPlainPdf(output.FullName);
        var actualSecurity = output.GetAccessControl(AccessControlSections.Access);
        Assert.Equal(protectedAccessList, actualSecurity.AreAccessRulesProtected);
        Assert.Equal(expectedAccessList, GetAccessRules(actualSecurity));
        Assert.Equal(original, File.ReadAllBytes(input));
        Assert.Empty(directory.GetFiles(".pdfpass-*.tmp"));

        static IEnumerable<(string, FileSystemRights, AccessControlType, bool)> GetAccessRules(FileSecurity fileSecurity) =>
            fileSecurity.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier))
                .Cast<FileSystemAccessRule>()
                .Select(rule => (rule.IdentityReference.Value, rule.FileSystemRights, rule.AccessControlType, rule.IsInherited))
                .Order();
    }

    [EfsFact]
    public async Task ForcedUnlockingPreservesDestinationEfsProtection()
    {
        var input = CreateProtectedPdf(USER_PASSWORD);
        var original = File.ReadAllBytes(input);
        var output = FilePath("encrypted.pdf");
        File.WriteAllBytes(output, [1, 2, 3]);
        File.Encrypt(output);
        Assert.True(File.GetAttributes(output).HasFlag(FileAttributes.Encrypted));

        AssertSuccess(await RunAsync("unlock", "-i", input, "-o", output, "--password", OWNER_PASSWORD,
            "--force"), output);

        Assert.True(File.GetAttributes(output).HasFlag(FileAttributes.Encrypted));
        AssertPlainPdf(output);
        Assert.Equal(original, File.ReadAllBytes(input));
        Assert.Empty(directory.GetFiles(".pdfpass-*.tmp"));
    }

    [Fact]
    public async Task MalformedPdfLeavesExistingDestinationAndNoTemporaryOutput()
    {
        var malformed = FilePath("malformed.pdf");
        var output = FilePath("existing.pdf");
        File.WriteAllText(malformed, "%PDF-1.7\n1 0 obj\n<< /Type /Catalog >>\nendobj\n%%EOF\n");
        byte[] previous = [4, 5, 6];
        File.WriteAllBytes(output, previous);
        var filesBefore = Directory.GetFileSystemEntries(directory.FullName).Order().ToArray();

        AssertError(await RunAsync("lock", "-i", malformed, "-o", output, "--owner-password", OWNER_PASSWORD,
            "--force"), 1);
        Assert.Equal(previous, File.ReadAllBytes(output));
        Assert.Equal(filesBefore, Directory.GetFileSystemEntries(directory.FullName).Order().ToArray());
    }

    [Fact]
    public async Task LockedDestinationRejectsForcedReplacementAndCleansUpTemporaryOutput()
    {
        var input = CreatePdf();
        var output = FilePath("locked.pdf");
        byte[] previous = [4, 5, 6];
        File.WriteAllBytes(output, previous);
        using var locked = File.OpenRead(output);
        var original = File.ReadAllBytes(input);
        var filesBefore = Directory.GetFileSystemEntries(directory.FullName).Order().ToArray();

        AssertError(await RunAsync("lock", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD,
            "--force"), 1, "Could not read the input or write the output");
        Assert.Equal(previous, File.ReadAllBytes(output));
        Assert.Equal(original, File.ReadAllBytes(input));
        Assert.Equal(filesBefore, Directory.GetFileSystemEntries(directory.FullName).Order().ToArray());
    }

    [Fact]
    public async Task ReadOnlyDestinationRejectsForcedReplacementAndCleansUpTemporaryOutput()
    {
        var input = CreatePdf();
        var output = FilePath("read-only.pdf");
        byte[] previous = [4, 5, 6];
        File.WriteAllBytes(output, previous);
        var attributes = File.GetAttributes(output);
        var original = File.ReadAllBytes(input);
        var filesBefore = Directory.GetFileSystemEntries(directory.FullName).Order().ToArray();

        File.SetAttributes(output, attributes | FileAttributes.ReadOnly);
        try
        {
            AssertError(await RunAsync("lock", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD,
                "--force"), 1, "Could not read the input or write the output");
            Assert.Equal(previous, File.ReadAllBytes(output));
            Assert.Equal(original, File.ReadAllBytes(input));
            Assert.Equal(filesBefore, Directory.GetFileSystemEntries(directory.FullName).Order().ToArray());
        }
        finally
        {
            File.SetAttributes(output, attributes);
        }
    }

    public void Dispose() => directory.Delete(recursive: true);

    private sealed class EfsFactAttribute : FactAttribute
    {
        public EfsFactAttribute()
        {
            var probeDirectory = Directory.CreateTempSubdirectory("pdfpass efs probe ");
            try
            {
                var probe = Path.Combine(probeDirectory.FullName, "probe.txt");
                File.WriteAllText(probe, "fixture");
                File.Encrypt(probe);
            }
            catch (NotSupportedException)
            {
                Skip = "The temporary filesystem does not support EFS.";
            }
            // HRESULTs for a missing EFS user key, an unsupported volume, or disabled EFS.
            catch (IOException ex) when (ex.HResult is unchecked((int)0x80071776) or
                                           unchecked((int)0x8007177E) or unchecked((int)0x8007177F))
            {
                Skip = "EFS is unavailable for temporary files under this Windows account.";
            }
            finally
            {
                probeDirectory.Delete(recursive: true);
            }
        }
    }

    private string FilePath(string name) => Path.Combine(directory.FullName, name);


    private string CreatePdf(string name = "source document.pdf", WriterProperties? writerProperties = null)
    {
        var path = FilePath(name);
        WritePdf(path, writerProperties);
        return path;
    }

    private string CreateProtectedPdf(string? userPassword)
    {
        var writerProperties = new WriterProperties().SetStandardEncryption(
            userPassword is null ? null : Encoding.UTF8.GetBytes(userPassword), Encoding.UTF8.GetBytes(OWNER_PASSWORD),
            0, EncryptionConstants.ENCRYPTION_AES_256);
        return CreatePdf("protected.pdf", writerProperties);
    }

    private static void AssertProtectedPdf(string path, string? password, bool fullPermissions)
    {
        using var reader = OpenReader(path, password);
        using var pdf = new PdfDocument(reader);
        Assert.True(reader.IsEncrypted());
        Assert.Equal(fullPermissions, reader.IsOpenedWithFullPermission());
        Assert.Equal(EncryptionConstants.ENCRYPTION_AES_256, reader.GetCryptoMode());
        Assert.Equal(0, reader.GetPermissions() & OPTIONAL_PERMISSIONS);
        AssertPdfContent(pdf);
    }

    private static void AssertBadPassword(string path, string? password)
    {
        Assert.Throws<BadPasswordException>(() =>
        {
            using var reader = OpenReader(path, password);
            using var pdf = new PdfDocument(reader);
        });
    }

    private static void AssertSuccess(CliResult result, string expectedPath)
    {
        Assert.True(result.ExitCode == 0, $"Exit code {result.ExitCode}: {result.Stderr}");
        Assert.Empty(result.Stderr);
        Assert.Equal(expectedPath, result.Stdout.TrimEnd('\r', '\n'));
    }

    private static void AssertError(CliResult result, int expectedExitCode, string? expectedMessage = null)
    {
        Assert.Equal(expectedExitCode, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.False(string.IsNullOrWhiteSpace(result.Stderr));
        if (expectedMessage is not null)
        {
            Assert.Contains(expectedMessage, result.Stderr, StringComparison.OrdinalIgnoreCase);
        }
    }

    private Task<CliResult> RunAsync(params string[] arguments) => RunAsync(null, arguments);

    private Task<CliResult> RunAsync(IReadOnlyDictionary<string, string>? environment, params string[] arguments) =>
        RunAsync(environment, null, arguments);

    private async Task<CliResult> RunAsync(IReadOnlyDictionary<string, string>? environment, byte[]? stdin,
        params string[] arguments)
    {
        var binary = GetExecutablePath();
        Assert.True(File.Exists(binary), $"CLI executable missing at {binary}. Build the solution or set PDFPASSC_EXE.");
        var startInfo = new ProcessStartInfo(binary)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = directory.FullName
        };
        startInfo.Environment.Remove("PDFPASSC_USER_PASSWORD");
        startInfo.Environment.Remove("PDFPASSC_OWNER_PASSWORD");
        startInfo.Environment.Remove("PDFPASSC_PASSWORD");
        if (environment is not null)
        {
            foreach (var (key, value) in environment)
            {
                startInfo.Environment[key] = value;
            }
        }

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start pdfpassc.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            if (stdin is not null)
            {
                await process.StandardInput.BaseStream.WriteAsync(stdin, timeout.Token);
            }

            process.StandardInput.Close();
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            await process.WaitForExitAsync();
            throw new TimeoutException("pdfpassc did not exit within 30 seconds.");
        }

        var result = new CliResult(process.ExitCode, await stdout, await stderr);
        foreach (var password in new[] { USER_PASSWORD, OWNER_PASSWORD, ENV_USER_PASSWORD, ENV_OWNER_PASSWORD,
                     WRONG_PASSWORD })
        {
            Assert.DoesNotContain(password, result.Stdout);
            Assert.DoesNotContain(password, result.Stderr);
        }

        return result;
    }

    private static string GetExecutablePath()
    {
        var publishedPath = Environment.GetEnvironmentVariable("PDFPASSC_EXE");
        if (!string.IsNullOrEmpty(publishedPath))
        {
            return Path.GetFullPath(publishedPath);
        }

        for (var current = new DirectoryInfo(AppContext.BaseDirectory); current is not null; current = current.Parent)
        {
            if (File.Exists(Path.Combine(current.FullName, "PDFPass.sln")))
            {
                var configuration = typeof(CliTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>();
                return Path.Combine(current.FullName, "src", "PDFPass.Cli", "bin", configuration!.Configuration,
                    "net10.0", "pdfpassc.exe");
            }
        }

        throw new InvalidOperationException("Could not find PDFPass.sln. Set PDFPASSC_EXE to the CLI executable.");
    }

    private sealed record CliResult(int ExitCode, string Stdout, string Stderr);
}
