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

Use GNOME Keyring and D-Bus. Run the commands in an isolated shell with a private data directory and session bus. Export an absolute path to the SDK directory in `PATH` if your SDK installation depends on `HOME`.

```bash
(
  set -eu
  fixture=$(mktemp -d)
  id=$(tr -d '-' < /proc/sys/kernel/random/uuid)
  harness="$PWD/tests/PDFPass.Credentials.NativeTests/bin/Release/net10.0/PDFPass.Credentials.NativeTests.dll"
  mkdir -m 700 "$fixture/home" "$fixture/runtime"
  export fixture id harness
  export HOME="$fixture/home" XDG_RUNTIME_DIR="$fixture/runtime" XDG_DATA_HOME="$fixture/home/.local/share"
  env -u DBUS_SESSION_BUS_ADDRESS -u XDG_RUNTIME_DIR dotnet "$harness" failure "$fixture" "$id"
  dbus-run-session -- bash -eu <<'NATIVE'
gnome-keyring-daemon --foreground --unlock --components=secrets <<< pdfpass-disposable-fixture-password &
daemon_pid=$!
trap 'kill "$daemon_pid" 2>/dev/null || true' EXIT
service() {
  local method=$1
  shift
  gdbus call --session --dest org.freedesktop.secrets --object-path /org/freedesktop/secrets \
    --method "org.freedesktop.Secret.Service.$method" "$@"
}
collection=/org/freedesktop/secrets/collection/login
for i in $(seq 1 50); do
  if service SetAlias default "$collection" 2>/dev/null; then break; fi
  sleep .1
done
dotnet "$harness" roundtrip "$fixture" "$id"
service Lock "['$collection']"
dotnet "$harness" failure "$fixture" "$id"
NATIVE
)
```
