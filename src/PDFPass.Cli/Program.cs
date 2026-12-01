using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CommandLine;
using iText.Kernel.Exceptions;
using iText.Kernel.Pdf;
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
          pdfpassc encrypt -i <input> -o <output> [--user-password <password> | --user-password-stdin] [--owner-password <password> | --owner-password-stdin] [--watermark <text> [--opacity <percent>]] [--force]
          pdfpassc decrypt -i <input> -o <output> [--password <owner-password> | --password-stdin] [--force]
          pdfpassc watermark -i <input> -o <output> --text <text> [--opacity <percent>] [--force]
          pdfpassc --help | --version

        -i and -o can also be written as --input and --output.
        Password fallbacks: PDFPASSC_USER_PASSWORD, PDFPASSC_OWNER_PASSWORD, PDFPASSC_PASSWORD.
        Encrypt requires at least one password. Decrypt requires the owner password.
        Stdin options read one UTF-8 line from redirected input per password (user first, then owner).
        Each stdin option overrides its matching environment fallback and conflicts with its matching value flag.
        Password flags may expose values in shell history and process listings.
        --opacity sets watermark opacity as a whole number from 0 to 100 (default: 20).
        Use --force to replace an existing destination.
        """;

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        if (args.Length != 0 && (args[0] == "--help" ||
            (args[0] is "encrypt" or "decrypt" or "watermark" &&
             args.Skip(1).TakeWhile(argument => argument != "--").Contains("--help"))))
        {
            return ShowHelp();
        }

        // The parser's default diagnostics can include unrecognized arguments verbatim.
        using var parser = new Parser(settings => settings.HelpWriter = null);
        return parser.ParseArguments<EncryptOptions, DecryptOptions, WatermarkOptions>(args)
            .MapResult<EncryptOptions, DecryptOptions, WatermarkOptions, int>(Encrypt, Decrypt, Watermark, HandleParseErrors);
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

    private static int Encrypt(EncryptOptions options)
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
            return Error("--opacity requires --watermark when encrypting.", INVALID_ARGUMENTS);
        }

        if (options.OpacityPercent is < 0 or > 100)
        {
            return Error("--opacity must be a whole number from 0 to 100.", INVALID_ARGUMENTS);
        }

        var writer = new WriterProperties().SetStandardEncryption(
            user is null ? null : Encoding.UTF8.GetBytes(user), Encoding.UTF8.GetBytes((owner ?? user)!),
            0, EncryptionConstants.ENCRYPTION_AES_256);
        return WriteOutput(options, (input, output) =>
            PdfUtils.WriteFromUnencryptedPdf(input, output, writer, options.Watermark, options.OpacityPercent / 100f));
    }

    private static int Decrypt(DecryptOptions options)
    {
        var password = options.Password ?? Environment.GetEnvironmentVariable("PDFPASSC_PASSWORD");
        if (options.PasswordStdin)
        {
            if (options.Password is not null)
            {
                return Error("--password-stdin cannot be combined with --password.", INVALID_ARGUMENTS);
            }

            var stdinPasswords = ReadStdinPasswords(1);
            if (stdinPasswords is null)
            {
                return Error(STDIN_PASSWORD_REQUIRED, INVALID_ARGUMENTS);
            }

            password = stdinPasswords[0];
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            return Error("Supply a non-blank owner password via --password or PDFPASSC_PASSWORD.", INVALID_ARGUMENTS);
        }

        return WriteOutput(options, (input, output) => PdfUtils.WriteDecryptedPdf(input, output, password));
    }

    private static string[]? ReadStdinPasswords(int count)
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
                if (string.IsNullOrWhiteSpace(password))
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

    private static int Watermark(WatermarkOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Text))
        {
            return Error("--text requires non-blank watermark text.", INVALID_ARGUMENTS);
        }

        if (options.OpacityPercent is < 0 or > 100)
        {
            return Error("--opacity must be a whole number from 0 to 100.", INVALID_ARGUMENTS);
        }

        return WriteOutput(options, (input, output) =>
            PdfUtils.WriteFromUnencryptedPdf(input, output, new WriterProperties(), options.Text, options.OpacityPercent / 100f));
    }

    private static int WriteOutput(FileOptions options, Action<string, Stream> writePdf)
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
            return Error("Provide valid Windows paths for --input and --output.", INVALID_ARGUMENTS);
        }
        catch (PathTooLongException)
        {
            return Error("The input or output path is too long.");
        }

        if (string.Equals(ComparablePath(input), ComparablePath(output), StringComparison.OrdinalIgnoreCase))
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
            var tempPath = Path.Combine(directory, $".pdfpassc-{Guid.NewGuid():N}.tmp");
            var temp = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (temp)
                {
                    writePdf(input, temp);
                }

                File.Move(tempPath, output, options.Force);
                tempPath = null;
            }
            finally
            {
                if (tempPath is not null)
                {
                    File.Delete(tempPath);
                }
            }
        }
        catch (BadPasswordException)
        {
            return Error(options switch
            {
                DecryptOptions { PasswordStdin: true } =>
                    "The PDF requires its correct owner password. Check the password supplied on standard input.",
                DecryptOptions => "The PDF requires its correct owner password. Check --password or PDFPASSC_PASSWORD.",
                _ => "The input PDF is encrypted. Decrypt it before encrypting or watermarking it."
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

    private static string ComparablePath(string path)
    {
        if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase))
        {
            return @"\\" + path[8..];
        }

        if (path.Length >= 7 && path[5] == ':' && path[6] == '\\' &&
            (path.StartsWith(@"\\?\", StringComparison.Ordinal) || path.StartsWith(@"\\.\", StringComparison.Ordinal)))
        {
            return path[4..];
        }

        return path;
    }

    private static int Error(string message, int exitCode = OPERATION_FAILED)
    {
        Console.Error.WriteLine(message);
        return exitCode;
    }
}
