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
using iText.IO.Font.Constants;
using iText.Kernel.Exceptions;
using iText.Kernel.Font;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Data;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using PDFPass.Pdf;
using Xunit;
using Path = System.IO.Path;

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
    public async Task EncryptAndDecryptPreserveContentAndSetRequestedProtection()
    {
        var input = CreatePdf();
        var encrypted = FilePath("zašifrovaný dokument.pdf");
        var decrypted = FilePath("odšifrovaný dokument.pdf");

        AssertSuccess(await RunAsync("encrypt", "-i", input, "-o", encrypted,
            "--user-password", USER_PASSWORD, "--owner-password", OWNER_PASSWORD), encrypted);
        AssertProtectedPdf(encrypted, OWNER_PASSWORD, fullPermissions: true);
        AssertProtectedPdf(encrypted, USER_PASSWORD, fullPermissions: false);
        AssertBadPassword(encrypted, null);

        AssertSuccess(await RunAsync("decrypt", "--input", encrypted, "--output", decrypted,
            "--password", OWNER_PASSWORD), decrypted);
        AssertPlainPdf(decrypted);
        AssertPlainPdf(input);
    }

    [Theory]
    [InlineData("--user-password", true)]
    [InlineData("--owner-password", false)]
    [InlineData("--user-password-stdin", true)]
    [InlineData("--owner-password-stdin", false)]
    public async Task EitherSinglePasswordCanDecryptAsOwner(string passwordFlag, bool requiresOpenPassword)
    {
        var input = CreatePdf();
        var encrypted = FilePath("single-password.pdf");
        var decrypted = FilePath("single-password-plain.pdf");

        var encryptArguments = new[] { "encrypt", "-i", input, "-o", encrypted, passwordFlag };
        var result = passwordFlag.EndsWith("-stdin", StringComparison.Ordinal)
            ? await RunAsync(null, Encoding.UTF8.GetBytes(OWNER_PASSWORD), encryptArguments)
            : await RunAsync([.. encryptArguments, OWNER_PASSWORD]);
        AssertSuccess(result, encrypted);
        AssertProtectedPdf(encrypted, OWNER_PASSWORD, fullPermissions: true);
        if (requiresOpenPassword)
        {
            AssertBadPassword(encrypted, null);
        }
        else
        {
            AssertProtectedPdf(encrypted, null, fullPermissions: false);
        }

        AssertSuccess(await RunAsync("decrypt", "-i", encrypted, "-o", decrypted, "--password", OWNER_PASSWORD),
            decrypted);
        AssertPlainPdf(decrypted);
    }

    [Fact]
    public async Task WrongPasswordLimitedPasswordAndPlainInputFailDecryption()
    {
        var plain = CreatePdf();
        var protectedPdf = CreateProtectedPdf(USER_PASSWORD);
        var output = FilePath("failed-decryption.pdf");

        AssertError(await RunAsync("decrypt", "-i", protectedPdf, "-o", output, "--password", WRONG_PASSWORD), 1,
            "password");
        AssertError(await RunAsync("decrypt", "-i", protectedPdf, "-o", output, "--password", USER_PASSWORD), 1,
            "owner");
        AssertError(await RunAsync("decrypt", "-i", plain, "-o", output, "--password", OWNER_PASSWORD), 1,
            "encrypt");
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
        string[] args = ["decrypt", "--recovery", "-i", source, "-o", output];

        AssertError(await RunAsync([.. args, "--password", USER_PASSWORD]), 1, "--force");
        AssertError(await RunAsync([.. args, "--password", WRONG_PASSWORD, "--force"]), 1, "open password");
        AssertError(await RunAsync([.. args, "--force"]), 1, "open password");
        AssertError(await RunAsync("decrypt", "--recovery", "-i", source, "-o", source, "--force"), 2, "different");
        AssertError(await RunAsync("decrypt", "--recovery", "-i", existingPlainPdf, "-o", output, "--force"),
            1, "unencrypted");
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
        string[] args = ["decrypt", "--recovery", "-i", input, "-o", output];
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
        string[] args = ["decrypt", "--recovery", "-i", input, "-o", output, "--password-stdin"];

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
        var envOutput = FilePath("encrypted-with-env.pdf");
        var flagOutput = FilePath("encrypted-with-flags.pdf");
        var envDecrypted = FilePath("decrypted-with-env.pdf");
        var flagDecrypted = FilePath("decrypted-with-flag.pdf");
        var encryptionEnvironment = new Dictionary<string, string>
        {
            ["PDFPASSC_USER_PASSWORD"] = ENV_USER_PASSWORD,
            ["PDFPASSC_OWNER_PASSWORD"] = ENV_OWNER_PASSWORD
        };

        AssertSuccess(await RunAsync(encryptionEnvironment, "encrypt", "-i", input, "-o", envOutput), envOutput);
        AssertProtectedPdf(envOutput, ENV_USER_PASSWORD, fullPermissions: false);
        AssertProtectedPdf(envOutput, ENV_OWNER_PASSWORD, fullPermissions: true);

        AssertSuccess(await RunAsync(encryptionEnvironment, "encrypt", "-i", input, "-o", flagOutput,
            "--user-password", USER_PASSWORD, "--owner-password", OWNER_PASSWORD), flagOutput);
        AssertProtectedPdf(flagOutput, USER_PASSWORD, fullPermissions: false);
        AssertProtectedPdf(flagOutput, OWNER_PASSWORD, fullPermissions: true);
        AssertBadPassword(flagOutput, ENV_USER_PASSWORD);
        AssertBadPassword(flagOutput, ENV_OWNER_PASSWORD);

        var decryptionEnvironment = new Dictionary<string, string> { ["PDFPASSC_PASSWORD"] = ENV_OWNER_PASSWORD };
        AssertSuccess(await RunAsync(decryptionEnvironment, "decrypt", "-i", envOutput, "-o", envDecrypted),
            envDecrypted);
        AssertSuccess(await RunAsync(decryptionEnvironment, "decrypt", "-i", flagOutput, "-o", flagDecrypted,
            "--password", OWNER_PASSWORD), flagDecrypted);
        AssertPlainPdf(envDecrypted);
        AssertPlainPdf(flagDecrypted);
    }

    [Fact]
    public async Task StdinPasswordsOverrideEnvironmentAndPreserveUnicodeAndSpaces()
    {
        var input = CreatePdf();
        var encrypted = FilePath("encrypted-with-stdin.pdf");
        var decrypted = FilePath("decrypted-with-stdin.pdf");
        var user = $" Ž {USER_PASSWORD} ";
        var owner = $" {OWNER_PASSWORD} ľ ";
        var environment = new Dictionary<string, string>
        {
            ["PDFPASSC_USER_PASSWORD"] = ENV_USER_PASSWORD,
            ["PDFPASSC_OWNER_PASSWORD"] = ENV_OWNER_PASSWORD,
            ["PDFPASSC_PASSWORD"] = ENV_OWNER_PASSWORD
        };

        AssertSuccess(await RunAsync(environment, Encoding.UTF8.GetBytes($"{user}\r\n{owner}\n"),
            "encrypt", "-i", input, "-o", encrypted, "--owner-password-stdin", "--user-password-stdin"), encrypted);
        AssertProtectedPdf(encrypted, user, fullPermissions: false);
        AssertProtectedPdf(encrypted, owner, fullPermissions: true);
        AssertBadPassword(encrypted, user.Trim());
        AssertBadPassword(encrypted, owner.Trim());
        AssertBadPassword(encrypted, ENV_USER_PASSWORD);
        AssertBadPassword(encrypted, ENV_OWNER_PASSWORD);

        AssertSuccess(await RunAsync(environment, Encoding.UTF8.GetBytes(owner),
            "decrypt", "-i", encrypted, "-o", decrypted, "--password-stdin"), decrypted);
        AssertPlainPdf(decrypted);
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

        AssertError(await RunAsync(environment, "decrypt", "-i", protectedPdf, "-o", output, "--password-stdin"),
            2, "standard input");
        AssertError(await RunAsync(environment, Encoding.UTF8.GetBytes(" \t\n"),
            "decrypt", "-i", protectedPdf, "-o", output, "--password-stdin"), 2, "standard input");
        AssertError(await RunAsync(environment, [0xff, 0x0a],
            "decrypt", "-i", protectedPdf, "-o", output, "--password-stdin"), 2, "standard input");
        AssertError(await RunAsync(environment, Encoding.UTF8.GetBytes($"{USER_PASSWORD}\n"),
            "encrypt", "-i", input, "-o", output, "--user-password-stdin", "--owner-password-stdin"),
            2, "standard input");
        Assert.False(File.Exists(output));
    }

    [Theory]
    [InlineData("encrypt", "--user-password")]
    [InlineData("encrypt", "--owner-password")]
    [InlineData("decrypt", "--password")]
    public async Task StdinAndValueFlagsForTheSamePasswordConflict(string command, string flag)
    {
        var input = CreatePdf();
        var output = FilePath("password-conflict.pdf");

        AssertError(await RunAsync(command, "-i", input, "-o", output, flag, OWNER_PASSWORD, $"{flag}-stdin"),
            2, "cannot be combined");
        Assert.False(File.Exists(output));
    }

    [Theory]
    [InlineData("encrypt", "--user-password", "PDFPASSC_USER_PASSWORD", "")]
    [InlineData("encrypt", "--owner-password", "PDFPASSC_OWNER_PASSWORD", "  ")]
    [InlineData("decrypt", "--password", "PDFPASSC_PASSWORD", "  ")]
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
        Assert.Contains("encrypt", help.Stdout, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("decrypt", help.Stdout, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("--recovery", help.Stdout);
        Assert.Contains("watermark", help.Stdout, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("--opacity", help.Stdout);
        Assert.Empty(help.Stderr);

        var commandHelp = await RunAsync("encrypt", "--owner-password", OWNER_PASSWORD, "--help");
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

        AssertError(await RunAsync("encrypt", "--owner-password", OWNER_PASSWORD, "--user-password", USER_PASSWORD), 2,
            "--help");
        AssertError(await RunAsync("encrypt", "-i", "input.pdf", "-o", "output.pdf"), 2, "password");
        AssertError(await RunAsync("decrypt", "-i", "input.pdf", "-o", "output.pdf"), 2, "password");
        AssertError(await RunAsync("encrypt", "--unknown", WRONG_PASSWORD), 2, "--help");
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, null)]
    [InlineData(false, 35)]
    [InlineData(true, 65)]
    [InlineData(false, 0)]
    [InlineData(true, 100)]
    public async Task WatermarkIsDiagonalOnAllPagesAndPreservesOriginalContent(bool encrypt, int? opacityPercent)
    {
        var input = CreatePdf();
        var output = FilePath("dôverný dokument.pdf");

        string[] arguments = encrypt
            ? ["encrypt", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD, "--watermark", WATERMARK]
            : ["watermark", "-i", input, "-o", output, "--text", WATERMARK];
        if (opacityPercent is int percent)
        {
            arguments = [.. arguments, "--opacity", percent.ToString(CultureInfo.InvariantCulture)];
        }

        AssertSuccess(await RunAsync(arguments), output);

        using var reader = OpenReader(output, encrypt ? OWNER_PASSWORD : null);
        using var pdf = new PdfDocument(reader);
        Assert.Equal(encrypt, reader.IsEncrypted());
        AssertPdfContent(pdf, WATERMARK);
        for (var pageNumber = 1; pageNumber <= pdf.GetNumberOfPages(); pageNumber++)
        {
            var page = pdf.GetPage(pageNumber);
            var states = page.GetResources().GetPdfObject().GetAsDictionary(PdfName.ExtGState);
            var fillOpacities = states?.KeySet()
                .Select(key => states.GetAsDictionary(key).GetAsNumber(PdfName.ca)?.FloatValue() ?? 1f) ?? [];
            Assert.All(fillOpacities.DefaultIfEmpty(1f), opacity => Assert.Equal((opacityPercent ?? 20) / 100f, opacity, 3));
            var watermark = new WatermarkListener();
            new PdfCanvasProcessor(watermark).ProcessPageContent(page);
            var baseline = Assert.Single(watermark.Baselines);
            var start = baseline.GetStartPoint();
            var end = baseline.GetEndPoint();
            var dx = end.Get(Vector.I1) - start.Get(Vector.I1);
            var dy = end.Get(Vector.I2) - start.Get(Vector.I2);
            var size = page.GetCropBox();
            var width = size.GetWidth();
            var height = size.GetHeight();
            var diagonal = MathF.Sqrt(width * width + height * height);
            var angle = page.GetRotation() == 90 ? MathF.Atan2(width, height) + MathF.PI / 2 : MathF.Atan2(height, width);
            var cos = MathF.Cos(angle);
            var sin = MathF.Sin(angle);
            Assert.InRange(dx - 0.7f * diagonal * cos, -0.1f, 0.1f);
            Assert.InRange(dy - 0.7f * diagonal * sin, -0.1f, 0.1f);

            var offsetX = (start.Get(Vector.I1) + end.Get(Vector.I1) - size.GetLeft() - size.GetRight()) / 2;
            var offsetY = (start.Get(Vector.I2) + end.Get(Vector.I2) - size.GetBottom() - size.GetTop()) / 2;
            Assert.InRange(offsetX * cos + offsetY * sin, -0.1f, 0.1f);
        }

        AssertPlainPdf(input);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WatermarkAndEncryptRejectEncryptedInputEvenWhenItOpensWithoutPassword(bool hasUserPassword)
    {
        var input = CreateProtectedPdf(hasUserPassword ? USER_PASSWORD : null);
        var output = FilePath("unexpected-output.pdf");

        AssertError(await RunAsync("watermark", "-i", input, "-o", output, "--text", WATERMARK), 1, "encrypt");
        AssertError(await RunAsync("encrypt", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD), 1,
            "encrypt");
        Assert.False(File.Exists(output));
    }

    [Fact]
    public async Task EmptyOrWhitespaceWatermarkTextIsInvalid()
    {
        var input = CreatePdf();
        var output = FilePath("blank-watermark.pdf");

        AssertError(await RunAsync("watermark", "-i", input, "-o", output, "--text", ""), 2, "text");
        AssertError(await RunAsync("encrypt", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD,
            "--watermark", "  "), 2, "watermark");
        Assert.False(File.Exists(output));
    }

    [Fact]
    public async Task EncryptRejectsOpacityWithoutWatermark()
    {
        var input = CreatePdf();
        var output = FilePath("opacity-without-watermark.pdf");

        AssertError(await RunAsync("encrypt", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD,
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
        AssertError(await RunAsync("encrypt", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD,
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
    [InlineData("encrypt", "--owner-password", OWNER_PASSWORD)]
    [InlineData("decrypt", "--password", OWNER_PASSWORD)]
    [InlineData("watermark", "--text", WATERMARK)]
    public async Task ExistingOutputRequiresForce(string command, string option, string value)
    {
        var input = command == "decrypt" ? CreateProtectedPdf(USER_PASSWORD) : CreatePdf();
        var output = FilePath("existing.pdf");
        byte[] previous = [1, 2, 3];
        File.WriteAllBytes(output, previous);

        AssertError(await RunAsync(command, "-i", input, "-o", output, option, value), 1, "--force");
        Assert.Equal(previous, File.ReadAllBytes(output));
        AssertSuccess(await RunAsync(command, "-i", input, "-o", output, option, value, "--force"), output);

        if (command == "encrypt")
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
    public async Task ForcedDecryptionPreservesTheDestinationAccessList(bool protectedAccessList)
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

        AssertSuccess(await RunAsync("decrypt", "-i", input, "-o", output.FullName, "--password", OWNER_PASSWORD,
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

    [Fact]
    public async Task MalformedPdfLeavesExistingDestinationAndNoTemporaryOutput()
    {
        var malformed = FilePath("malformed.pdf");
        var output = FilePath("existing.pdf");
        File.WriteAllText(malformed, "%PDF-1.7\n1 0 obj\n<< /Type /Catalog >>\nendobj\n%%EOF\n");
        byte[] previous = [4, 5, 6];
        File.WriteAllBytes(output, previous);
        var filesBefore = Directory.GetFileSystemEntries(directory.FullName).Order().ToArray();

        AssertError(await RunAsync("encrypt", "-i", malformed, "-o", output, "--owner-password", OWNER_PASSWORD,
            "--force"), 1);
        Assert.Equal(previous, File.ReadAllBytes(output));
        Assert.Equal(filesBefore, Directory.GetFileSystemEntries(directory.FullName).Order().ToArray());
    }

    [Fact]
    public void CoreEncryptPreservesExistingOutputWhenInputIsMalformed()
    {
        var input = FilePath("malformed.pdf");
        var output = FilePath("existing.pdf");
        File.WriteAllText(input, "%PDF-1.7\n1 0 obj\n<< /Type /Catalog >>\nendobj\n%%EOF\n");
        byte[] previous = [4, 5, 6];
        File.WriteAllBytes(output, previous);
        var original = File.ReadAllBytes(input);
        var filesBefore = Directory.GetFileSystemEntries(directory.FullName).Order().ToArray();

        Assert.ThrowsAny<Exception>(() => PdfUtils.WriteEncryptedPdf(input, output, new WriterProperties(), ""));
        Assert.Equal(previous, File.ReadAllBytes(output));
        Assert.Equal(original, File.ReadAllBytes(input));
        Assert.Equal(filesBefore, Directory.GetFileSystemEntries(directory.FullName).Order().ToArray());
    }

    [Fact]
    public void CoreRejectsInvalidInputBeforeOpeningTheOutput()
    {
        var plain = CreatePdf();
        var ownerOnly = CreateProtectedPdf(userPassword: null);
        var output = FilePath(Path.Combine("missing", "output.pdf"));

        Assert.Throws<PdfInputException>(() => PdfUtils.WriteDecryptedPdf(plain, output, OWNER_PASSWORD));
        Assert.Throws<PdfInputException>(() => PdfUtils.WriteEncryptedPdf(ownerOnly, output, new WriterProperties(), ""));
        Assert.Throws<BadPasswordException>(() => PdfUtils.WriteDecryptedPdf(ownerOnly, output, WRONG_PASSWORD));
    }

    [Fact]
    public void CoreDistinguishesEncryptionFromAnOpenPasswordRequirement()
    {
        Assert.Equal(PdfEncryptionStatus.Unencrypted, PdfUtils.GetEncryption(CreatePdf()));
        Assert.Equal(PdfEncryptionStatus.EncryptedWithoutOpenPassword,
            PdfUtils.GetEncryption(CreateProtectedPdf(userPassword: null)));
        Assert.Equal(PdfEncryptionStatus.OpenPasswordRequired, PdfUtils.GetEncryption(CreateProtectedPdf(USER_PASSWORD)));
    }

    [Fact]
    public void WriterFailurePreservesExistingOutputAndCleansUpTemporaryOutput()
    {
        var input = CreatePdf();
        var output = FilePath("existing.pdf");
        byte[] previous = [4, 5, 6];
        File.WriteAllBytes(output, previous);
        var original = File.ReadAllBytes(input);
        var filesBefore = Directory.GetFileSystemEntries(directory.FullName).Order().ToArray();

        // iText rejects this setting when it initializes the encryption writer.
        var properties = new WriterProperties().SetStandardEncryption(null, Encoding.UTF8.GetBytes(OWNER_PASSWORD),
            0, 7);

        Assert.Throws<PdfException>(() => PdfUtils.WriteEncryptedPdf(input, output, properties, ""));
        Assert.Equal(previous, File.ReadAllBytes(output));
        Assert.Equal(original, File.ReadAllBytes(input));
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

        AssertError(await RunAsync("encrypt", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD,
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
            AssertError(await RunAsync("encrypt", "-i", input, "-o", output, "--owner-password", OWNER_PASSWORD,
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

    private string FilePath(string name) => Path.Combine(directory.FullName, name);

    private string CreatePdf(string name = "source document.pdf", WriterProperties? writerProperties = null)
    {
        var path = FilePath(name);
        using var writer = new PdfWriter(path, writerProperties ?? new WriterProperties());
        using var pdf = new PdfDocument(writer);
        var font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);
        for (var pageNumber = 1; pageNumber <= 2; pageNumber++)
        {
            var page = pdf.AddNewPage(PageSize.A4);
            if (pageNumber == 2)
            {
                page.SetRotation(90);
                page.SetCropBox(new Rectangle(20, 40, 500, 700));
            }

            var canvas = new PdfCanvas(page);
            canvas.BeginText().SetFontAndSize(font, 12).MoveText(50, 100)
                .ShowText($"Original content on page {pageNumber}").EndText();
            canvas.Release();
        }

        return path;
    }

    private string CreateProtectedPdf(string? userPassword)
    {
        var writerProperties = new WriterProperties().SetStandardEncryption(
            userPassword is null ? null : Encoding.UTF8.GetBytes(userPassword), Encoding.UTF8.GetBytes(OWNER_PASSWORD),
            0, EncryptionConstants.ENCRYPTION_AES_256);
        return CreatePdf("protected.pdf", writerProperties);
    }

    private static PdfReader OpenReader(string path, string? password) => new(path,
        new ReaderProperties().SetPassword(password is null ? null : Encoding.UTF8.GetBytes(password)));

    private static void AssertPlainPdf(string path, string? watermark = null)
    {
        using var reader = OpenReader(path, null);
        using var pdf = new PdfDocument(reader);
        Assert.False(reader.IsEncrypted());
        AssertPdfContent(pdf, watermark);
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

    private static void AssertPdfContent(PdfDocument pdf, string? watermark = null)
    {
        Assert.Equal(2, pdf.GetNumberOfPages());
        for (var pageNumber = 1; pageNumber <= 2; pageNumber++)
        {
            var page = pdf.GetPage(pageNumber);
            Assert.Equal(pageNumber == 2 ? 90 : 0, page.GetRotation());
            var text = PdfTextExtractor.GetTextFromPage(page);
            Assert.Contains($"Original content on page {pageNumber}", text);
            if (watermark is not null)
            {
                Assert.Contains(watermark, text);
            }
        }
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

    private sealed class WatermarkListener : IEventListener
    {
        public List<LineSegment> Baselines { get; } = [];

        public void EventOccurred(IEventData data, EventType type)
        {
            if (data is TextRenderInfo text && text.GetText() == WATERMARK)
            {
                var font = text.GetFont();
                Assert.True(font.IsEmbedded());
                Assert.EndsWith("NotoSans-Regular", font.GetFontProgram().GetFontNames().GetFontName());
                Baselines.Add(text.GetBaseline());
            }
        }

        public ICollection<EventType> GetSupportedEvents() => [EventType.RENDER_TEXT];
    }
}
