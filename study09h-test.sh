#!/bin/sh
set -eu
cd "$(dirname "$0")"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
"${MCS:-mcs}" -optimize+ -warnaserror -out:"$tmp/Study09H.exe" Source/Flow.cs Source/Guidance.cs Source/Realism.cs Source/BowTrace.cs Source/Capsule.cs Tests/Study09H.cs
mono "$tmp/Study09H.exe" "$@"
