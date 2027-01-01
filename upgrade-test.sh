#!/bin/sh
set -eu
cd "$(dirname "$0")"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
"${MCS:-mcs}" -warnaserror -optimize+ -out:"$tmp/Upgrade.exe" Source/Settings.cs Tests/UpgradeCheck.cs
mono "$tmp/Upgrade.exe" "$tmp/game"
