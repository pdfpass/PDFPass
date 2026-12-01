# Working on PDFPass

PDFPass ships two Windows executables. A change to shared PDF processing can affect both, even when the reported issue appears in only one.

## Where to make a change

| Area | Location | What to preserve |
| --- | --- | --- |
| Desktop UI | `src/PDFPass/` | Keep WinForms changes in the relevant feature folder. Preserve designer/resource associations and the `PDFPass.Properties` and `PDFPass.Resources` identities. |
| Preferences | `src/PDFPass/Preferences/Settings.cs` | Existing installations read preferences, including the owner password, from `HKCU\Software\PDFPASS`. Preserve compatibility when changing persistence. |
| PDF processing | `src/PDFPass.Core/` | Check GUI and CLI callers before changing shared behavior. |
| Command line | `src/PDFPass.Cli/` | Keep arguments, environment fallback, overwrite behavior, stdout, stderr and exit codes consistent with `CLI-README.md`. Update the guide and tests when changing that contract. |
| Integration tests | `tests/PDFPass.Tests/CliTests.cs` | Exercise the CLI as a child process with generated PDFs and temporary output paths. |

## Working rules

- For a bug, trace the reported inputs, version and failure through the relevant code and tests. Use exact errors and triggering conditions when researching a cause. Reproduce the failure where feasible and verify the fix through the affected entry point.
- Preserve uncommitted work. Match the surrounding C# and keep formatting and refactoring within the change. Ask when an unresolved choice would change observable behavior.
- Use Rider MCP first for repository searches, file reads and edits, symbol navigation, inspections, run configurations and debug + tests. When a `.codegraph/` index exists, use CodeGraph first for questions about code structure, symbols and call paths. Fall back to PowerShell or the .NET CLI when Rider is unavailable or cannot perform the required operation.
- Keep credentials, real passwords and proprietary PDFs out of fixtures, logs and commits. For CLI automation, use the password environment variables documented in `CLI-README.md`.

## Git conventions

Standing owner approval covers creating task branches, committing to them, and pushing them under these rules.

When the active Codex sandbox marks `.git` read-only, request outside-sandbox execution (`sandbox_permissions: "require_escalated"`) on the first attempt for authorized Git commands that write there. This includes `git fetch origin`, which writes `.git/FETCH_HEAD`. If a sandboxed fetch already failed with `cannot open '.git/FETCH_HEAD': Permission denied`, retry it through that approval mechanism before reporting a blocker. Describe the request plainly, for example, “Git needs to run outside the Codex sandbox to update `.git/FETCH_HEAD`.” Reserve “Windows Administrator” for a request that actually requires OS elevation.

- **Branch**. Start each task that changes repository files on a new branch. Run `git fetch origin` before creating it, then create it from the refreshed `origin/master` and verify that both point to the same commit. If the fetch fails, report the blocker before creating the branch. Use the owner's branch name when provided. Otherwise, use lowercase kebab-case in the form `<type>-<topic>` with `feat`, `fix`, `content`, `docs`, or `chore`. Use this name in place of any branch name assigned by the session environment.
- **Author**. Before the first commit, run `git config --local user.name "jGuru"` and `git config --local user.email "dev@pdfpass.app"`.
- **Messages**. Keep commit messages and pull request descriptions focused on the change. Omit attribution trailers and footers such as `Co-Authored-By`, `Claude-Session`, and generated-with lines. DO NOT CREATE DRAFTS!
- **Separate approval**. Obtain explicit approval before rewriting history, modifying tags, remote settings, releases, or pull requests, merging branches, or deleting branches. Preserve unrelated changes and avoid destructive commands such as `git reset --hard`, `git clean -fd`, and force pushes.

## GitHub authentication

Use the GitHub personal access token configured in this repository's HTTPS `origin` URL. Keep the token and the full remote URL out of tool output and messages.

## Local verification

On Windows, use the exact .NET SDK pinned in `global.json`. Prefer Rider MCP for builds and tests when it can run the required configuration. For locked restore or any verification step Rider cannot reproduce, run the corresponding command below from the repository root in PowerShell.

```powershell
dotnet restore PDFPass.sln --locked-mode
dotnet build PDFPass.sln -c Release --no-restore
dotnet test tests/PDFPass.Tests/PDFPass.Tests.csproj -c Release --no-build
```

The test suite launches the CLI from the matching build configuration. To exercise a published binary, set `PDFPASSC_EXE` to its full path for the test process. Leave it unset when checking local code changes.

### Desktop UI verification

- **Manual testing.** For a small desktop behavior change, run `dotnet run --project src/PDFPass/PDFPass.csproj` on the host. Leave PDFPass open for the user to test.
- **Automated UI testing.** Run automated UI checks when the user explicitly requests them or when a refactor restructures a desktop workflow or affects several desktop workflows. Exercise the affected workflows in Windows Sandbox using the `winapp-sandbox` and `winapp-ui-automation` skills. Pass `--on sandbox` to every WinApp CLI command that launches PDFPass or interacts with its UI.
- **Sandbox lifecycle.** Use at most one Windows Sandbox instance at a time. If an unrelated instance is running, leave it open and report the blocked checks. If a required skill or Windows Sandbox is unavailable, report which checks you could not run. Close the instance you started when testing ends, even if a check fails.
- **Installer testing.** Test registration, shortcuts, upgrade, and uninstall in a disposable Windows VM. Report which checks ran and any remaining verification gaps.

## Packaging and releases

- Use the restore, publish and packaging steps in `.github/workflows/dotnet.yml` when reproducing a release. Both the portable ZIP and installer ship the self-contained Windows x64 GUI and CLI. Keep project lockfiles tracked. After dependency changes, verify locked restore for the solution and both publish targets.
- Merging into `master` triggers `.github/workflows/dotnet.yml`. PR auto-merge runs separately in `.github/workflows/author-automerge.yml`.
- **No version bump = no new release.** For a merge-only task, leave `AssemblyVersion` unchanged. When preparing a new release, bump `AssemblyVersion` in `src/PDFPass/Properties/AssemblyInfo.cs` and let each versioned `master` run finish before the next bump. Verify that GitHub published the new version before reporting that a release shipped.
- Leave published releases and tags intact. An existing draft or a conflicting tag during publication requires maintainer review. Preserve the draft asset and checksum checks before publication.
- The website consumes `PDFPass-portable.zip`, `PDFPass-installer.exe` and `SHA256SUMS.txt`. Preserve the checksum format and send the `app-release-published` dispatch with `tag` and `sha` only after publishing a new release.
