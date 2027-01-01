// Emberwake · MIT. 08W shield-first visual reference, no game dependencies.
using System;
namespace Emberwake
{
internal static class Capsule
{
    // Central pressure-rise distances on 2.5 m capsule, cold wall: 0.364 and 0.360 m.
    // Rounded mean / diameter. A guide for the bow, never an emission boundary.
    internal const float BowRatio = .145f;
    static float Rise(float v, float a, float b)
    {
        float t = Heat.Sat((v - a) / (b - a));
        return t * t * (3 - 2 * t);
    }
    // In the wind frame +Z is downstream. A tail-first preview on a
    // conventional pod puts its forward control axis along positive Z.
    public static float Weight(Flow f, V forward, float bodyLength, float heat, float evidence)
    {
        if (!f.Realism || !f.Adaptive || f.WingPanels != 0 || f.SkinCount == 0 ||
            !(evidence > 0 && evidence <= 1 && heat > .25f && heat <= 1 &&
              bodyLength > 0 && bodyLength < 100 && f.Area > 0 && f.Area < 2000 &&
              f.Bluntness > .20f && f.Bluntness <= 1.01f && f.ResponseWeight > 0 &&
              f.ResponseWeight <= 1.01f && forward.z > .81915f && forward.Within(1.01f) &&
              Math.Abs(forward.Dot(forward) - 1) < .025f))
            return 0;
        float diameter = 2f * (float)Math.Sqrt(f.Area / Math.PI);
        float aspect = bodyLength / diameter;
        // Smooth artistic confidence thresholds, not physical boundaries.
        // Reject bare discs, elongated stages, edge-on shields and tumbling craft.
        float shape = Rise(aspect, .16f, .44f) * (1 - Rise(aspect, 1.20f, 1.95f));
        return Heat.Sat(evidence * shape * f.ResponseWeight *
                        Rise(f.Bluntness, .20f, .62f) *
                        Rise(forward.z, .81915f, .97815f) * Rise(heat, .25f, .67f));
    }
    // Blend a visual stand-off, preserving the Realism user's bow multiplier.
    public static float Gap(float original, float diameter, float userStandOff, float weight)
    {
        if (!(weight > 0 && weight <= 1 && diameter > 0 && diameter < 60 &&
              userStandOff >= 0 && userStandOff <= 3)) return original;
        float target = Math.Min(2.25f, diameter * BowRatio * (userStandOff / .55f));
        return original + weight * (target - original);
    }
}
}
