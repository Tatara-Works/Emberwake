// Optional in-process signal. Only BCL values cross plugin boundaries.
// The writer holds no Unity objects and refreshes the stamp after rendering.
using System;
namespace EmberInterop
{
internal static class TrailLink
{
    const string Key = "Emberwake.LivePlasma.v1";
    static Tuple<Guid, int[]> Stamp
    {
        get {
            return AppDomain.CurrentDomain.GetData(Key) as Tuple<Guid, int[]>;
        }
    }
    public static void Publish(Guid id, int frame)
    {
        var t = Stamp;
        if (t == null || t.Item1 != id || t.Item2 == null || t.Item2.Length != 1)
        {
            t = Tuple.Create(id, new[] { frame });
            AppDomain.CurrentDomain.SetData(Key, t);
        }
        else
            t.Item2[0] = frame;
    }
    public static void Stop()
    {
        if (Stamp != null)
            AppDomain.CurrentDomain.SetData(Key, null);
    }
    public static bool Active(Guid id, int frame)
    {
        var t = Stamp;
        // LateUpdate order is unspecified. One frame of grace works in either order.
        return id != Guid.Empty && t != null && id == t.Item1 && t.Item2 != null && t.Item2.Length == 1 &&
               unchecked((uint)(frame - t.Item2[0])) <= 1;
    }
}
}
