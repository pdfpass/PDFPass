# Verify output selection in Windows Sandbox

This smoke test checks that **Show in File Explorer** opens the output folder and selects the newly encrypted PDF, not the input file. Run from the repository root on Windows with the SDK pinned in `global.json` and WinApp CLI available.

## Build and launch

```powershell
$winapp = '.\.tools\winappcli\winapp.exe'  # Use 'winapp' if installed on PATH.
& $winapp target snapshot sandbox
```

If the snapshot shows an unrelated Sandbox instance, leave it alone and defer the test. For host prerequisite failures, follow WinApp's guidance before proceeding.

```powershell
dotnet restore PDFPass.sln --locked-mode
if ($LASTEXITCODE -ne 0) { throw 'Locked restore failed.' }
dotnet build PDFPass.sln -c Release --no-restore
if ($LASTEXITCODE -ne 0) { throw 'Release build failed.' }
& $winapp run src/PDFPass/PDFPass.csproj -c Release --no-build --on sandbox --detach
```

## Run the automated smoke test

Bring the PDFPass main window to the foreground in Sandbox and leave it idle with no dialogs open. The script temporarily enables **Show in File Explorer**, turns off password confirmation, watermarking, and the other after-encryption actions, and restores the original checkbox states when it finishes. It replaces the current source, destination, and test password fields; use a disposable PDFPass window.

```powershell
& $winapp ui list-windows --on sandbox -a PDFPass
$pdfPassHwnd = Read-Host 'HWND of the PDFPass main window'
.\scripts\Invoke-SandboxExplorerSmokeTest.ps1 -PdfPassHwnd $pdfPassHwnd -WinApp $winapp
```

The script generates a one-page PDF, transfers it to a unique folder inside Sandbox, and clicks **Encrypt**. It prints `PASS` after confirming that Explorer selected `Rêveal, selected.pdf` in that folder and restoring the original settings. It prints the guest output path and leaves the guest files and windows open for inspection. The Explorer window may be minimized so the script can reopen Settings to restore the preferences. Each run uses a new folder, so a previous output cannot satisfy the check.

If PDFPass shows an error and blocks Settings from reopening, the script reports which preference values it could not restore. Dismiss the error and restore those values in the disposable window before retrying.

## Manual alternative

1. Copy a valid, unencrypted, non-sensitive PDF into the Sandbox work area. Substitute a path to your local fixture:

   ```powershell
   & $winapp target push sandbox 'C:\path\to\fixture.pdf' 'PDFPass Reveal Smoke/Fixture.pdf' --json
   ```

2. In the Sandbox PDFPass window, switch to English if needed. Open **Settings**, turn on **Show in File Explorer**, turn off the other after-encryption actions for this test, and save.
3. Set the source to `targetPath` from the transfer output. In the same folder, set the destination filename to `Rêveal, selected.pdf` to cover a space, comma, and non-ASCII character. On a repeat run, use a fresh destination filename and update the selector below. Use **Generate** for the test password, then click **Encrypt**.
4. Check that File Explorer opens the fixture folder. The new output should be highlighted, and `Fixture.pdf` should not be selected. To assert the output selection with UI Automation, find the folder window's HWND and pass it to the check script:

   ```powershell
   & $winapp ui list-windows --on sandbox -a explorer
   $explorerHwnd = Read-Host 'HWND of the PDFPass Reveal Smoke folder window'
   .\scripts\Test-SandboxExplorerSelection.ps1 -ExplorerHwnd $explorerHwnd -ExpectedFileName 'Rêveal, selected.pdf'
   ```

   **Pass:** the matching Explorer window displays the intended folder, and the script prints `PASS` after confirming the exact file is selected. An open folder alone is not a pass. If WinApp is not in `.tools` or on `PATH`, pass `-WinApp` with the executable path.

5. For optional screenshot evidence, capture only the Explorer window so the PDFPass password fields are not included:

   ```powershell
   & $winapp ui screenshot -w $explorerHwnd --on sandbox -o .\obj\explorer-selection.png
   ```

Leave the Sandbox running unless the owner asks to close it.
