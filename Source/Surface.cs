// Emberwake 0.16.0 | MIT. Optional per-part CPU collision queries.
// No collision changes, scene raycasts, mesh edits, or additional cameras.
using UnityEngine;
namespace Emberwake
{
internal sealed class Surface : ISurface, IVisualTip, IWingSource, IWingGrid
{
    public int WingMode = 1; // 0 off, 1 known procedural parts, 2 broader wing search
    public int WingCandidates { get; private set; }
    public int WingMeshes { get; private set; }
    public int WingColliders { get; private set; }
    readonly Part[] wingParts = new Part[WingEdges.Panels];
    readonly System.Collections.Generic.List<Vector3> wingPoints =
        new System.Collections.Generic.List<Vector3>(32768);
    readonly System.Collections.Generic.List<MeshFilter> wingFilters =
        new System.Collections.Generic.List<MeshFilter>(32);
    readonly System.Collections.Generic.List<MeshCollider> wingColliders =
        new System.Collections.Generic.List<MeshCollider>(8);
    static bool Contains(string s, string text)
    {
        return s != null && s.IndexOf(text, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
    static bool Procedural(string s)
    {
        return Contains(s, "wingprocedural") || Contains(s, "proceduralwing") || Contains(s, "pwing") ||
               (Contains(s, "procedural") &&
                (Contains(s, "wing") || Contains(s, "b9") || Contains(s, "controlsurface")));
    }
    public bool ConsiderWing(Part p,out Solid shape)
    {
        shape=new Solid();
        if (WingMode == 0 || WingCandidates >= WingEdges.Panels)
            return false;
        string name = p.partInfo != null ? p.partInfo.name : p.name;
        bool procedural = Procedural(name);
        bool include = procedural;
        if (WingMode == 2)
            include |= Contains(name, "wing") || Contains(name, "elevon") || Contains(name, "aero") ||
                       Contains(name, "controlsurf") || Contains(name, "b9");
        var modules = p.Modules;
        if (!procedural && modules != null)
        {
            for (int j = 0; j < modules.Count; j++)
            {
                var mod = modules[j];
                if (mod == null)
                    continue;
                string id = mod.moduleName;
                if (Procedural(id) || Procedural(mod.GetType().Name))
                {
                    include = procedural = true;
                    break;
                }
                if (WingMode == 2 && (Contains(id, "liftingSurface") || Contains(id, "ControlSurface")))
                    include = true;
            }
        }
        if(!include)return false;
        int candidate=WingCandidates++;
        wingParts[candidate]=p;
        wingOwners[candidate]=-1;
        namedWing[candidate] = false;
        if (!procedural) return false;
        try { return Snapshot(p, candidate, out shape); }
        catch (System.Exception e)
        {
            if (!warned)
                UnityEngine.Debug.LogWarning("[Emberwake] Wing mesh unavailable. Using collider. " + e.GetType().Name);
            warned = true;
            return false;
        }
    }
    public WingGrid Grid { get; private set; }
    readonly bool[] namedWing = new bool[WingEdges.Panels];
    readonly int[] wingOwners=new int[WingEdges.Panels];
    readonly System.Collections.Generic.List<int> triangles=new System.Collections.Generic.List<int>(4096);
    static bool Usable(MeshFilter f,Part owner)
    {
        if(!f || !f.gameObject.activeInHierarchy || f.GetComponentInParent<Part>()!=owner)return false;
        var r=f.GetComponent<MeshRenderer>();
        return r && r.enabled;
    }
    static bool Shell(string name)
    {
        return string.Equals(name,"section",System.StringComparison.OrdinalIgnoreCase) ||
               string.Equals(name,"frame",System.StringComparison.OrdinalIgnoreCase) ||
               string.Equals(name,"surface",System.StringComparison.OrdinalIgnoreCase);
    }
    static bool Edge(string name)
    {
        return name.StartsWith("edge_leading_type",System.StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("edge_trailing_type",System.StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("edge_type",System.StringComparison.OrdinalIgnoreCase);
    }
    bool Snapshot(Part p, int candidate,out Solid shape)
    {
        shape=new Solid();
        wingFilters.Clear();
        p.GetComponentsInChildren<MeshFilter>(false,wingFilters);
        bool named=false;
        foreach(var f in wingFilters)
            if(Usable(f,p) && Shell(f.gameObject.name)){named=true; break;}
        // B9 keeps alternate edge variants and helper renderers in the
        // hierarchy. Use its active shell and edge set, never child parts.
        if (!named) return false;
        namedWing[candidate] = true;
        if(Grid==null)Grid=new WingGrid();
        Grid.Begin();
        int pieces=0, budget=MaxVertices;
        bool primary=false;
        try
        {
            foreach(var f in wingFilters)
            {
                if(!Usable(f,p))continue;
                string name=f.gameObject.name;
                if(!Shell(name)&&!Edge(name))continue;
                Mesh mesh=f.sharedMesh;
                if(!mesh||mesh.vertexCount<3)continue;
                if(!mesh.isReadable || mesh.vertexCount>budget || mesh.vertexCount>verticesLeft ||
                   meshesLeft<=0 || Grid.Vertices+mesh.vertexCount>WingGrid.MaxVertices ||
                   mesh.subMeshCount>32){Grid.Abort(); return false;}
                int start=Grid.Vertices, before=Grid.Indices;
                wingPoints.Clear();
                mesh.GetVertices(wingPoints);
                verticesLeft-=wingPoints.Count;
                budget-=wingPoints.Count;
                meshesLeft--;
                Matrix4x4 mat=f.transform.localToWorldMatrix;
                Vector3 delta=f.transform.position-origin;
                for(int k=0;k<wingPoints.Count;k++)
                {
                    Vector3 pos=delta+mat.MultiplyVector(wingPoints[k]);
                    Grid.Vertex(new V(Vector3.Dot(pos,across),Vector3.Dot(pos,up),Vector3.Dot(pos,wind)));
                }
                for(int sub=0;sub<mesh.subMeshCount;sub++)
                {
                    if(mesh.GetTopology(sub)!=MeshTopology.Triangles)continue;
                    if(mesh.GetIndexCount(sub)>WingGrid.MaxIndices-Grid.Indices){Grid.Abort();return false;}
                    triangles.Clear();
                    mesh.GetTriangles(triangles,sub);
                    for(int k=0;k+2<triangles.Count;k+=3)
                        Grid.Triangle(start,triangles[k],triangles[k+1],triangles[k+2]);
                }
                if(Grid.Indices>before){pieces++;primary|=Shell(name);}
            }
            if(!primary){Grid.Abort();return false;}
            if(!Grid.Finish(total,out shape))return false;
            wingOwners[candidate]=total;
            WingMeshes+=pieces;
            return true;
        }
        catch
        {
            Grid.Abort();
            throw;
        }
    }
    int verticesLeft, meshesLeft;
    bool SamplePanel(WingEdges edges, Mesh m, Transform t)
    {
        if (m == null || !m.isReadable || m.vertexCount < 3 || m.vertexCount > verticesLeft ||
            m.vertexCount > MaxVertices || meshesLeft <= 0)
            return false;
        wingPoints.Clear();
        m.GetVertices(wingPoints);
        verticesLeft -= wingPoints.Count;
        meshesLeft--;
        var matrix = t.localToWorldMatrix;
        Vector3 delta = t.position - origin;
        for (int j = 0; j < wingPoints.Count; j++)
        {
            Vector3 p = delta + matrix.MultiplyVector(wingPoints[j]);
            edges.Point(new V(Vector3.Dot(p, across), Vector3.Dot(p, up), Vector3.Dot(p, wind)));
        }
        return wingPoints.Count >= 3;
    }
    // A shielded or detached part can reorder every remaining panel.
    // Preserve its neighbours' interpolation seeds across such scans.
    readonly WingSlots slots = new WingSlots();
    bool warned;
    public void TraceWings(WingEdges edges)
    {
        if (WingMode == 0)
            return;
        slots.Match(wingParts, WingCandidates);
        for (int i = 0; i < WingCandidates; i++)
        {
            Part p = wingParts[i];
            if (p == null)
                continue;
            try
            {
                edges.Begin();
                if(wingOwners[i]>=0)
                {
                    Grid.Outline(wingOwners[i],edges);
                    edges.Finish(slots.ids[i]);
                    continue;
                }
                if(verticesLeft<3||meshesLeft<=0)continue;
                // Non-grid, optional broad wing tracing uses the same scan index.
                for (int k=0; k<total; k++)
                    if (owners[k]==p) { edges.Owner=k; break; }
                wingFilters.Clear();
                if (!namedWing[i]) p.GetComponentsInChildren<MeshFilter>(false, wingFilters);
                bool found = false;
                foreach (var f in wingFilters)
                {
                    if (f == null || f.GetComponentInParent<Part>() != p)
                        continue;
                    var r = f.GetComponent<MeshRenderer>();
                    if (r == null || !r.enabled)
                        continue;
                    if (SamplePanel(edges, f.sharedMesh, f.transform))
                    {
                        WingMeshes++;
                        found = true;
                    }
                }
                if (!found)
                {
                    wingColliders.Clear();
                    p.GetComponentsInChildren<MeshCollider>(false, wingColliders);
                    foreach (var c in wingColliders)
                    {
                        if (c == null || !c.enabled || c.isTrigger || c.GetComponentInParent<Part>() != p)
                            continue;
                        if (SamplePanel(edges, c.sharedMesh, c.transform))
                            WingColliders++;
                    }
                }
                edges.Finish(slots.ids[i]);
            }
            catch (System.Exception e)
            {
                if (!warned)
                    UnityEngine.Debug.LogWarning("[Emberwake] Skipping wing outline. " + e.GetType().Name);
                warned = true;
            }
        }
    }
    // Read only the visible, static meshes of candidate parts at the front.
    // Cache a bounded CPU copy. Never instantiate, alter or upload a mesh.
    const int MeshSlots = 8, MaxVertices = 32768;
    readonly Mesh[] models = new Mesh[MeshSlots];
    readonly Vector3[][] points = new Vector3[MeshSlots][];
    readonly System.Collections.Generic.List<MeshFilter>[] filters =
        new System.Collections.Generic.List<MeshFilter>[Flow.MaxParts];
    readonly Part[] filterOwners = new Part[Flow.MaxParts];
    int replace;
    bool skipVisual;
    Vector3[] Vertices(Mesh m)
    {
        for (int j = 0; j < MeshSlots; j++)
            if (models[j] == m)
                return points[j];
        Vector3[] v = m.vertices;
        models[replace] = m;
        points[replace] = v;
        replace = (replace + 1) % MeshSlots;
        return v;
    }
    public bool TryTip(Solid[] shapes, int n, V front, float step, float lengthOfHull, out V tip)
    {
        tip = front;
        if (skipVisual)
            return false;
        try
        {
            int remaining = 65536, available = MeshSlots;
            for (int i = 0; i < n && available > 0; i++)
            {
                Solid s = shapes[i];
                if (!s.Valid || (Grid!=null && Grid.Has(i)) ||
                    s.c.z - s.HalfLength > front.z + System.Math.Max(2 * step, .08f * lengthOfHull))
                    continue;
                Part part = owners[i];
                if (part == null)
                    continue;
                // Procedural meshes can deform without a new mesh ID.
                // Avoid the static nose cache even on a budget fallback.
                bool dynamic = false;
                for (int j = 0; j < WingCandidates; j++)
                    if (wingParts[j] == part) { dynamic = true; break; }
                if (dynamic) continue;
                if (filterOwners[i] != part)
                {
                    filters[i] = part.FindModelComponents<MeshFilter>();
                    filterOwners[i] = part;
                }
                var list = filters[i];
                if (list == null)
                    continue;
                foreach (var f in list)
                {
                    if (available <= 0)
                        break;
                    if (f == null || !f.gameObject.activeInHierarchy || f.GetComponentInParent<Part>()!=part)
                        continue;
                    var r = f.GetComponent<MeshRenderer>();
                    if (r == null || !r.enabled)
                        continue;
                    var m = f.sharedMesh;
                    if (m == null || !m.isReadable || m.vertexCount < 3 || m.vertexCount > MaxVertices ||
                        m.vertexCount > remaining)
                        continue;
                    var pts = Vertices(m);
                    remaining -= pts.Length;
                    available--;
                    var matrix = f.transform.localToWorldMatrix;
                    Vector3 basePos = f.transform.position - origin;
                    Vector3 z = new Vector3(Vector3.Dot(wind, matrix.MultiplyVector(Vector3.right)),
                                            Vector3.Dot(wind, matrix.MultiplyVector(Vector3.up)),
                                            Vector3.Dot(wind, matrix.MultiplyVector(Vector3.forward)));
                    float z0 = Vector3.Dot(basePos, wind);
                    float best = tip.z - z0;
                    int at = -1;
                    for (int j = 0; j < pts.Length; j++)
                    {
                        float d = Vector3.Dot(pts[j], z);
                        if (d < best)
                        {
                            best = d;
                            at = j;
                        }
                    }
                    if (at < 0)
                        continue;
                    // Average the foremost face so flat caps do not select an arbitrary corner.
                    Vector3 sum = Vector3.zero;
                    int hits = 0;
                    for (int j = 0; j < pts.Length; j++)
                        if (Vector3.Dot(pts[j], z) <= best + .025f * step)
                        {
                            sum += pts[j];
                            hits++;
                        }
                    Vector3 p = basePos + matrix.MultiplyVector(sum / System.Math.Max(1, hits));
                    V q = new V(Vector3.Dot(p, across), Vector3.Dot(p, up), best + z0);
                    if (q.Within(290) && System.Math.Abs(q.x - s.c.x) < s.Width + 2 * step &&
                        System.Math.Abs(q.y - s.c.y) < s.Height + 2 * step &&
                        q.z >= s.c.z - s.HalfLength - .40f * lengthOfHull)
                        tip = q;
                }
            }
        }
        catch (System.Exception e)
        {
            // A modded renderer can decline CPU reads. Keep the collider scan working.
            skipVisual = true;
            UnityEngine.Debug.LogWarning("[Emberwake] Visual tip unavailable. Using collision profile. " +
                                         e.GetType().Name);
            tip = front;
        }
        return tip.z < front.z;
    }
    const int MaxQueries = 8192, MaxPerPart = 32;
    readonly Part[] owners = new Part[Flow.MaxParts];
    readonly Collider[][] cache = new Collider[Flow.MaxParts][];
    readonly Collider[] active = new Collider[MaxPerPart];
    int total, count;
    float refreshAt;
    Vector3 origin, across, up, wind;
    float start, length;
    public int Queries { get; private set; }
    public bool Capped { get; private set; }
    public void Clear()
    {
        ClearParts();
        System.Array.Clear(wingParts, 0, wingParts.Length);
        wingFilters.Clear();
        wingColliders.Clear();
        slots.Clear();
        if (Grid != null) Grid.Reset();
        WingCandidates = WingMeshes = WingColliders = 0;
        warned = false;
        System.Array.Clear(models, 0, models.Length);
        System.Array.Clear(points, 0, points.Length);
        replace = 0;
        skipVisual = false;
    }
    void ClearParts()
    {
        System.Array.Clear(filters, 0, filters.Length);
        System.Array.Clear(filterOwners, 0, filterOwners.Length);
        System.Array.Clear(owners, 0, owners.Length);
        System.Array.Clear(cache, 0, cache.Length);
        System.Array.Clear(active, 0, active.Length);
        count = total = 0;
        refreshAt = 0;
    }
    public void Begin(Vector3 anchor, Quaternion rotation, float now)
    {
        if (now >= refreshAt)
        {
            ClearParts();
            refreshAt = now + 2;
        }
        System.Array.Clear(wingParts, 0, WingCandidates);
        WingCandidates = WingMeshes = WingColliders = 0;
        if(Grid!=null)Grid.Reset();
        verticesLeft = 98304;
        meshesLeft = 96;
        origin = anchor;
        across = rotation * Vector3.right;
        up = rotation * Vector3.up;
        wind = rotation * Vector3.forward;
        total = Queries = 0;
        Capped = false;
    }
    public void Register(Part p)
    {
        int i = total++;
        if (owners[i] != p)
        {
            owners[i] = p;
            cache[i] = p.GetPartColliders();
        }
    }
    public bool Select(int index, Solid bounds, int cells)
    {
        count = 0;
        var colliders = cache[index];
        if (colliders == null)
            return false;
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider c = colliders[i];
            if (c == null || !c.enabled || c.isTrigger || !c.gameObject.activeInHierarchy ||
                c.GetComponentInParent<Part>()!=owners[index])
                continue;
            if (count == MaxPerPart)
            {
                Capped = true;
                return false;
            }
            active[count++] = c;
        }
        // Budget whole parts to avoid a seam halfway across a wing.
        if (Queries + 2 * cells * count > MaxQueries)
        {
            Capped = true;
            return false;
        }
        float reach = bounds.r.x + bounds.r.y + bounds.r.z + .5f;
        start = bounds.c.z - reach;
        length = 2 * reach;
        return count > 0;
    }
    public float Rear { get; private set; }
    public float Front(float x, float y)
    {
        Vector3 point = origin + across * x + up * y + wind * start;
        Ray ray = new Ray(point, wind);
        float best = Flow.Miss;
        Rear = -Flow.Miss;
        Ray reverse = new Ray(point + wind * length, -wind);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit;
            Queries++;
            if (active[i].Raycast(ray, out hit, length) && hit.distance >= 0 && hit.distance <= length)
            {
                best = Mathf.Min(best, start + hit.distance);
                Queries++;
                if (active[i].Raycast(reverse, out hit, length) && hit.distance >= 0 &&
                    hit.distance <= length)
                    Rear = Mathf.Max(Rear, start + length - hit.distance);
            }
        }
        return best;
    }
}
}
