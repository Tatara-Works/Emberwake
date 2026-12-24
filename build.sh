#!/bin/sh
set -eu
cd "$(dirname "$0")"
: "${MANAGED:?Set MANAGED to KSP_x64_Data/Managed or the KSP 1.12.5 reference directory}"
mkdir -p GameData/Emberwake/Plugins
"${MCS:-mcs}" -target:library -optimize+ -warnaserror -out:GameData/Emberwake/Plugins/Emberwake.dll \
  -r:"$MANAGED/Assembly-CSharp.dll" -r:"$MANAGED/Assembly-CSharp-firstpass.dll" \
  -r:"$MANAGED/UnityEngine.dll" -r:"$MANAGED/UnityEngine.CoreModule.dll" \
  -r:"$MANAGED/UnityEngine.ParticleSystemModule.dll" -r:"$MANAGED/UnityEngine.PhysicsModule.dll" \
  -r:"$MANAGED/UnityEngine.InputLegacyModule.dll" -r:"$MANAGED/UnityEngine.IMGUIModule.dll" \
  -r:"$MANAGED/UnityEngine.TextRenderingModule.dll" -r:"$MANAGED/UnityEngine.UI.dll" Source/Flight.cs Source/Flow.cs Source/Guidance.cs Source/Surface.cs Source/Settings.cs
