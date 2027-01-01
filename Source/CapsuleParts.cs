// Emberwake · MIT. Evaluate during the existing geometry scan only.
// Module names and transforms are read only. Nothing is cached across vessels.
using System;
using UnityEngine;
namespace Emberwake
{
internal static class CapsuleParts
{
    static bool Wing(string id)
    {
        return id != null && (id.IndexOf("wing", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              id.IndexOf("elevon", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              id.IndexOf("controlsurface", StringComparison.OrdinalIgnoreCase) >= 0);
    }
    public static float Evidence(Vessel v)
    {
        if (v == null || v.parts == null || v.parts.Count == 0 || v.parts.Count > Flow.MaxParts) return 0;
        Transform axis = v.ReferenceTransform;
        if (axis == null) return 0;
        Vector3 up = axis.up, origin = axis.position;
        bool pod = false, shield = false;
        float commandZ = float.NegativeInfinity, shieldZ = float.PositiveInfinity;
        for (int i = 0; i < v.parts.Count; ++i)
        {
            Part p = v.parts[i];
            if (p == null || p.Modules == null || p.transform == null) return 0;
            if (p.partInfo != null && Wing(p.partInfo.name)) return 0;
            bool command = false, ablator = false, lift = false;
            var modules = p.Modules;
            for (int j = 0; j < modules.Count; ++j)
            {
                var m = modules[j];
                if (m == null) continue;
                if (m is ModuleEngines || m is ModuleControlSurface || m is ModuleResourceIntake ||
                    Wing(m.moduleName)) return 0;
                if (m is ModuleCommand) command = true;
                if (m is ModuleAblator) ablator = true;
                if (m is ModuleLiftingSurface) lift = true;
            }
            if (lift && !command && !ablator) return 0;
            if (!command && !ablator) continue;
            float z = Vector3.Dot(p.transform.position - origin, up);
            if (command)
            {
                commandZ = Math.Max(commandZ, z);
                if (p.CrewCapacity > 0) pod = true;
            }
            if (ablator)
            {
                shield = true;
                if (!p.ShieldedFromAirstream) shieldZ = Math.Min(shieldZ, z);
            }
        }
        // An exposed ablator must be on the command part or behind it in
        // the control frame. A bare crew pod is a low-confidence fallback.
        if (shield) return shieldZ <= commandZ ? 1f : 0f;
        return pod ? .30f : 0f;
    }
}
}
