// Emberwake 0.16.0 | MIT. Wind-space sections reused by all streaks.
using System;
namespace Emberwake
{
internal sealed class Sections
{
    const int Intervals = 64, Stride = Intervals + 1, MaxGrid = 37;
    readonly float[] support = new float[4 * MaxGrid * Stride];
    // Thermal ownership follows the part which actually supplied this edge.
    // Read only while building hull sites, before Finish extrapolates the guide.
    readonly short[] sources = new short[4 * MaxGrid * Stride];
    public int Owner(int band, int edge, int column)
    {
        return sources[(edge * MaxGrid + column) * Stride + band];
    }
    void Offer(int cell, float depth, int owner)
    {
        if (depth <= support[cell]) return;
        support[cell] = depth;
        sources[cell] = (short)owner;
    }
    float nose, increment, step, ox, oy, aft;
    int grid;
    readonly float[] start = new float[4 * MaxGrid * Stride], goal = new float[4 * MaxGrid * Stride];
    V begin, endPose, beginSize, endSize;
    public void Save()
    {
        Array.Copy(support, start, support.Length);
        begin = new V(ox, oy, nose);
        beginSize = new V(step, increment, aft);
    }
    public void Target()
    {
        Array.Copy(support, goal, support.Length);
        endPose = new V(ox, oy, nose);
        endSize = new V(step, increment, aft);
        Show(0);
    }
    public void Show(float u)
    {
        V p = begin + (endPose - begin) * u, size = beginSize + (endSize - beginSize) * u;
        ox = p.x;
        oy = p.y;
        nose = p.z;
        step = size.x;
        increment = size.y;
        aft = size.z;
        for (int i = 0; i < support.Length; i++)
        {
            float a = start[i], b = goal[i];
            support[i] = u >= 1 || a <= -Flow.Miss ? b : b <= -Flow.Miss ? a : a + (b - a) * u;
        }
    }
    public void Begin(int cells, float x0, float y0, float spacing, float start, float end)
    {
        grid = cells;
        step = spacing;
        ox = x0;
        oy = y0;
        nose = start;
        aft = end;
        increment = Math.Max(.001f, (end - start) / Intervals);
        for (int k = 0; k < support.Length; k++)
            support[k] = -Flow.Miss;
    }
    // Four outward directions. For each column record how far the craft
    // extends in either direction. Occupied spaces can overlap at part seams.
    public void Span(int i, int j, float first, float last, int owner = -1)
    {
        int from = Math.Max(0, (int)Math.Floor((first - nose) / increment));
        int to = Math.Min(Intervals, (int)Math.Ceiling((Math.Max(first, last) - nose) / increment));
        float x = ox + step * i, y = oy + step * j;
        int a = (j - 1) * Stride, b = (2 * MaxGrid + i - 1) * Stride;
        int offset = MaxGrid * Stride;
        for (int k = from; k <= to; k++)
        {
            Offer(a + k, x, owner);
            Offer(a + k + offset, -x, owner);
            Offer(b + k, y, owner);
            Offer(b + k + offset, -y, owner);
        }
    }
    public bool Edge(int band, int direction, int column, out V point)
    {
        int k = (direction * MaxGrid + column) * Stride + band;
        float v = support[k];
        if (v <= -Flow.Miss)
        {
            point = new V();
            return false;
        }
        float z = nose + increment * band;
        if ((direction & 1) != 0)
            v = -v;
        point = direction < 2 ? new V(v, oy + (column + 1) * step, z) : new V(ox + (column + 1) * step, v, z);
        return true;
    }
    public void Finish()
    {
        // Outer envelope: climb over a shoulder before reaching it, then
        // relax behind it. Keep a path through gaps between adjacent parts.
        for (int baseIndex = 0; baseIndex < support.Length; baseIndex += Stride)
        {
            int end = baseIndex + Intervals;
            float prev = -Flow.Miss;
            for (int k = baseIndex; k <= end; k++)
            {
                if (support[k] > -Flow.Miss)
                    prev = support[k];
                else
                    support[k] = prev;
            }
            for (int k = end - 1; k >= baseIndex; k--)
                support[k] = Math.Max(support[k], support[k + 1] - 1.35f * increment);
            for (int k = baseIndex + 1; k <= end; k++)
                support[k] = Math.Max(support[k], support[k - 1] - .85f * increment);
            // Smooth stair steps while never lowering the outer constraint.
            float before = support[baseIndex];
            for (int k = baseIndex + 1; k < end; k++)
            {
                float current = support[k];
                support[k] = Math.Max(current, .25f * (before + 2 * current + support[k + 1]));
                before = current;
            }
        }
    }
    public int Path(Site s)
    {
        bool x = Math.Abs(s.normal.x) > Math.Abs(s.normal.y);
        float tangential = x ? (s.p.y - oy) / step : (s.p.x - ox) / step;
        int column = Math.Max(0, Math.Min(grid - 1, (int)Math.Round(tangential) - 1));
        int direction = x ? (s.normal.x > 0 ? 0 : 1) : (s.normal.y > 0 ? 2 : 3);
        return (direction * MaxGrid + column) * Stride;
    }
    public V Guide(V free, int path, float gap, float width, float wave, float release)
    {
        if (path < 0 || free.z >= aft + release)
            return free;
        float f = Math.Max(0, Math.Min(Intervals, (free.z - nose) / increment));
        int k = Math.Min(Intervals - 1, (int)f);
        float left = support[path + k], right = support[path + k + 1];
        if (left <= -Flow.Miss || right <= -Flow.Miss)
            return free;
        int column = path / Stride, dir = column / MaxGrid;
        bool alongX = dir < 2;
        float axis = (dir & 1) == 0 ? 1 : -1;
        float tangent = (alongX ? oy : ox) + step * (1 + column % MaxGrid);
        float clearance = gap * (1 + .14f * wave) + Math.Min(.17f * step, .08f * width);
        float outwards = axis * (left + (right - left) * (f - k) + step * .61f + clearance);
        // Tight clearances allow less drift across a rounded surface.
        float lateral = Math.Min(.12f * step, .31f * gap);
        float shift = Math.Max(-lateral, Math.Min(lateral, (alongX ? free.y : free.x) - tangent));
        V onSkin =
            alongX ? new V(outwards, tangent + shift, free.z) : new V(tangent + shift, outwards, free.z);
        float t = Heat.Sat((free.z - aft) / release);
        return onSkin + (free - onSkin) * (t * t * (3 - 2 * t));
    }
}

// Changes in airflow relative to the ship drive the transient. Integrate the
// phase so changes of rate never jump as a result of accumulated flight time.
internal sealed class Response
{
    const int Bins = 64;
    readonly V[] memory = new V[Bins];
    int head;
    float remainder, phase, forceTimer, hold;
    public bool HasBend
    {
        get {
            return hold > 0;
        }
    }
    V direction;
    public float Strength { get; private set; }
    public float Phase
    {
        get {
            return phase;
        }
    }
    public void Reset()
    {
        Array.Clear(memory, 0, Bins);
        direction = new V();
        Strength = phase = forceTimer = remainder = hold = 0;
        head = 0;
    }
    public void TestTurn() { forceTimer = .32f; }
    public void Advance(float dt, V rate, float pressure, bool preview)
    {
        if (!(dt > 0 && dt <= .1f))
            return;
        if (!rate.Within(12))
            rate = new V();
        if (preview && forceTimer > 0)
        {
            rate = new V(.28f, .55f, 0);
            forceTimer = Math.Max(0, forceTimer - dt);
        }
        else if (!preview)
            forceTimer = 0;
        float magnitude = (float)Math.Sqrt(rate.Dot(rate));
        float loading = preview ? 1 : .65f + .35f * Heat.Sat(pressure / 12);
        if (!(loading >= .65f && loading <= 1))
            loading = .65f;
        float goal = Heat.Sat((magnitude - .018f) / .35f) * loading;
        float blend = 1 - (float)Math.Exp(-dt * (goal > Strength ? 24 : 3.3f));
        Strength += (goal - Strength) * blend;
        V target = magnitude > .001f ? rate * (goal / magnitude) : new V();
        direction = direction + (target - direction) * blend;
        hold = Strength > .001f ? .85f : Math.Max(0, hold - dt);
        phase += dt * (1.32f + 4.4f * Strength);
        remainder += dt;
        while (remainder >= .0125f)
        {
            head = (head + 1) % Bins;
            memory[head] = direction;
            remainder -= .0125f;
        }
    }
    public V Delayed(float seconds)
    {
        float slot = Math.Min(Bins - 2, Math.Max(0, (seconds - remainder) / .0125f));
        int k = (int)slot, index = (head - k + Bins) % Bins;
        return memory[index] + (memory[(index + Bins - 1) % Bins] - memory[index]) * (slot - k);
    }
}
// Each cell or outlet keeps its identity through a scan, even when a new cell
// appears ahead of it in the packed list. A new scan starts at the visible pose.
internal sealed class SiteTrack
{
    readonly Site[] old, start, goal;
    readonly int[] index;
    readonly bool byLane, keepGroups;
    int prior, live, total;
    public SiteTrack(int capacity, int keys, bool lane = false, bool grouped = false)
    {
        old = new Site[capacity];
        start = new Site[capacity];
        goal = new Site[capacity];
        index = new int[keys];
        byLane = lane;
        keepGroups = grouped;
    }
    public void Save(Site[] visible, int n)
    {
        Array.Clear(index, 0, index.Length);
        prior = n;
        Array.Copy(visible, old, n);
        for (int i = 0; i < n; i++)
            index[byLane ? i : old[i].seed] = i + 1;
    }
    public int Target(Site[] fresh, int n)
    {
        total = live = n;
        for (int i = 0; i < n; i++)
        {
            Site b = fresh[i];
            int key = byLane ? i : b.seed;
            int k = index[key] - 1;
            goal[i] = b;
            start[i] = k >= 0 ? old[k] : b;
            if (k < 0)
                start[i].light = 0;
            index[key] = 0;
        }
        if (!byLane)
            for (int i = 0; i < prior && total < fresh.Length; i++)
            {
                if (index[old[i].seed] == 0 || (!keepGroups && old[i].light < .008f))
                    continue;
                goal[total] = start[total] = old[i];
                goal[total++].light = 0;
            }
        return Show(fresh, 0);
    }
    public int Show(Site[] output, float u)
    {
        if (u >= 1)
        {
            Array.Copy(goal, output, live);
            return live;
        }
        for (int i = 0; i < total; i++)
        {
            Site a = start[i], b = goal[i], mix = b;
            mix.p = a.p + (b.p - a.p) * u;
            mix.normal = a.normal + (b.normal - a.normal) * u;
            mix.width = a.width + (b.width - a.width) * u;
            mix.light = a.light + (b.light - a.light) * u;
            mix.lastPath = a.path;
            mix.pathMix = u;
            output[i] = mix;
        }
        return total;
    }
}
// Read-only samples of each procedural panel in the airflow frame.
// No collider, triangle indices or vendor-specific assembly needed.
internal interface IWingSource
{
    void TraceWings(WingEdges edges);
}

internal sealed class WingEdges
{
    public const int Panels = 24, Samples = 96, Capacity = Panels * Samples;
    public readonly Site[] sites = new Site[Capacity];
    public int Count, Visible;
    public float Step;
    const int Directions = 33;
    readonly V[] vertices = new V[32768];
    readonly V[] path = new V[Directions];
    readonly float[] distance = new float[Directions];
    static readonly V[] directions = MakeDirections();
    int n;
    static V[] MakeDirections()
    {
        var d = new V[Directions];
        for (int i = 0; i < Directions; i++)
        {
            double a = (i / (double)(Directions - 1) - .5) * (Math.PI + .012);
            d[i] = new V((float)Math.Sin(a), 0, -(float)Math.Cos(a));
        }
        return d;
    }
    public int Owner = -1;
    public void Begin() { n = 0; Owner = -1; }
    public void Point(V v)
    {
        if (n < vertices.Length && v.Within(220))
            vertices[n++] = v;
    }
    V Farthest(V v)
    {
        float best = -1;
        V end = v;
        for (int j = 0; j < n; j++)
        {
            V a = vertices[j] - v;
            float r = a.x * a.x + a.y * a.y;
            if (r > best)
            {
                end = vertices[j];
                best = r;
            }
        }
        return end;
    }
    public bool Finish(int panel)
    {
        if (n < 3 || panel < 0 || panel >= Panels || Count > Capacity - Samples)
            return false;
        V a = Farthest(vertices[0]);
        V axis = Farthest(a) - a;
        axis.z = 0;
        float span = (float)Math.Sqrt(axis.Dot(axis));
        if (span < .15f * Step)
            return false;
        axis = axis * (1 / span);
        // Orient the same end outward through a roll.
        V middle = a + axis * (span * .5f);
        float side = axis.Dot(middle);
        if (side < -.01f * Step ||
            (Math.Abs(side) <= .01f * Step && (Math.Abs(axis.x) > Math.Abs(axis.y) ? axis.x : axis.y) < 0))
            axis = axis * (-1);
        int m = 0;
        // Trace the convex leading arc in span/wind coordinates. Keep
        // 3D locations so dihedral and deflected panels stay attached.
        for (int i = 0; i < Directions; i++)
        {
            V dir = axis * directions[i].x;
            dir.z = directions[i].z;
            float best = -Flow.Miss;
            int at = 0;
            for (int j = 0; j < n; j++)
            {
                float d = vertices[j].Dot(dir);
                if (d > best)
                {
                    at = j;
                    best = d;
                }
            }
            V p = vertices[at];
            if (m > 0)
            {
                V gap = p - path[m - 1];
                float len = (float)Math.Sqrt(gap.Dot(gap));
                if (len < .012f * Step)
                    continue;
                distance[m] = distance[m - 1] + len;
            }
            path[m++] = p;
        }
        if (m < 2 || distance[m - 1] < .30f * Step)
            return false;
        // Discard the chord along the inboard joint on paired panels.
        if (m >= 3 && Math.Abs(path[0].Dot(axis)) < .28f * span &&
            Math.Abs((path[1] - path[0]).Dot(axis)) < .012f * span)
        {
            float offset = distance[1];
            m--;
            for (int j = 0; j < m; j++)
            {
                path[j] = path[j + 1];
                distance[j] = distance[j + 1] - offset;
            }
        }
        float spacing = distance[m - 1] / (Samples - 1);
        int k = 1;
        for (int i = 0; i < Samples; i++)
        {
            float d = i * spacing;
            while (k < m - 1 && d > distance[k])
                k++;
            float length = distance[k] - distance[k - 1];
            V delta = path[k] - path[k - 1];
            V p = path[k - 1] + delta * Heat.Sat((d - distance[k - 1]) / length);
            V normal = axis * (delta.z / length);
            normal.z = -Math.Abs(delta.Dot(axis) / length);
            // Dim the inboard seam of a joined pair. Keep a bright leading point.
            float facing = Heat.Sat(-normal.z);
            float light = .46f + .54f * facing;
            if (normal.Dot(p - new V(0, 0, p.z)) < -.08f * Step)
                light *= .24f + .76f * facing;
            Site s = new Site(p, normal, panel * Samples + i, Owner);
            s.light = light;
            s.width = spacing;
            sites[Count++] = s;
        }
        Visible++;
        return true;
    }
}
// Keep the same leading-edge seed when the vessel part list changes.
internal sealed class WingSlots
{
    readonly object[] owners = new object[WingEdges.Panels];
    readonly bool[] used = new bool[WingEdges.Panels];
    public readonly int[] ids = new int[WingEdges.Panels];
    public void Clear() { Array.Clear(owners, 0, owners.Length); }
    public void Match(object[] parts, int count)
    {
        Array.Clear(used, 0, used.Length);
        for (int i = 0; i < count; i++)
        {
            ids[i] = -1;
            for (int j = 0; j < owners.Length; j++)
                if (!used[j] && ReferenceEquals(owners[j], parts[i]))
                {
                    ids[i] = j;
                    used[j] = true;
                    break;
                }
        }
        // Prefer an unused slot so departing panels can fade in place.
        for (int i = 0; i < count; i++)
        {
            if (ids[i] >= 0) continue;
            int free = -1;
            for (int j = 0; j < owners.Length; j++)
                if (!used[j])
                {
                    free = j;
                    if (owners[j] == null) break;
                }
            ids[i] = free;
            used[free] = true;
            owners[free] = parts[i];
        }
        for (int j = 0; j < owners.Length; j++)
            if (!used[j]) owners[j] = null;
    }
}
// Procedural parts often have a collision hull covering only the centre
// section. One fresh, wind-space triangle snapshot feeds both the hull and
// leading edge. Never reuse a deformed mesh by instance ID alone.
internal interface IWingGrid
{
    WingGrid Grid { get; }
}
internal sealed class WingGrid
{
    public const int MaxVertices = 98304, MaxIndices = 196608;
    readonly V[] points = new V[MaxVertices];
    readonly bool[] referenced = new bool[MaxVertices];
    readonly int[] indices = new int[MaxIndices];
    struct Range
    {
        public int v0,v1,i0,i1;
    }
    readonly Range[] span = new Range[Flow.MaxParts];
    V low,high;
    int v0,i0,tests;
    const int TestBudget = 180000;
    internal int SampleTests { get { return tests; } }
    internal int RetriedPanels { get; private set; }
    internal int RecoveredPanels { get; private set; }
    public int Vertices { get; private set; }
    public int Indices { get; private set; }
    public void Reset()
    {
        Array.Clear(span,0,span.Length);
        Vertices=Indices=tests=RetriedPanels=RecoveredPanels=0;
    }
    public void Begin()
    {
        v0=Vertices; i0=Indices;
        low=new V(Flow.Miss,Flow.Miss,Flow.Miss);
        high=low*(-1);
    }
    public void Abort() { Vertices=v0; Indices=i0; }
    public void Vertex(V p)
    {
        referenced[Vertices]=false;
        points[Vertices++]=p;
    }
    void Use(int i)
    {
        indices[Indices++]=i;
        if(referenced[i]) return;
        referenced[i]=true;
        V p=points[i];
        low=new V(Math.Min(low.x,p.x),Math.Min(low.y,p.y),Math.Min(low.z,p.z));
        high=new V(Math.Max(high.x,p.x),Math.Max(high.y,p.y),Math.Max(high.z,p.z));
    }
    public void Triangle(int start,int a,int b,int c)
    {
        if(a<0||b<0||c<0||a>=Vertices-start||b>=Vertices-start||c>=Vertices-start||
           a==b||b==c||a==c||Indices>MaxIndices-3) return;
        a+=start;b+=start;c+=start;
        if(!points[a].Within(215)||!points[b].Within(215)||!points[c].Within(215)) return;
        V ab=points[b]-points[a],ac=points[c]-points[a];
        V cross=new V(ab.y*ac.z-ab.z*ac.y,ab.z*ac.x-ab.x*ac.z,ab.x*ac.y-ab.y*ac.x);
        if(cross.Dot(cross)<1e-16f) return;
        Use(a); Use(b); Use(c);
    }
    public bool Finish(int index,out Solid shape)
    {
        shape=new Solid();
        if(Indices<=i0||index<0||index>=span.Length) { Abort(); return false; }
        V r=(high-low)*.5f;
        r=new V(Math.Max(.003f,r.x),Math.Max(.003f,r.y),Math.Max(.003f,r.z));
        shape=new Solid((low+high)*.5f,new V(1,0,0),new V(0,1,0),new V(0,0,1),r);
        shape.round=false;
        if(!shape.Valid){Abort(); return false;}
        span[index]=new Range {v0=v0,v1=Vertices,i0=i0,i1=Indices};
        return true;
    }
    public bool Has(int index) {return span[index].i1>0;}
    public void Outline(int index,WingEdges edges)
    {
        Range range=span[index];
        edges.Owner=index;
        for(int i=range.v0;i<range.v1;i++)
            if(referenced[i])edges.Point(points[i]);
    }
    // Two-sided depth rasterization, in metres. Untouched cells stay
    // empty. On exhaustion the caller discards the partial pass and falls
    // back to its normal collider queries for the entire part.
    public int Raster(int index,float ox,float oy,float step,int stride,int left,int right,
                      int bottom,int top,float[] front,float[] rear)
    {
        Range range=span[index];
        if(range.i1==0 || tests>=TestBudget)return -1;
        for(int j=bottom;j<=top;j++)for(int i=left;i<=right;i++)
        {
            front[j*stride+i]=Flow.Miss;rear[j*stride+i]=-Flow.Miss;
        }
        // 09A: keep a complete centre pass unchanged. A thin panel may fall
        // between adjacent rays. Only in that case, test four points within
        // each cell and accumulate front and rear directly in the same arrays.
        int hits=RasterAt(range,ox,oy,step,stride,left,right,bottom,top,front,rear);
        if(hits!=0)return hits;
        RetriedPanels++;
        float offset=.25f*step;
        for(int j=-1;j<=1;j+=2)for(int i=-1;i<=1;i+=2)
        {
            int added=RasterAt(range,ox+i*offset,oy+j*offset,step,stride,left,right,
                               bottom,top,front,rear);
            if(added<0)return -1; // Caller discards the entire partial panel.
            hits+=added; // Only counts cells first touched in this pass.
        }
        if(hits>0)RecoveredPanels++;
        // A completely edge-on mesh may genuinely have no area in projection.
        return hits;
    }
    int RasterAt(Range range,float ox,float oy,float step,int stride,int left,int right,
                 int bottom,int top,float[] front,float[] rear)
    {
        int hits=0;
        float inv=1/step;
        for(int k=range.i0;k<range.i1;k+=3)
        {
            V a=points[indices[k]],b=points[indices[k+1]],c=points[indices[k+2]];
            V ab=b-a,ac=c-a;
            float area=ab.x*ac.y-ab.y*ac.x;
            if(Math.Abs(area)<1e-10f)continue;
            float scale=1/area;
            int x0=Math.Max(left,(int)Math.Ceiling((Math.Min(a.x,Math.Min(b.x,c.x))-ox)*inv-.0001f));
            int x1=Math.Min(right,(int)Math.Floor((Math.Max(a.x,Math.Max(b.x,c.x))-ox)*inv+.0001f));
            int y0=Math.Max(bottom,(int)Math.Ceiling((Math.Min(a.y,Math.Min(b.y,c.y))-oy)*inv-.0001f));
            int y1=Math.Min(top,(int)Math.Floor((Math.Max(a.y,Math.Max(b.y,c.y))-oy)*inv+.0001f));
            if(x1<x0||y1<y0)continue;
            int cost=(x1-x0+1)*(y1-y0+1);
            if(cost>TestBudget-tests) { tests=TestBudget; return -1; }
            tests+=cost;
            for(int j=y0;j<=y1;j++)for(int i=x0;i<=x1;i++)
            {
                float x=ox+i*step-a.x,y=oy+j*step-a.y;
                float u=(x*ac.y-y*ac.x)*scale,v=(ab.x*y-ab.y*x)*scale;
                if(u<-.00002f||v<-.00002f||u+v>1.00002f)continue;
                int h=j*stride+i;
                float z=a.z+ab.z*u+ac.z*v;
                if(front[h]==Flow.Miss)hits++;
                front[h]=Math.Min(front[h],z);
                rear[h]=Math.Max(rear[h],z);
            }
        }
        return hits;
    }
}
}
