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

Startup reads an existing nonempty owner password and protects it before replacing the same Registry value with `REG_BINARY`. A later load unprotects that value for the same Windows user. The replacement needs one Registry write, and a per-user mutex serializes migration with saves from other PDFPass instances. New and updated passwords use the same protected format. Missing and empty values retain the existing default-password behavior.

A DPAPI unprotect failure is surfaced and the existing binary value is preserved. The credential remains tied to the Windows profile that protected it. Older PDFPass binaries expect a string at this key and may replace the protected value if run against the same profile. Existing Registry backups can still contain the original plaintext.

## Verification

The baseline locked restore and Release solution build succeeded with zero warnings and errors. The baseline Release test suite passed all 28 cases.

Both upper-bound regression cases failed on the original generator. The revised Release build passed locked restore and compiled with zero warnings and errors. All 48 tests passed. The added coverage exercises generator endpoints and the alphabet, Registry migration and reload, persistence of updated passwords, default creation, unreadable protected data, and CLI standard input through child processes.

Locked Windows x64 restores and local self-contained single-file builds succeeded for both executables. All 48 tests passed again with `PDFPASSC_EXE` pointing to the locally published CLI. The desktop app opened through its normal startup command and changed the existing owner-password Registry type from `REG_SZ` to `REG_BINARY`. The app was left open for manual testing. No automated desktop UI checks were run.

The CLI pipe was tested with child processes. The interactive PowerShell example remains unverified. Rider's inspection request stalled, so verification relied on the pinned SDK build and analyzers, tests, and diff review. The test lockfile incorporates the desktop project's existing dependencies through a project reference. Production package references and lockfiles are unchanged.

## PDF output safety

The output changes were checked against baseline `7ec3d10` with .NET SDK `10.0.404` and iText `9.8.1.1`.

| Finding | Baseline evidence | Disposition |
| --- | --- | --- |
| BUG-04 | The CLI checked whether the input was locked after constructing its stamping document. The desktop write methods opened the output before parsing and validating the input. A malformed PDF truncated an existing destination to zero bytes. An attempt to unlock a plain PDF with an unavailable output directory raised `DirectoryNotFoundException` before reporting the invalid input. | Core parses the input and checks whether the operation is appropriate and has full permissions before opening a temporary output file. |
| BUG-05 | The desktop passed the destination path directly to iText. It also asked twice before replacing an existing destination during unlocking. | Desktop lock and unlock use the shared Core write path and pass through the result of a single overwrite prompt. |
| ARCH-07 | The CLI staged its output and the desktop wrote directly. Both relied on separate path checks. | Core closes the PDF and keeps the original source open through publication. Both hosts use Infrastructure to compare normalized paths, stage output beside the destination, and move it into place using the caller's overwrite choice. Infrastructure removes the staging file on failure. |

`IsPdfReaderPasswordSet()` returned true when opening without a password raised `BadPasswordException`. Its two desktop callers treated that result as the lock status. The replacement probe classifies plain PDFs, locked PDFs that open without a password, and PDFs that require an open password. Both locked cases now select Unlock and use the unlocked filename suggestion. Unlocking continues to require full permissions. [iText reader implementation](https://raw.githubusercontent.com/itext/itext-dotnet/9.8.1.1/itext/itext.kernel/itext/kernel/pdf/PdfReader.cs) · [iText stamping permission check](https://raw.githubusercontent.com/itext/itext-dotnet/9.8.1.1/itext/itext.kernel/itext/kernel/pdf/PdfDocument.cs)

The baseline locked restore and Release build passed with zero warnings and errors. All 48 baseline tests passed in both Rider and the Release test run. The two regression tests above failed against the original implementation. After the changes, all 54 tests passed in both Rider and the Release test run. They cover incorrect and limited passwords, malformed PDFs, overwrite with and without `--force`, equivalent Windows paths, locked and read-only destinations, a writer initialization failure after staging, lock status detection, and the existing content and watermark checks. Failure tests verify destination bytes and temporary-file cleanup. A separate CLI run using a directory junction to address the source as its own destination exited with status 1, preserved the source hash, and left zero temporary files.

The Release desktop build passed nine scenarios in Windows Sandbox. The WinApp CLI was unavailable, so the guest ran direct Microsoft UI Automation from Windows PowerShell. Desktop locking produced a PDF the rebuilt CLI could unlock with the expected owner password. Desktop unlocking produced a valid clear PDF. An owner-password-only PDF exposed Unlock and generated an unlocked filename suggestion. The guest also checked wrong and limited passwords, equivalent paths, malformed input, declining overwrite, successful replacement after one confirmation, and a locked destination. Every scenario verified unchanged source hashes and checked for leftover staging files. The guest logs are in `obj/pdf-output-ui-verification/sandbox-result/`. A blank PDFPass window was left open in the guest for manual testing.

## Desktop architecture boundaries

The findings were checked against the PDF output safety worktree on Windows with .NET SDK `10.0.404` and iText `9.8.1.1`. That worktree was later committed as `1415dcb`.

| Finding | Baseline evidence | Disposition |
| --- | --- | --- |
| ARCH-01 | `MainPresenter.OnSettingsClick` constructed `FrmSettings`. Password prompts, confirmations, and file dialogs were already implemented in `FrmMain`. | `IMainView.ShowSettings()` lets the presenter ask the view to show Settings. `FrmMain` creates and disposes the owned modal dialog. The presenter refreshes the main view when the call returns. |
| ARCH-02 | The presenter cast its `IMainView` to `IWin32Window` to pass to Settings. | The WinForms view supplies its own window as the dialog owner. The presenter depends on `IMainView` for dialogs and view updates. |
| ARCH-03 | `Settings` mixed preference defaults, validation, and change notifications with Registry reads and writes. `OwnerPasswordStore` already handled DPAPI protection and coordinated migrations and saves. | `ISettingsStore` separates persistence from the preferences facade. `RegistrySettingsStore` uses the existing key, value names, and value types and delegates owner-password operations to `OwnerPasswordStore`. Desktop startup loads preferences for localization, and `FrmMain` performs the existing form-load refresh before calling the presenter. |
| ARCH-04 | `MainPresenter.ExecuteAfterSteps` started a configured process, opened the result via the shell, and invoked `explorer.exe /select`. | The presenter retains the action order and delegates launch, open, and reveal to an injected `IOutputShell`. `WindowsOutputShell` supplies the Windows behavior, including the existing Explorer selection and command argument handling. |
| ARCH-05 | `MainPresenter` and `PdfFileProcessor` independently translated the same saved desktop algorithm, metadata flag, and eight permission settings. The CLI separately built a writer using its fixed policy. | `DesktopLock` translates the preferences for both desktop callers. Core builds the writer and applies UTF-8 conversion and owner-password fallback for both executables. The CLI supplies AES-256 for the PDF and its metadata and zero optional permissions. |
| ARCH-06 | Settings returns before the presenter refreshes the view. Password confirmation and overwrite choices are consumed before document processing in the same event, including immediate locking at form load. WinForms supplies these choices through modal calls. | Retained the synchronous view contracts. Dialog completion is now owned by the view, which gives a future UI an explicit place to adapt these calls. Task wrappers around the current modal calls would still block the caller. A future asynchronous flow would need to define operation state, reentry, and cancellation around the awaited choices. |

The desktop entry point wires the WinForms view, PDF operations, and Windows shell adapter into the MVP flow. The presenter coordinates view events and processing. Preferences own defaults and persistence mapping. Core owns PDF writer setup and transformation, and Infrastructure owns output staging and publication. Replacing the WinForms view, the Registry and DPAPI provider, or the Windows shell implementation is deferred.

### Architecture verification

Locked restore and the baseline Release build passed with zero warnings and errors. The 54 baseline tests passed in Rider and Release. After the changes, locked restore and the Release build passed with zero warnings and errors, and all 58 tests passed in Rider and Release. The new cases cover Settings dialog delegation and refresh order, the post-processing shell calls in order, desktop AES-128 with clear metadata and selected permissions through both desktop callers, and compatibility with existing Registry values and DPAPI migration. CLI tests cover its lock algorithm and permissions, owner-only and user-only passwords, and the existing output safety checks.

The nine existing desktop regressions passed with locally published Release Windows x64 binaries and direct PowerShell UI Automation in one Windows Sandbox. In the same guest, a focused Settings rerun passed after correcting the harness's window filter. It verified that the dialog is owned by the main window, disables it while open, discards edits on Cancel, and persists saved preferences across application launches. The test restored the original guest preference. Logs are in `obj/architecture-ui-verification/sandbox-result/` as `sandbox-results.txt` and `settings-results.txt`. A separate desktop window launched through the normal development entry point was left open on the host for manual testing.

## References

- [Microsoft .NET exclusive random bounds](https://learn.microsoft.com/en-us/dotnet/api/system.random.next?view=net-10.0)
- [Microsoft .NET cryptographic integer selection](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.randomnumbergenerator.getint32?view=net-10.0)
- [Microsoft .NET cryptographic character selection](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.randomnumbergenerator.getstring?view=net-10.0)
- [Microsoft Windows DPAPI in .NET](https://learn.microsoft.com/en-us/dotnet/standard/security/how-to-use-data-protection)
- [Microsoft .NET Registry value types](https://learn.microsoft.com/en-us/dotnet/api/microsoft.win32.registry.setvalue?view=net-10.0)
- [Microsoft .NET redirected standard input](https://learn.microsoft.com/en-us/dotnet/api/system.console.isinputredirected?view=net-10.0)
