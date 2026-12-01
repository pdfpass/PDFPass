# Working on PDFPass

PDFPass ships a Windows Forms application and a command-line tool. Both use the PDF processing library in `src/PDFPass.Core/`.

## Find the code

- **Desktop** — Make UI changes in the relevant feature folder under `src/PDFPass/`. Keep WinForms forms paired with their designer and resource files. Preserve the `PDFPass.Properties` and `PDFPass.Resources` identities.
- **Preferences** — Start in `src/PDFPass/Preferences/`. Follow `Settings.cs` into `RegistrySettingsStore.cs` and `OwnerPasswordStore.cs` for persistence changes. Existing installations must still be able to read preferences and the owner password from `HKCU\Software\PDFPASS`.
- **PDF processing** — Trace both desktop and CLI callers before changing shared behavior in `src/PDFPass.Core/`.
- **CLI** — Keep `src/PDFPass.Cli/`, `CLI-README.md`, and `tests/PDFPass.Tests/CliTests.cs` in sync when changing arguments, environment-variable fallback, overwrite behavior, stdout, stderr, or exit codes. Exercise the CLI as a child process with generated PDFs and temporary output paths.

## Make a change

- For bugs, search using the reported version, exact error, and triggering inputs together. Check the proposed cause against local code and tests. Reproduce the failure when feasible and verify the fix through the affected entry point.
- Preserve uncommitted work and follow the surrounding C# style. Limit refactoring and formatting to the task. Ask the owner when an unresolved choice would change observable behavior.
- When the repository has a `.codegraph/` index, use CodeGraph first to trace symbols and call paths. Prefer Rider MCP for other searches, reads, edits, inspections, debugging, builds, and tests. Use PowerShell or the .NET CLI for operations Rider cannot perform.
- Use the password environment variables documented in `CLI-README.md` for automation. Keep credentials, real passwords, and proprietary PDFs out of fixtures, logs, and commits.

## Git and GitHub

The owner authorizes creating task branches, committing to them, and pushing them to `origin`.

1. Before changing repository files, run `git fetch origin`. If the fetch fails, resolve or report the blocker before creating the branch. Create a new task branch from the refreshed `origin/master` and verify their commit IDs match.
2. Use the owner's branch name when supplied. Otherwise choose a lowercase kebab-case name such as `fix-cli-overwrite`. Allowed prefixes are `feat-`, `fix-`, `content-`, `docs-`, and `chore-`. Use that branch name in place of a session-assigned branch name.
3. Before the first commit, run `git config --local user.name "jGuru"` and `git config --local user.email "dev@pdfpass.app"`.
4. Describe the change in commit messages and pull request descriptions. Omit attribution trailers and generated-by footers. Create pull requests only with explicit approval and mark them ready for review.

Use the personal access token configured in this repository's HTTPS `origin`. Keep the token and full remote URL out of command output and messages. If the sandbox makes `.git` read-only, use its approval process before an authorized Git write. Name the command and explain the access it needs. For example, `git fetch origin` writes `.git/FETCH_HEAD`.

Obtain explicit owner approval before rewriting history, changing tags or remote settings, creating or modifying releases or pull requests, merging branches, or deleting branches. Avoid destructive operations such as `git reset --hard`, `git clean -fd`, and force pushes.

## Verify on Windows

Use the exact SDK pinned in `global.json`. Run the following checks from the repository root. Use Rider when it can reproduce the configuration, or run the commands in PowerShell.

```powershell
dotnet restore PDFPass.sln --locked-mode
dotnet build PDFPass.sln -c Release --no-restore
dotnet test tests/PDFPass.Tests/PDFPass.Tests.csproj -c Release --no-build
```

For local changes, leave `PDFPASSC_EXE` unset so integration tests launch the CLI from the matching build configuration. To test a published executable, set `PDFPASSC_EXE` to its full path for the test process.

### Desktop and installer checks

- **Small desktop behavior change** — Run `dotnet run --project src/PDFPass/PDFPass.csproj` on the host and leave PDFPass open for the user to test.
- **Automated UI checks** — Run these when requested or when a refactor restructures a desktop workflow or affects several workflows. Exercise the affected workflows in Windows Sandbox using `winapp-sandbox` and `winapp-ui-automation`. Pass `--on sandbox` to every WinApp CLI command that launches PDFPass or interacts with its UI.
- **Sandbox lifecycle** — Use one instance at a time. Leave an unrelated running instance open and report which checks it blocks. Report checks blocked by an unavailable skill or sandbox. Close the instance you started when testing ends, including after a failure.
- **Installer changes** — Test registration, shortcuts, upgrade, and uninstall in a disposable Windows VM. Report which checks ran and any gaps.

## Package and release

- Reproduce releases using the restore, publish, and packaging steps in `.github/workflows/dotnet.yml`. Both the portable ZIP and the installer contain the self-contained Windows x64 desktop and CLI executables. Track project lockfiles. After dependency changes, verify locked restore for the solution and both publish targets.
- Every push to `master` triggers the release workflow. PR auto-merge is handled separately in `.github/workflows/author-automerge.yml`.
- For a merge-only task, preserve `AssemblyVersion`. To prepare a new version, bump `AssemblyVersion` in `src/PDFPass/Properties/AssemblyInfo.cs`. Publication depends on whether that version already has a published release. Let its workflow finish before the next bump and confirm publication on GitHub before reporting that it shipped.
- Leave published releases and tags intact. The workflow stages assets in a temporary draft and verifies the tag, assets, and checksums before publishing. Preserve those checks. Refer a pre-existing draft or conflicting tag to the maintainer before retrying. Do not create drafts manually.
- Preserve the checksum format and the three release assets used by the website, `PDFPass-portable.zip`, `PDFPass-installer.exe`, and `SHA256SUMS.txt`. Send the `app-release-published` dispatch with `tag` and `sha` only after a new release is published.
