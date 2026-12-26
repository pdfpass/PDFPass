# Trunk-Based Development & Decoupled Manual Releases Walkthrough

This document records the migration of PDFPass from PR-driven auto-merge to **Trunk-Based Development with explicit manual `workflow_dispatch` releases** (landed on `master` in `2e484ee`).

Current policy: documentation-only changes listed in the [CI workflow](../.github/workflows/ci.yml)'s `paths-ignore` filter do not queue CI. Manual releases still invoke the reusable CI workflow.

## Architecture

```mermaid
flowchart LR
    Dev["Local branch / worktree"] -->|"Tests pass + Owner approval"| Push["Fast-forward push to master"]
    Dep["Dependabot / external PR"] -->|"pull_request (master)"| CI
    Push -->|"push (master)"| CI["ci.yml: build, tests, Inno/ZIP validation"]
    Manual["workflow_dispatch on master"] -->|"verify-ref"| RelCI["release.yml calls ci.yml"]
    RelCI -->|"release-assets + version"| Pub["publish-release (tag, draft, verify, publish)"]
    Pub -->|"published == true"| Web["notify-website (app-release-published)"]
```

## Changes Made

- **Added [`.github/workflows/ci.yml`](../.github/workflows/ci.yml) (`CI`):**
  - Triggers on `push` to `master`, `pull_request` to `master` (for Dependabot and external PRs), and `workflow_call` (exporting `outputs.version`).
  - Runs the full read-only `windows-2025` pipeline: release input validation (all 6 projects/lockfiles), locked `win-x64` single-file restores and Release publishes, managed/apphost version & AMD64 PE checks, `PDFPass.Tests` against the published `pdfpassc.exe`, `PDFPass.Presentation.Tests`, SHA-256-verified Inno Setup 7.1.1 setup, ZIP/installer/checksum packaging & verification, and `release-assets` artifact upload (14-day retention).
  - Never publishes releases or touches tags.
- **Added [`.github/workflows/release.yml`](../.github/workflows/release.yml) (`Release`):**
  - Runs only on manual dispatch from `master` with required `minor` and `patch` inputs.
  - `verify-ref` assembles the version and checks it against GitHub's Latest release. `build` passes that version to the reusable CI workflow. `publish-release` checks the built version, rechecks GitHub's Latest release, and verifies the draft, tag, assets, and checksums. `notify-website` dispatches `app-release-published` to `pdfpass-web` after a new release is published.
- **Removed `.github/workflows/dotnet.yml`** and **`.github/workflows/author-automerge.yml`** (and removed the unused `AUTHOR_AUTOMERGE_TOKEN` repository secret).
- **Updated [`AGENTS.md`](../AGENTS.md):**
  - Replaced PR-driven rules in `## Git and GitHub` with local task branches/worktrees and explicit owner approval before merging/pushing to `master`.
  - Updated `## Package and release` to reference `.github/workflows/ci.yml` and manual dispatch of `.github/workflows/release.yml` on `master`.

## How to Cut a Release

### From GitHub Web UI

1. Open the [**Release** workflow](https://github.com/pdfpass/PDFPass/actions/workflows/release.yml).
2. Select **Run workflow** and keep **Use workflow from** on **`master`**.
3. Enter the middle and last numbers, each from 0 to 99, and select **Run workflow**. For example, `41` and `0` give `2026.41.0` in 2026.

The workflow uses the UTC year when the run was started. Before building, it rejects versions equal to or below GitHub's Latest release and reports the version to beat. The selected version goes into both apps, the installer, and the release tag. No version commit is needed.

### From the Command Line

```powershell
gh workflow run release.yml --ref master -f minor=41 -f patch=0
```

## Verification of the Original Migration

| Check | Result | Details |
| --- | --- | --- |
| Workflow YAML & job graph validation | **Passed** | Parsed `ci.yml` and `release.yml`; verified triggers, `needs` chain, `uses: ./.github/workflows/ci.yml`, and least-privilege permissions (`contents: read` / `contents: write` / `{}`). |
| Stale reference scan | **Passed** | Zero references left to `dotnet.yml`, `author-automerge`, or `AUTHOR_AUTOMERGE_TOKEN`. |
| Locked solution restore & Release build | **Passed** | All 6 projects restored with `--locked-mode` and built cleanly (`0 Warnings, 0 Errors`). |
| `PDFPass.Presentation.Tests` (Release) | **Passed** | `24/24` passed (`0` failed, `0` skipped). |
| `PDFPass.Tests` (Release) | **Passed** | `63/63` passed (`0` failed, `0` skipped). |
| Live GitHub Actions `CI` on `push` to `master` | **Passed** | [Run #46841696056](https://github.com/pdfpass/PDFPass/actions/runs/46841696056) succeeded in `2m25s` across all build, test, Inno Setup, packaging, and artifact steps. `Release` did not auto-trigger; `Release 2026.20.21` remained untouched. |
| Live GitHub Actions `Release` dry-run (`workflow_dispatch`) | **Passed** | [Run #46844562389](https://github.com/pdfpass/PDFPass/actions/runs/46844562389) (`--ref master -f expected_version=2026.20.21`): `verify-ref` (`4s`) -> reusable `build / build` (`2m25s`) -> `publish-release` (`18s`, downloaded artifacts across reusable workflow, matched `expected_version`, detected existing `Release 2026.20.21`, exited cleanly with `published=false`) -> `notify-website` skipped (`0s`). |
