#!/bin/sh
set -eu
cd "$(dirname "$0")"
build_dir=$(mktemp -d)
trap 'rm -f "$build_dir/Panel.exe" "$build_dir/Check.exe" "$build_dir/SettingsCheck.exe" "$build_dir/settings.ini" "$build_dir/settings.ini.bak" "$build_dir/settings.ini.tmp" && rmdir "$build_dir"' EXIT
"${MCS:-mcs}" -warnaserror -optimize+ -out:"$build_dir/SettingsCheck.exe" Source/Settings.cs Tests/SettingsCheck.cs
mono "$build_dir/SettingsCheck.exe" write "$build_dir"
mono "$build_dir/SettingsCheck.exe" read "$build_dir"
"${MCS:-mcs}" -warnaserror -optimize+ -out:"$build_dir/Check.exe" Source/Flow.cs Source/Realism.cs Source/Capsule.cs Source/Guidance.cs Source/BowTrace.cs Tests/Check.cs
mono "$build_dir/Check.exe"

"${MCS:-mcs}" -warnaserror -define:EMBERWAKE -optimize+ -out:"$build_dir/Panel.exe" Source/EmberPanel.cs Source/Panel.cs Source/Settings.cs Source/Flow.cs Source/Realism.cs Source/Capsule.cs Source/Guidance.cs Source/OpticsPanel.cs Tests/PanelChecks.cs
mono "$build_dir/Panel.exe"
