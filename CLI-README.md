# PDFPass command-line guide

`pdfpassc.exe` encrypts, decrypts, recovers, and watermarks PDFs from scripts and terminals. It processes one input file per invocation and runs without prompts or a graphical window.

## Get started

The Windows x64 portable ZIP and installer both include `pdfpassc.exe` beside `PDFPass.exe`. The release is self-contained and includes the .NET runtime. Download it from [pdfpass.app](https://pdfpass.app).

With the .NET 10 SDK, you can also build the CLI from source with `dotnet build src/PDFPass.Cli/PDFPass.Cli.csproj` and run it with `dotnet src/PDFPass.Cli/bin/Debug/net10.0/pdfpassc.dll --help`. Watermarking uses the bundled [Noto Sans Regular font](https://github.com/notofonts/latin-greek-cyrillic/releases/tag/NotoSans-v2.015) and requires no installed font.

Open PowerShell in the folder containing the executable and run:

```powershell
.\pdfpassc.exe --help
.\pdfpassc.exe --version
```

From another directory, use the executable's full path. In PowerShell, use `&` to invoke a quoted path, for example `& 'C:\Tools\PDFPass\pdfpassc.exe' --version`.

## Command reference

```text
pdfpassc.exe encrypt -i <input> -o <output> [--user-password <password> | --user-password-stdin] [--owner-password <password> | --owner-password-stdin] [--watermark <text> [--opacity <percent>]] [--force]
pdfpassc.exe decrypt -i <input> -o <output> [--recovery] [--password <password> | --password-stdin] [--force]
pdfpassc.exe watermark -i <input> -o <output> --text <text> [--opacity <percent>] [--force]
```

- `-i` and `-o` are required for each operation. Use `--input` and `--output` for their long forms.
- Relative paths resolve from the current working directory. Quote paths containing spaces and create the output directory before running the command.
- Use different input and output files. An existing destination is protected by default. Add `--force` to replace it. PDFPass stages the result in the destination directory and carries forward the existing destination's Windows access rules and EFS protection when replacing it.
- `--opacity` accepts a whole number from 0 (invisible) to 100 (fully opaque) and defaults to 20. Use it with `watermark --text` or `encrypt --watermark`.

### Encrypt

`encrypt` takes an unencrypted PDF. It uses AES-256, encrypts document metadata, and grants no optional PDF permissions. Supply at least one password.

| Passwords supplied | What the recipient needs | What `decrypt` needs |
| --- | --- | --- |
| User and owner | The user password opens the PDF with restricted permissions. | The owner password |
| Owner only | The PDF opens without a password, with restricted permissions. | The owner password |
| User only | The user password opens the PDF with full permissions because it also serves as the owner password. | The same password |

Set `PDFPASSC_OWNER_PASSWORD` in the process environment before running this example. With only that variable set, recipients can open the PDF without a password. Set `PDFPASSC_USER_PASSWORD` as well to require a password to open it.

```powershell
.\pdfpassc.exe encrypt -i 'Original document.pdf' -o 'Encrypted document.pdf' --watermark 'Internal use' --opacity 35
```

Omit `--watermark` for encryption alone.

### Decrypt

`decrypt` takes an encrypted PDF and writes an unencrypted copy. Standard decryption requires the owner password.

With `PDFPASSC_PASSWORD` set to the owner password:

```powershell
.\pdfpassc.exe decrypt --input 'Encrypted document.pdf' --output 'Restored document.pdf'
```

### Recovery mode

`decrypt --recovery` matches the desktop Recovery mode. It writes an unencrypted copy using any password that opens the PDF, including a user password with restricted permissions. The source PDF is preserved.

```powershell
.\pdfpassc.exe decrypt --recovery -i 'Encrypted document.pdf' -o 'Recovered document.pdf' --password 'example-user'
```

If the PDF opens without a password, omit the password options and leave `PDFPASSC_PASSWORD` unset.

### Watermark

`watermark` adds centered text from bottom left to top right on every page of an unencrypted PDF and writes an unencrypted copy. The text width is 70% of the visible page diagonal. To watermark and encrypt in one invocation, use `encrypt --watermark <text>`. For an already encrypted PDF, decrypt it first.

```powershell
.\pdfpassc.exe watermark -i 'Original document.pdf' -o 'Watermarked document.pdf' --text 'Dôverné' --opacity 35
```

## Passwords and automation

Pipe passwords to a standard-input option to keep them out of the command line and process environment. Password value flags can expose values in shell history and process listings. If your secret manager or CI runner uses environment variables, inject only the variables the job needs.

| Command | Standard-input option | Value flag | Environment fallback |
| --- | --- | --- | --- |
| `encrypt` | `--user-password-stdin` | `--user-password` | `PDFPASSC_USER_PASSWORD` |
| `encrypt` | `--owner-password-stdin` | `--owner-password` | `PDFPASSC_OWNER_PASSWORD` |
| `decrypt` | `--password-stdin` | `--password` | `PDFPASSC_PASSWORD` |

Either option overrides its matching environment variable. Combining a standard-input option with its matching value flag is an error. Omit optional flags and leave unused variables unset. Watermark text and passwords for encryption and standard decryption must contain at least one non-whitespace character. Recovery mode accepts empty and whitespace-only passwords.

Standard input takes one UTF-8 line per selected password. Send the user password first when selecting both encryption options, regardless of command-line order. Leading and trailing spaces are kept. Blank lines are accepted in recovery mode. Missing lines and invalid UTF-8 always cause an error. The CLI requires redirected input for these options and does not prompt.

In PowerShell 7.2 or later, use a masked prompt and pipe the result to the CLI.

```powershell
(Read-Host -MaskInput 'Owner password') | .\pdfpassc.exe decrypt -i 'Encrypted document.pdf' -o 'Restored document.pdf' --password-stdin
```

On success, a file operation writes the absolute output path to stdout. Help and version also go to stdout. Error messages go to stderr. Check the exit code before consuming the output path.

| Exit code | Meaning | What to check on failure |
| --- | --- | --- |
| `0` | Operation, help, or version succeeded. | |
| `1` | The operation failed. | Read stderr. Check the password for the selected mode, the input PDF's encryption state, and whether you can write to the output directory. If the destination already exists, choose another path or add `--force` to replace it. |
| `2` | Invalid command or arguments. | Run `--help`. Check for missing options, blank passwords or watermark text, and matching input and output paths. |

Run this PowerShell script from the directory containing the executable and input PDF, with `PDFPASSC_OWNER_PASSWORD` supplied by the runner. The script captures stdout and propagates the CLI's exit code on failure.

```powershell
$outputPath = & '.\pdfpassc.exe' encrypt -i '.\Original document.pdf' -o '.\Encrypted document.pdf'
$code = $LASTEXITCODE
if ($code -ne 0) {
    exit $code
}
Write-Output $outputPath
```
