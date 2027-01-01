#!/bin/sh
set -eu
cd "$(dirname "$0")"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
"${MCS:-mcs}" -warnaserror -optimize+ -out:"$tmp/Observer.exe" Source/Flow.cs Source/Guidance.cs Source/Realism.cs Source/BowTrace.cs Source/Capsule.cs Source/LayerObserver.cs Source/Capture.cs Tests/ObserverCheck.cs
mono "$tmp/Observer.exe"
if [ -n "${RECORDER:-}" ]; then
 : "${MANAGED:?Set to the KSP reference directory}" "${CECIL:?Set to Mono.Cecil.dll}"
 export MONO_PATH="$(dirname "$CECIL")${MONO_PATH:+:$MONO_PATH}"
 "${MCS:-mcs}" -r:"$CECIL" -warnaserror -out:"$tmp/Pair.exe" Tests/PairCheck.cs
 mono "$tmp/Pair.exe" GameData/Emberwake/Plugins/Emberwake.dll "$RECORDER" "$MANAGED/UnityEngine.CoreModule.dll"
fi
