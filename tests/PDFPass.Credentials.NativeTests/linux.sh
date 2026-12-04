#!/usr/bin/env bash
set -euo pipefail
ulimit -c 0

fixture=$(mktemp -d /tmp/pdfpass-native.XXXXXXXX)
trap 'rm -rf -- "$fixture"' EXIT
id=$(tr -d '-' < /proc/sys/kernel/random/uuid)
harness="$PWD/tests/PDFPass.Credentials.NativeTests/bin/Release/net10.0/PDFPass.Credentials.NativeTests.dll"

export HOME="$fixture/home" XDG_CONFIG_HOME="$fixture/config"
export XDG_DATA_HOME="$fixture/data" XDG_RUNTIME_DIR="$fixture/runtime"
mkdir -m 700 "$HOME" "$XDG_CONFIG_HOME" "$XDG_DATA_HOME" "$XDG_RUNTIME_DIR"
unset DISPLAY WAYLAND_DISPLAY GNOME_KEYRING_CONTROL GNOME_KEYRING_PID

echo 'Checking credentials without a session bus address'
env -u DBUS_SESSION_BUS_ADDRESS -u XDG_RUNTIME_DIR dotnet "$harness" failure "$fixture" "$id"

# No activation directories: only a daemon started by this script can provide Secret Service.
cat > "$fixture/session.conf" <<'DBUS'
<busconfig>
  <type>session</type>
  <listen>unix:tmpdir=/tmp</listen>
  <auth>EXTERNAL</auth>
  <policy context="default">
    <allow send_destination="*"/>
    <allow receive_sender="*"/>
    <allow own="*"/>
  </policy>
</busconfig>
DBUS

dbus-run-session --config-file="$fixture/session.conf" -- bash -euo pipefail -s -- "$fixture" "$id" "$harness" <<'NATIVE'
fixture=$1
id=$2
harness=$3
destination=org.freedesktop.secrets
service_path=/org/freedesktop/secrets
collection="$service_path/collection/login"
daemon_pid=

stop_keyring() {
  if [[ -n "$daemon_pid" ]]; then
    kill "$daemon_pid" 2>/dev/null || true
    wait "$daemon_pid" || true
    daemon_pid=
  fi
}
trap stop_keyring EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

service() {
  local method=$1
  shift
  gdbus call --session --timeout 5 --dest "$destination" --object-path "$service_path" \
    --method "org.freedesktop.Secret.Service.$method" "$@"
}

expect_reply() {
  local expected=$1 actual=$2
  if [[ "$actual" != "$expected" ]]; then
    printf 'Expected D-Bus reply %s, got %s\n' "$expected" "$actual" >&2
    return 1
  fi
}

expect_locked() {
  local locked=$1 reply
  reply=$(gdbus call --session --timeout 5 --dest "$destination" --object-path "$collection" \
    --method org.freedesktop.DBus.Properties.Get org.freedesktop.Secret.Collection Locked)
  expect_reply "(<$locked>,)" "$reply"
}

start_keyring() {
  local reply
  gnome-keyring-daemon --foreground --unlock --components=secrets <<< 'pdfpass-disposable-fixture-password' &
  daemon_pid=$!
  gdbus wait --session --timeout 10 "$destination"
  service SetAlias default "$collection" >/dev/null
  reply=$(service ReadAlias default)
  expect_reply "(objectpath '$collection',)" "$reply"
  expect_locked false
}

echo 'Checking a live session bus without Secret Service'
owner=$(gdbus call --session --timeout 5 --dest org.freedesktop.DBus --object-path /org/freedesktop/DBus \
  --method org.freedesktop.DBus.NameHasOwner "$destination")
expect_reply '(false,)' "$owner"
dotnet "$harness" failure "$fixture" "$id"

echo 'Checking the unlocked login collection'
start_keyring
dotnet "$harness" roundtrip "$fixture" "$id"

echo 'Checking the locked login collection'
service Lock "['$collection']" >/dev/null
expect_locked true
dotnet "$harness" failure "$fixture" "$id"
expect_locked true

echo 'Checking persistence after restarting GNOME Keyring'
stop_keyring
start_keyring
dotnet "$harness" verify "$fixture" "$id"
NATIVE
