# Working on PDFPass

## Architecture and portability

- **Core** (`src/PDFPass.Core/`, `net10.0`) owns shared PDF locking, unlocking, watermarking, password generation, and input validation in `PdfUtils.cs`. It uses `IPdfFileSystem` for path comparison and staged output. Core has no project references.
- **Infrastructure** (`src/PDFPass.Infrastructure/`, `net10.0`) implements Core's filesystem contract for the CLI and WinForms. It owns filesystem OS detection, Windows path normalization, Windows ACL and EFS handling, Unix file modes, and staged output publication and cleanup.
- **Presentation** (`src/PDFPass.Presentation/`, `net10.0`) references Core. It owns desktop workflows, output naming, dialog sequencing, localization, and preference defaults. Reuse `Main/MainPresenter.cs` and `Pdf/DesktopLock.cs` for shared workflow and desktop lock settings. Keep view, dialog, shell, and settings interactions behind `IMainView`, `IMainDialogs`, `IOutputShell`, `ISettingsStore`, and `ISecretStore`.
- **WinForms host** (`src/PDFPass/`, `net10.0-windows`) references Presentation, Core, and Infrastructure. `Program.cs` wires `Main/FrmMain.cs` to the presenter and supplies its PDF operations and Windows adapters. Keep GUI framework dependencies and desktop OS integration here, including controls, native dialogs, clipboard, the Windows shell, Registry, and DPAPI.
- **CLI** (`src/PDFPass.Cli/`, `net10.0`) references Core and Infrastructure and links the shared `Properties/AssemblyInfo.cs` source for version metadata. Keep command parsing, password input, output, and exit codes in the CLI. Keep CLI operations noninteractive and independent of the desktop runtime.

Keep Core, Infrastructure, Presentation, and CLI on platform-neutral targets with portable dependencies. The `win-x64` RID is used for release packaging. Keep OS detection, native calls, and platform-specific filesystem APIs out of Core. Compose `new PdfUtils(new PdfFileSystem())` at each host boundary. Reuse Core for PDF operations across entry points and Presentation for workflow rules across desktop hosts.

Create and load a `SettingsState` for each desktop host. Pass it explicitly to `MainPresenter`, the preferences UI, and `PdfFileProcessor` when using the synchronous processor. Keep the preference names, defaults, and persisted numeric values of `LockAlgorithm` compatible with existing JSON settings and Registry migration.

### Dialog contracts

Preserve the `Task`-based `IMainDialogs` API. Await dialog completion before refreshing views, writing files, or continuing the workflow. Warning and overwrite dialogs return `true` for Yes. Password prompts return `null` on cancellation and honor `allowPasswordReveal`. Keep WinForms modal dialogs on the UI thread and complete their tasks after the dialogs close. Await presenter calls in UI event handlers and reserve `async void` for those handlers.

## Find the code

- **Desktop** — Start with `src/PDFPass.Presentation/Main/MainPresenter.cs` for workflow changes and the corresponding feature folder in `src/PDFPass/` for UI changes. Keep WinForms forms paired with their designer and resource files. Shared strings live in `src/PDFPass.Presentation/Resources/`. Preserve `<RootNamespace>PDFPass</RootNamespace>` in `PDFPass.Presentation.csproj` so `LocalizationService` resolves `PDFPass.Resources.Strings`. Inject a localization instance per desktop host. Keep `src/PDFPass/Properties/AssemblyInfo.cs` intact for the linked CLI build.
- **Preferences** — Start with `SettingsState.cs`, `SettingsPreferences.cs`, and `JsonSettingsStore.cs` under `src/PDFPass.Presentation/Preferences/`. Persist ordinary preferences in the versioned `LocalApplicationData/PDFPass/settings.json` file using the shared write lock and atomic replacement. Keep the owner password behind `ISecretStore` and out of the persistence model. WinForms uses current-user DPAPI in a separate binary file. `LegacyRegistrySettings.cs` imports the old preferences and password from `HKCU\Software\PDFPASS` read-only and records completion after verification. Preserve the legacy values until the owner explicitly approves deletion. Keep Registry use limited to migration and Windows shell and installer integration.
- **PDF processing** — Trace `MainPresenter` and `src/PDFPass.Cli/Program.cs` into `PdfUtils` before changing shared behavior.
- **CLI** — `src/PDFPass.Cli/` builds `pdfpassc` (`pdfpassc.exe` on Windows). Keep `src/PDFPass.Cli/`, `CLI-README.md`, `README.md`, and `tests/PDFPass.Tests/CliTests.cs` in sync when changing arguments, stdin password input, environment-variable fallback, overwrite behavior, stdout, stderr, or exit codes. Exercise the CLI as a child process with generated PDFs and temporary output paths.

## Make a change

- Enable and respect `<Nullable>enable</Nullable>` across all projects, `<EnableNETAnalyzers>true</EnableNETAnalyzers>` (`latest`) on `src/PDFPass/PDFPass.csproj`, and `net10.0` portability in Core, Presentation, and CLI. Keep all four localization cultures (`sk-SK`, `en`, `cs-CZ`, `fi-FI`) in sync across `src/PDFPass.Presentation/Resources/Strings*.resx` (and `pdfpass-inno.iss` for installer text).
- Preserve uncommitted work. Limit refactoring and formatting to the task, verify bug fixes through the affected entry point, and ask the owner when an unresolved choice would change observable behavior.
- Prefer the stdin password options (`--user-password-stdin`, `--owner-password-stdin`, `--password-stdin`) documented in `CLI-README.md` for automation, using `PDFPASSC_*` environment variables only as a fallback. Keep credentials, real passwords, and proprietary PDFs out of fixtures, logs, and commits.

## Git and GitHub

- `master` is the trunk. Keep it releasable. Integrate small changes frequently through short-lived task branches.
- Before starting a new task, fetch `origin` and fast-forward local `master` to `origin/master`. Create the task branch from `master`. Continue on the existing branch for the same task. Use a separate worktree if the active checkout has unrelated changes.
- Use the owner's branch name when supplied. Otherwise use lowercase kebab-case with a `feat-`, `fix-`, `content-`, `docs-`, or `chore-` prefix. Write clear commit messages without attribution trailers or generated footers.
- Run the required local checks and fetch before integrating. If `origin/master` advanced, update the task branch and rerun the affected checks. Integrate by fast-forwarding local `master` to the checked commit and pushing to `origin/master`.
- Open a PR only at the owner's request. If using a PR, target `master` and merge the checked head after required CI passes, using the repository's configured merge method or the method the owner specifies.
- Get explicit owner approval before pushing, opening a PR, merging, or deleting a branch. One request can authorize multiple steps.
- After integration, fetch and verify the changes on `origin/master`. If commit IDs changed, verify the integrated diff. When the task checkout can be safely synchronized, switch to `master`, run `git merge --ff-only origin/master`, and verify that the worktree is clean and both refs match. Preserve unrelated work before switching.
- With cleanup approval, remove the completed local task branch and dedicated worktree after verifying integration. Remote branch deletion requires separate approval.
- Keep credentials and authenticated remote URLs out of commands shown to users, logs, and commits. Get explicit approval before rewriting history, changing tags or remotes, or triggering or modifying releases. Avoid `git reset --hard`, `git clean -fd`, and force pushes.

## Build and test

Use the exact SDK pinned in `global.json` and run commands from the repository root. For changes to shared projects, review target frameworks, project and package references, and OS API calls against the portability boundaries above.

In the Windows sandbox, PowerShell can emit `InitializeDefaultDrives` during startup when it cannot resolve a mapped drive. Check the command’s exit code and output before treating the warning as a blocker. For `rg`, exit code `1` means no matches. If a PowerShell drive is missing, use absolute local paths for filesystem commands.

### Portable checks

Run the Core and Presentation suites directly on Windows, Linux, or macOS. Core tests cover PDF operations, password generation, and Infrastructure's production staging adapter, including Unix file modes on Linux and macOS. Presentation tests use fake host adapters and generated PDFs to exercise workflows and pending dialog decisions. For a CLI source build and smoke run, follow [CLI-README.md](CLI-README.md).

```text
dotnet restore tests/PDFPass.Core.Tests/PDFPass.Core.Tests.csproj --locked-mode
dotnet test tests/PDFPass.Core.Tests/PDFPass.Core.Tests.csproj -c Release --no-restore
dotnet restore tests/PDFPass.Presentation.Tests/PDFPass.Presentation.Tests.csproj --locked-mode
dotnet test tests/PDFPass.Presentation.Tests/PDFPass.Presentation.Tests.csproj -c Release --no-restore
```

### Windows checks

Run the full solution build and all three suites on Windows. `PDFPass.Tests` covers the CLI child process and Windows-specific persistence and output protection.

```powershell
dotnet restore PDFPass.sln --locked-mode
dotnet build PDFPass.sln -c Release --no-restore
dotnet test tests/PDFPass.Tests/PDFPass.Tests.csproj -c Release --no-build
dotnet test tests/PDFPass.Core.Tests/PDFPass.Core.Tests.csproj -c Release --no-build
dotnet test tests/PDFPass.Presentation.Tests/PDFPass.Presentation.Tests.csproj -c Release --no-build
```

For local changes, leave `PDFPASSC_EXE` unset so integration tests launch the CLI from the matching build configuration. To test a published executable, set `PDFPASSC_EXE` to its full path for the test process.

### Desktop and installer checks

- **Small desktop behavior change** — On an interactive Windows desktop, launch the built Release app detached (e.g., `dotnet run --project src/PDFPass/PDFPass.csproj -c Release --no-build` or the built `PDFPass.exe`) and leave PDFPass open for the user to test; in headless or non-interactive sessions, report that manual launch was skipped.
- **Automated UI checks** — Run these when requested or when a refactor restructures a desktop workflow or affects several workflows. Exercise the affected workflows in Windows Sandbox using the local `winapp-sandbox` and `winapp-ui-automation` skills when installed (the CLI lives at `.tools/winappcli/winapp.exe` if not on `PATH`). Pass `--on sandbox` to WinApp `run`, `unregister`, and `ui` commands (`target` subcommands take positional `sandbox`).
- **Explorer selection smoke test** — Follow [Verify output selection in Windows Sandbox](docs/explorer-selection-smoke-test.md) when changing **Show in File Explorer**.
- **Sandbox lifecycle** — Use one instance at a time. Leave an unrelated running instance open and report which checks it blocks. Report checks blocked by an unavailable skill, CLI, or sandbox. Follow `winapp-sandbox` lifecycle and failure-preservation rules: do not close or stop a Sandbox without user consent (and keep it running if artifact delivery fails).
- **Installer changes** — Update `pdfpass-inno.iss` and the shipped helper scripts in `cmds/` (`register-context-menu.cmd`, `unregister-context-menu.cmd`, `create-desktop-shortcut.cmd`; `cmds/en/` is legacy/unshipped) as needed. Test registration, shortcuts, upgrade, and uninstall in a disposable Windows VM. Report which checks ran and any gaps.

## Package and release

- Reproduce builds and packaging using the restore, publish, and packaging steps in `.github/workflows/ci.yml`. Both the portable ZIP and the per-user Inno Setup 7.1.1 installer (`pdfpass-inno.iss`, built with `/DMyAppVersion=<version>` from staged `release-zip\pdfpass-portable\*`) contain the self-contained Windows x64 `PDFPass.exe`, `pdfpassc.exe`, and `NotoSans-OFL.txt` (from `src/PDFPass.Core/Fonts/`); the portable ZIP also includes the three shipped `cmds/*.cmd` scripts. Track all `packages.lock.json` files. After dependency changes, verify locked restore for the solution and both publish targets.
- Pushes and pull requests to `master` that change at least one path outside the [CI workflow](.github/workflows/ci.yml)'s `paths-ignore` list run CI without publishing a release. Documentation-only changes do not queue CI. Keep build, packaging and test inputs outside `docs/` and other ignored documentation paths. CI runs the Core and Presentation suites on Windows, Linux, and macOS, with a separate Windows job for CLI integration, persistence, and packaging validation.
- Releases are published only by manually dispatching `.github/workflows/release.yml` on `master`. Enter the middle and last numbers in GitHub Actions, or run `gh workflow run release.yml --ref master -f minor=41 -f patch=0`. Both values must be integers from 0 to 99. The workflow adds the UTC year of the run and requires a version greater than GitHub's Latest release. It applies the version to the runner checkout for the desktop and CLI builds and uses it for the installer and release tag. Leave the committed `AssemblyVersion` in place. Let an active release run finish before dispatching another and confirm publication on GitHub before reporting that it shipped.
- Leave published releases and tags intact. The workflow stages assets in a temporary draft and verifies the tag, assets, and checksums before publishing. Preserve those checks. Refer a pre-existing draft or conflicting tag to the maintainer before retrying. Do not create drafts manually.
- Preserve the checksum format and the three release assets used by the website, `PDFPass-portable.zip`, `PDFPass-installer.exe`, and `SHA256SUMS.txt`. Preserve the `notify-website` job in `.github/workflows/release.yml` so the `app-release-published` dispatch (`tag` and `sha`) is sent to `pdfpass-web` only when `publish-release` publishes a new release.
