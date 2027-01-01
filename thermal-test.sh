#!/bin/sh
set -eu
cd "$(dirname "$0")"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
"${MCS:-mcs}" -optimize+ -warnaserror -out:"$tmp/ThermalCheck.exe" Source/Flow.cs Source/Guidance.cs Source/Realism.cs Source/BowTrace.cs Source/Capsule.cs Tests/ThermalCheck.cs
mono "$tmp/ThermalCheck.exe"
