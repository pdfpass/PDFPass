#!/usr/bin/env bash
set -eu

fixture=$(mktemp -d)
id=$(uuidgen | tr -d '-' | tr '[:upper:]' '[:lower:]')
keychain="$fixture/pdfpass.keychain-db"
harness=tests/PDFPass.Credentials.NativeTests/bin/Release/net10.0/PDFPass.Credentials.NativeTests.dll
password=pdfpass-disposable-fixture-password

trap 'security delete-keychain "$keychain" >/dev/null 2>&1 || true' EXIT
dotnet "$harness" failure "$fixture" "$id" "$fixture/missing.keychain-db"
security create-keychain -p "$password" "$keychain"
security unlock-keychain -p "$password" "$keychain"
dotnet "$harness" roundtrip "$fixture" "$id" "$keychain"
security lock-keychain "$keychain"
dotnet "$harness" failure "$fixture" "$id" "$keychain"
security unlock-keychain -p "$password" "$keychain"
dotnet "$harness" verify "$fixture" "$id" "$keychain"
