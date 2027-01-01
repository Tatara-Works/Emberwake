#!/bin/sh
set -eu
cd "$(dirname "$0")"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
"${MCS:-mcs}" -warnaserror -optimize+ -out:"$tmp/CapsuleCheck.exe" \
  Source/Flow.cs Source/Capsule.cs Source/CapsuleParts.cs Source/Realism.cs Source/Guidance.cs Source/BowTrace.cs Tests/CapsuleCheck.cs
mono "$tmp/CapsuleCheck.exe"

