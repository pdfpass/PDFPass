# PDFPass password hardening

The findings were checked against baseline commit `982f2ac` on Windows with .NET SDK `10.0.404`.

| Finding | Baseline evidence | Disposition |
| --- | --- | --- |
| BUG-01 | `PdfUtils.GenerateRandomPassword` constructed `System.Random`. The desktop password generator and default owner password both called it. | Fixed. Length and characters are now drawn with `RandomNumberGenerator`. |
| BUG-02 | Character selection called `Next(0, PwChars.Length - 1)`. The upper bound is exclusive, so the final alphabet position was unreachable. The final character also appears earlier in the alphabet, so this reduced its selection weight. | Fixed. Selection uses the complete existing alphabet, including its repeated positions. |
| BUG-03 | Length selection called `Next(minLen, maxLen)`. For unequal bounds, the maximum was unreachable. The affected desktop ranges are 12–24 for generated user passwords and 20–25 for generated default owner passwords. | Fixed. The generator now includes both bounds and supports equal bounds. |
| SEC-01 | `Settings.Load` and `Settings.Save` wrote the owner password as `REG_SZ` at `HKCU\Software\PDFPASS\owner_password`. | Fixed. Windows DPAPI protects the value for the current Windows user. The desktop framework already provides `ProtectedData`. |
| SEC-02 | `pdfpassc` accepted literal passwords through `--user-password`, `--owner-password`, and `--password`. Literal command-line credentials can appear in process inspection and shell history. | Mitigated. Redirected UTF-8 standard input provides a path that keeps credentials out of the command line and process environment. The existing flags and environment fallbacks remain supported for compatibility. See [the CLI guide](../CLI-README.md). |

## Registry migration

Startup reads an existing nonempty owner password and protects it before replacing the same Registry value with `REG_BINARY`. A later load decrypts that value for the same Windows user. The replacement needs one Registry write, and a per-user mutex serializes migration with saves from other PDFPass instances. New and updated passwords use the same protected format. Missing and empty values retain the existing default-password behavior.

A DPAPI decryption failure is surfaced and the existing binary value is preserved. The credential remains tied to the Windows profile that protected it. Older PDFPass binaries expect a string at this key and may replace the protected value if run against the same profile. Existing Registry backups can still contain the original plaintext.

## Verification

The baseline locked restore and Release solution build succeeded with zero warnings and errors. The baseline Release test suite passed all 28 cases.

Both upper-bound regression cases failed on the original generator. The revised Release build passed locked restore and compiled with zero warnings and errors. All 48 tests passed. The added coverage exercises generator endpoints and the alphabet, Registry migration and reload, persistence of updated passwords, default creation, unreadable protected data, and CLI standard input through child processes.

Locked Windows x64 restores and local self-contained single-file builds succeeded for both executables. All 48 tests passed again with `PDFPASSC_EXE` pointing to the locally published CLI. The desktop app opened through its normal startup command and changed the existing owner-password Registry type from `REG_SZ` to `REG_BINARY`. The app was left open for manual testing. No automated desktop UI checks were run.

The CLI pipe was tested with child processes. The interactive PowerShell example remains unverified. Rider's inspection request stalled, so verification relied on the pinned SDK build and analyzers, tests, and diff review. The test lockfile incorporates the desktop project's existing dependencies through a project reference. Production package references and lockfiles are unchanged.

## PDF output safety

The output changes were checked against baseline `7ec3d10` with .NET SDK `10.0.404` and iText `9.8.1.1`.

| Finding | Baseline evidence | Disposition |
| --- | --- | --- |
| BUG-04 | The CLI checked input encryption after constructing its stamping document. The desktop write methods opened the output before parsing and validating the input. A malformed PDF truncated an existing destination to zero bytes. A plain PDF sent to decryption with an unavailable output directory raised `DirectoryNotFoundException` before reporting the invalid input. | Core parses the input and checks whether the operation is appropriate and has full permissions before opening a temporary output file. |
| BUG-05 | The desktop passed the destination path directly to iText. It also asked twice before replacing an existing destination during decryption. | Desktop encrypt and decrypt use the shared Core write path and pass through the result of a single overwrite prompt. |
| ARCH-07 | The CLI staged its output and the desktop wrote directly. Both relied on separate path checks. | Core writes to a new temporary file beside the destination, closes the PDF and stream, then moves the completed file into place using the caller's overwrite choice. It removes the temporary file on failure and keeps the original source open through the move. Both entry points use the same normalized path comparison. |

`IsPdfReaderPasswordSet()` returned true when opening without a password raised `BadPasswordException`. Its two desktop callers treated that result as the encryption state. The replacement probe classifies plain PDFs, encrypted PDFs that open without a password, and PDFs that require an open password. Both encrypted cases now select Decrypt and use the decrypted filename suggestion. Decryption continues to require full permissions. [iText reader implementation](https://raw.githubusercontent.com/itext/itext-dotnet/9.8.1.1/itext/itext.kernel/itext/kernel/pdf/PdfReader.cs) · [iText stamping permission check](https://raw.githubusercontent.com/itext/itext-dotnet/9.8.1.1/itext/itext.kernel/itext/kernel/pdf/PdfDocument.cs)

The baseline locked restore and Release build passed with zero warnings and errors. All 48 baseline tests passed in both Rider and the Release test run. The two regression tests above failed against the original implementation. After the changes, all 54 tests passed in both Rider and the Release test run. They cover incorrect and limited passwords, malformed PDFs, overwrite with and without `--force`, equivalent Windows paths, locked and read-only destinations, a writer initialization failure after staging, encryption detection, and the existing content and watermark checks. Failure tests verify destination bytes and temporary-file cleanup. A separate CLI run using a directory junction to address the source as its own destination exited with status 1, preserved the source hash, and left zero temporary files.

The Release desktop build passed nine scenarios in Windows Sandbox. The WinApp CLI was unavailable, so the guest ran direct Microsoft UI Automation from Windows PowerShell. Desktop encryption produced a PDF the rebuilt CLI could decrypt with the expected owner password. Desktop decryption produced a valid clear PDF. An owner-password-only PDF exposed Decrypt and generated a decrypted filename suggestion. The guest also checked wrong and limited passwords, equivalent paths, malformed input, declining overwrite, successful replacement after one confirmation, and a locked destination. Every scenario verified unchanged source hashes and checked for leftover staging files. The guest logs are in `obj/pdf-output-ui-verification/sandbox-result/`. A blank PDFPass window was left open in the guest for manual testing.

## References

- [Microsoft .NET exclusive random bounds](https://learn.microsoft.com/en-us/dotnet/api/system.random.next?view=net-10.0)
- [Microsoft .NET cryptographic integer selection](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.randomnumbergenerator.getint32?view=net-10.0)
- [Microsoft .NET cryptographic character selection](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.randomnumbergenerator.getstring?view=net-10.0)
- [Microsoft Windows DPAPI in .NET](https://learn.microsoft.com/en-us/dotnet/standard/security/how-to-use-data-protection)
- [Microsoft .NET Registry value types](https://learn.microsoft.com/en-us/dotnet/api/microsoft.win32.registry.setvalue?view=net-10.0)
- [Microsoft .NET redirected standard input](https://learn.microsoft.com/en-us/dotnet/api/system.console.isinputredirected?view=net-10.0)
