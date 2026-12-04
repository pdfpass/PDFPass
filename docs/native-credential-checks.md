# Native credential checks

Run these commands from the repository root with the SDK pinned in `global.json`. The harness uses a fresh fixture identifier and checks the native store through separate adapter instances and processes. It covers missing credentials, Unicode and empty values, replacement, preservation after a failed callback, and concurrent read-modify-write updates. The failure check verifies that an unavailable or locked store preserves the in-memory password.

```text
dotnet restore tests/PDFPass.Credentials.NativeTests/PDFPass.Credentials.NativeTests.csproj --locked-mode
dotnet build tests/PDFPass.Credentials.NativeTests/PDFPass.Credentials.NativeTests.csproj -c Release --no-restore
```

## Windows DPAPI

Run with a Windows user profile. The Windows integration suite also tests unchanged DPAPI blobs, denied replacement, recovery, and JSON and Registry compatibility.

```powershell
$fixture = [System.IO.Directory]::CreateTempSubdirectory('pdfpass-native-')
$id = [guid]::NewGuid().ToString('N')
$harness = 'tests/PDFPass.Credentials.NativeTests/bin/Release/net10.0/PDFPass.Credentials.NativeTests.dll'
dotnet $harness roundtrip $fixture.FullName $id
if ($LASTEXITCODE -ne 0) { throw 'DPAPI round trip failed.' }
$blob = Join-Path $fixture.FullName "com.pdfpass.NativeTest.$id.bin"
[System.IO.File]::WriteAllBytes($blob, [byte[]]@(0, 1, 2, 3))
dotnet $harness failure $fixture.FullName $id
if ($LASTEXITCODE -ne 0) { throw 'DPAPI failure check failed.' }
$fixture.Delete($true)
```

## macOS Keychain

Run under a disposable macOS user or CI runner. The harness opens the specified test keychain directly.

```bash
bash tests/PDFPass.Credentials.NativeTests/macos.sh
```

## Linux Secret Service

The Ubuntu 24.04 CI job runs this check on every Linux matrix run. A provisioning, build, or test failure fails the job. To run it locally, complete the harness build above and install the same packages. If your SDK is installed under your home directory, add its absolute binary directory to `PATH` before running the script.

```bash
sudo apt-get update
sudo apt-get install -y --no-install-recommends dbus-daemon gnome-keyring libglib2.0-bin
bash tests/PDFPass.Credentials.NativeTests/linux.sh
```

Each run gets private home, configuration, data, and runtime directories and a D-Bus session with service activation disabled. The harness checks failure when the bus address is missing and when a reachable bus has no Secret Service owner. It then uses GNOME Keyring's persistent login collection for round trips and four concurrent updates from separate processes. The script confirms the same collection stays locked during the failure check, then restarts Keyring and verifies the final value from a fresh process. The script stops and reaps Keyring, lets `dbus-run-session` stop the bus, and removes the fixture on exit.

### Verification

- Ubuntu 24.04.4 under WSL2 passed locked restore, the Release build, and three consecutive Linux script runs using .NET SDK 10.0.404, D-Bus 1.14.10, and Ubuntu's GNOME Keyring 46.1 package. `bash -n`, ShellCheck, and `actionlint` passed.
- A forced harness failure propagated exit code 42. A separate run with four deliberately stalled workers returned a nonzero exit code and reaped all four workers. Both failure paths removed the Keyring daemon, D-Bus session, and temporary fixture.
- Windows locked restore and the Release solution build passed. The three suites reported 145 passes and one Unix-only skip. The standalone DPAPI harness passed its round trip, separate-process verification, and corrupt-blob failure check.
- The updated workflow still needs its first GitHub-hosted run. The existing macOS Keychain step passed on the preceding credential-storage workflow run. [macOS CI job](https://github.com/pdfpass/PDFPass/actions/runs/47294535656/job/144910729401)
