#!/bin/sh
set -eu
cd "$(dirname "$0")"
: "${MANAGED:?Set MANAGED to KSP_x64_Data/Managed or the KSP 1.12.5 reference directory}"
mkdir -p GameData/Emberwake/Plugins
"${MCS:-mcs}" -define:EMBERWAKE -resource:Mission.png,Tatara.Mission.png -define:TATARA_BADGE -r:"$MANAGED/UnityEngine.ImageConversionModule.dll" -nostdlib -noconfig -r:"$MANAGED/mscorlib.dll" -r:"$MANAGED/System.dll" -r:"$MANAGED/System.Core.dll" -target:library -optimize+ -warnaserror -out:GameData/Emberwake/Plugins/Emberwake.dll \
  -r:"$MANAGED/Assembly-CSharp.dll" -r:"$MANAGED/Assembly-CSharp-firstpass.dll" \
  -r:"$MANAGED/UnityEngine.dll" -r:"$MANAGED/UnityEngine.CoreModule.dll" \
  -r:"$MANAGED/UnityEngine.ParticleSystemModule.dll" -r:"$MANAGED/UnityEngine.PhysicsModule.dll" \
  -r:"$MANAGED/UnityEngine.InputLegacyModule.dll" -r:"$MANAGED/UnityEngine.IMGUIModule.dll" \
  -r:"$MANAGED/UnityEngine.TextRenderingModule.dll" -r:"$MANAGED/UnityEngine.UI.dll" Source/LayerObserver.cs Source/Capture.cs Source/SceneSample.cs Source/EmberPanel.cs Source/TrailLink.cs Source/Flight.cs Source/Panel.cs Source/Flow.cs Source/Realism.cs Source/Capsule.cs Source/CapsuleParts.cs Source/Guidance.cs Source/Surface.cs Source/Settings.cs Source/BowTrace.cs Source/BowLens.cs Source/OpticsPanel.cs
