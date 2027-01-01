#!/bin/sh
set -eu
cd "$(dirname "$0")"
sh test.sh
sh upgrade-test.sh
sh thermal-test.sh
sh capsule-test.sh
sh study09h-test.sh
wd=$(mktemp -d)
trap 'rm -f "$wd/CamChecks.exe"; rmdir "$wd"' EXIT
"${MCS:-mcs}" -warnaserror -optimize+ -main:CamChecks -out:"$wd/CamChecks.exe" Source/Flow.cs Source/Realism.cs Source/Capsule.cs Source/Guidance.cs Source/SceneSample.cs Source/BowTrace.cs Source/BowLens.cs Tests/Check.cs Tests/CamChecks.cs
mono "$wd/CamChecks.exe"
if [ -n "${MANAGED:-}" ]; then
 sh build.sh
 monodis --assembly GameData/Emberwake/Plugins/Emberwake.dll
 monodis --manifest GameData/Emberwake/Plugins/Emberwake.dll
fi
sh observer-test.sh
