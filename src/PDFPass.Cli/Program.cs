using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CommandLine;
using iText.Kernel.Exceptions;
using iText.Kernel.Pdf;
using PDFPass.Infrastructure;
using PDFPass.Pdf;

namespace PDFPass.Cli;

internal static class Program
{
    private const int OPERATION_FAILED = 1;
    private const int INVALID_ARGUMENTS = 2;
    private const string STDIN_PASSWORD_REQUIRED =
        "Supply one non-blank UTF-8 line on redirected standard input for each password-stdin option.";

    private const string HELP = """
        Usage:
          pdfpassc lock -i <input> -o <output> [--user-password <password> | --user-password-stdin] [--owner-password <password> | --owner-password-stdin] [--watermark <text> [--opacity <percent>]] [--force]
          pdfpassc unlock -i <input> -o <output> [--recovery] [--password <password> | --password-stdin] [--force]
          pdfpassc watermark -i <input> -o <output> --text <text> [--opacity <percent>] [--force]
          pdfpassc --help | --version

        -i and -o can also be written as --input and --output.
        Password fallbacks: PDFPASSC_USER_PASSWORD, PDFPASSC_OWNER_PASSWORD, PDFPASSC_PASSWORD.
        Lock requires at least one password. Unlock requires the owner password.
        With --recovery, use the open password or omit it if the PDF opens without one.
        Stdin options read one UTF-8 line from redirected input per password (user first, then owner).
        Each stdin option overrides its matching environment fallback and conflicts with its matching value flag.
        Password flags may expose values in shell history and process listings.
        --opacity sets watermark opacity as a whole number from 0 to 100 (default: 20).
        Use --force to replace an existing destination.
        """;

    private static int Main(string[] args)
    {
        var pdf = new PdfUtils(new PdfFileSystem());
        Console.OutputEncoding = Encoding.UTF8;
        if (args.Length != 0 && (args[0] == "--help" ||
            (args[0] is "lock" or "unlock" or "watermark" &&
             args.Skip(1).TakeWhile(argument => argument != "--").Contains("--help"))))
        {
            return ShowHelp();
        }

        // The parser's default diagnostics can include unrecognized arguments verbatim.
        using var parser = new Parser(settings => settings.HelpWriter = null);
        return parser.ParseArguments<LockOptions, UnlockOptions, WatermarkOptions>(args)
            .MapResult<LockOptions, UnlockOptions, WatermarkOptions, int>(
                options => Lock(options, pdf), options => Unlock(options, pdf), options => Watermark(options, pdf),
                HandleParseErrors);
    }

    private static int HandleParseErrors(IEnumerable<Error> errors)
    {
        if (errors.Any(error => error.Tag is ErrorType.HelpRequestedError or ErrorType.HelpVerbRequestedError))
        {
            return ShowHelp();
        }

        if (errors.Any(error => error.Tag == ErrorType.VersionRequestedError))
        {
            Console.WriteLine(typeof(Program).Assembly.GetName().Version);
            return 0;
        }

        return Error("Invalid command or options. Run pdfpassc --help for usage.", INVALID_ARGUMENTS);
    }

    private static int ShowHelp()
    {
        Console.WriteLine(HELP);
        return 0;
    }

    private static int Lock(LockOptions options, PdfUtils pdf)
    {
        if ((options.UserPasswordStdin && options.UserPassword is not null) ||
            (options.OwnerPasswordStdin && options.OwnerPassword is not null))
        {
            return Error("A password-stdin option cannot be combined with its matching password value flag.",
                INVALID_ARGUMENTS);
        }

        var stdinPasswords = ReadStdinPasswords((options.UserPasswordStdin ? 1 : 0) +
                                                (options.OwnerPasswordStdin ? 1 : 0));
        if (stdinPasswords is null)
        {
            return Error(STDIN_PASSWORD_REQUIRED, INVALID_ARGUMENTS);
        }

        var user = options.UserPasswordStdin
            ? stdinPasswords[0]
            : options.UserPassword ?? Environment.GetEnvironmentVariable("PDFPASSC_USER_PASSWORD");
        var owner = options.OwnerPasswordStdin
            ? stdinPasswords[^1]
            : options.OwnerPassword ?? Environment.GetEnvironmentVariable("PDFPASSC_OWNER_PASSWORD");
        if ((user is null && owner is null) || (user is not null && string.IsNullOrWhiteSpace(user)) ||
            (owner is not null && string.IsNullOrWhiteSpace(owner)))
        {
            return Error("Supply at least one password and ensure every supplied password contains a non-whitespace character.",
                INVALID_ARGUMENTS);
        }

        if (options.Watermark is not null && string.IsNullOrWhiteSpace(options.Watermark))
        {
            return Error("--watermark requires non-blank text.", INVALID_ARGUMENTS);
        }

        if (options.OpacityPercent.HasValue && options.Watermark is null)
        {
            return Error("--opacity requires --watermark when locking.", INVALID_ARGUMENTS);
        }

        if (options.OpacityPercent is < 0 or > 100)
        {
            return Error("--opacity must be a whole number from 0 to 100.", INVALID_ARGUMENTS);
        }

        var writer = PdfUtils.CreateLockWriterProperties(user, owner, 0, EncryptionConstants.ENCRYPTION_AES_256);
        return WriteOutput(options, pdf, (input, output) =>
            pdf.WriteLockedPdf(input, output, writer, options.Watermark, options.OpacityPercent / 100f,
                options.Force));
    }

    private static int Unlock(UnlockOptions options, PdfUtils pdf)
    {
        var password = options.Password ?? Environment.GetEnvironmentVariable("PDFPASSC_PASSWORD");
        if (options.PasswordStdin)
        {
            if (options.Password is not null)
            {
                return Error("--password-stdin cannot be combined with --password.", INVALID_ARGUMENTS);
            }

            var stdinPasswords = ReadStdinPasswords(1, allowBlank: options.Recovery);
            if (stdinPasswords is null)
            {
                return Error(options.Recovery
                    ? "Supply one UTF-8 line on redirected standard input for --password-stdin."
                    : STDIN_PASSWORD_REQUIRED, INVALID_ARGUMENTS);
            }

            password = stdinPasswords[0];
        }

        if (options.Recovery)
        {
            return WriteOutput(options, pdf, (input, output) =>
                pdf.WriteRecoveredPdf(input, output, password ?? string.Empty, options.Force));
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            return Error("Supply a non-blank owner password via --password or PDFPASSC_PASSWORD.", INVALID_ARGUMENTS);
        }

        return WriteOutput(options, pdf, (input, output) => pdf.WriteUnlockedPdf(input, output, password, options.Force));
    }

    private static string[]? ReadStdinPasswords(int count, bool allowBlank = false)
    {
        if (count == 0)
        {
            return [];
        }

        if (!Console.IsInputRedirected)
        {
            return null;
        }

        try
        {
            using var reader = new StreamReader(Console.OpenStandardInput(),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true),
                detectEncodingFromByteOrderMarks: false);
            var passwords = new string[count];
            for (var index = 0; index < count; index++)
            {
                var password = reader.ReadLine();
                if (password is null || (!allowBlank && string.IsNullOrWhiteSpace(password)))
                {
                    return null;
                }

                passwords[index] = password;
            }

            return passwords;
        }
        catch (Exception ex) when (ex is IOException or DecoderFallbackException)
        {
            return null;
        }
    }

    private static int Watermark(WatermarkOptions options, PdfUtils pdf)
    {
        if (string.IsNullOrWhiteSpace(options.Text))
        {
            return Error("--text requires non-blank watermark text.", INVALID_ARGUMENTS);
        }

        if (options.OpacityPercent is < 0 or > 100)
        {
            return Error("--opacity must be a whole number from 0 to 100.", INVALID_ARGUMENTS);
        }

        return WriteOutput(options, pdf, (input, output) =>
            pdf.WriteWatermarkedPdf(input, output, options.Text, options.OpacityPercent / 100f, options.Force));
    }

    private static int WriteOutput(FileOptions options, PdfUtils pdf, Action<string, string> writePdf)
    {
        string input;
        string output;
        try
        {
            input = Path.GetFullPath(options.Input);
            output = Path.GetFullPath(options.Output);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
        {
            return Error("Provide valid paths for --input and --output.", INVALID_ARGUMENTS);
        }
        catch (PathTooLongException)
        {
            return Error("The input or output path is too long.");
        }

        if (pdf.AreEquivalentPaths(input, output))
        {
            return Error("Input and output must be different paths.", INVALID_ARGUMENTS);
        }

        if (!File.Exists(input))
        {
            return Error("The input file does not exist or cannot be accessed. Check --input.");
        }

        var directory = Path.GetDirectoryName(output);
        if (!Directory.Exists(directory))
        {
            return Error("The output directory does not exist or cannot be accessed. Check --output.");
        }

        if (!options.Force && File.Exists(output))
        {
            return Error("The output file already exists. Choose another path or use --force.");
        }

        try
        {
            writePdf(input, output);
        }
        catch (BadPasswordException)
        {
            return Error(options switch
            {
                UnlockOptions { Recovery: true, PasswordStdin: true } =>
                    "The PDF requires its correct open password. Check the password supplied on standard input.",
                UnlockOptions { Recovery: true } =>
                    "The PDF requires its correct open password. Check --password or PDFPASSC_PASSWORD.",
                UnlockOptions { PasswordStdin: true } =>
                    "The PDF requires its correct owner password. Check the password supplied on standard input.",
                UnlockOptions => "The PDF requires its correct owner password. Check --password or PDFPASSC_PASSWORD.",
                _ => "The input PDF is locked. Unlock it before locking or watermarking it."
            });
        }
        catch (PdfInputException ex)
        {
            return Error(ex.Message);
        }
        catch (IOException) when (!options.Force && File.Exists(output))
        {
            return Error("The output file already exists. Choose another path or use --force.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Error("Could not read the input or write the output. Check file access, locks, and free space.");
        }
        catch (Exception)
        {
            return Error("Could not process the PDF. Check that the input is a valid PDF and can be opened.");
        }

        Console.WriteLine(output);
        return 0;
    }

    private static int Error(string message, int exitCode = OPERATION_FAILED)
    {
        Console.Error.WriteLine(message);
        return exitCode;
    }
}
