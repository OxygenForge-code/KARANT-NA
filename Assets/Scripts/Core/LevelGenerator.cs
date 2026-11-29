using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public class LevelGenerator : MonoBehaviour
{
    public const int GW = 64;
    public const int GH = 48;
    public const float Cell = 3.2f;
    public const float WallH = 3.3f;

    public bool[,] Floor;
    public List<RectInt> Rooms = new List<RectInt>();
    public Vector3 SpawnPoint;
    public Vector3 SpawnForward;
    public Vector3 ExitPoint;
    public Vector3 BreakerPoint;
    public List<Vector3> FusePoints = new List<Vector3>();
    public Vector3 Center;
    public System.Random Rng;

    Transform shellRoot;
    Transform propRoot;
    Transform lightRoot;
    readonly List<Vector3> lightPositions = new List<Vector3>();
    public readonly List<Light> Lights = new List<Light>();
    Material bloodMat;

    class Node
    {
        public RectInt rect;
        public Node a;
        public Node b;
        public bool IsLeaf { get { return a == null; } }
    }

    public static Vector3 CellCenter(int x, int z)
    {
        return new Vector3((x + 0.5f) * Cell, 0f, (z + 0.5f) * Cell);
    }

    public Vector3 RoomCenter(RectInt r)
    {
        return CellCenter(r.x + r.width / 2, r.y + r.height / 2);
    }

    public void Generate(int seed)
    {
        Rng = new System.Random(seed);
        Floor = new bool[GW, GH];
        Center = new Vector3(GW * Cell * 0.5f, 0f, GH * Cell * 0.5f);

        Node root = Split(new RectInt(2, 2, GW - 4, GH - 4), 0);
        CollectRooms(root);
        Connect(root);
        BuildShell();
        BuildDetail();
        PlaceObjectives();
        BuildNav();
    }

    // ---------- layout ----------

    Node Split(RectInt r, int depth)
    {
        Node n = new Node { rect = r };
        bool canX = r.width >= 12;
        bool canY = r.height >= 12;
        if (depth >= 8 || (!canX && !canY)) return n;

        bool splitX;
        if (canX && canY) splitX = r.width > r.height ? true : (r.height > r.width ? false : Rng.Next(2) == 0);
        else splitX = canX;

        if (splitX)
        {
            int cut = Rng.Next(r.x + 6, r.xMax - 5);
            n.a = Split(new RectInt(r.x, r.y, cut - r.x, r.height), depth + 1);
            n.b = Split(new RectInt(cut, r.y, r.xMax - cut, r.height), depth + 1);
        }
        else
        {
            int cut = Rng.Next(r.y + 6, r.yMax - 5);
            n.a = Split(new RectInt(r.x, r.y, r.width, cut - r.y), depth + 1);
            n.b = Split(new RectInt(r.x, cut, r.width, r.yMax - cut), depth + 1);
        }
        return n;
    }

    void CollectRooms(Node n)
    {
        if (n.IsLeaf)
        {
            RectInt inner = new RectInt(n.rect.x + 1, n.rect.y + 1, n.rect.width - 2, n.rect.height - 2);
            if (inner.width < 3 || inner.height < 3) return;
            Rooms.Add(inner);
            for (int x = inner.x; x < inner.xMax; x++)
                for (int z = inner.y; z < inner.yMax; z++)
                    Floor[x, z] = true;
            return;
        }
        CollectRooms(n.a);
        CollectRooms(n.b);
    }

    Vector2Int CenterOf(Node n)
    {
        if (n.IsLeaf) return new Vector2Int(n.rect.x + n.rect.width / 2, n.rect.y + n.rect.height / 2);
        return (CenterOf(n.a) + CenterOf(n.b)) / 2;
    }

    void Connect(Node n)
    {
        if (n.IsLeaf) return;
        Vector2Int a = CenterOf(n.a);
        Vector2Int b = CenterOf(n.b);
        CarveCorridor(a, b);
        Connect(n.a);
        Connect(n.b);
    }

    void CarveCorridor(Vector2Int a, Vector2Int b)
    {
        if (Rng.Next(2) == 0)
        {
            CarveH(a.x, b.x, a.y);
            CarveV(a.y, b.y, b.x);
        }
        else
        {
            CarveV(a.y, b.y, a.x);
            CarveH(a.x, b.x, b.y);
        }
    }

    void CarveH(int x0, int x1, int z)
    {
        int lo = Mathf.Min(x0, x1), hi = Mathf.Max(x0, x1);
        for (int x = lo; x <= hi; x++)
            if (x > 0 && x < GW - 1 && z > 0 && z < GH - 1) Floor[x, z] = true;
    }

    void CarveV(int z0, int z1, int x)
    {
        int lo = Mathf.Min(z0, z1), hi = Mathf.Max(z0, z1);
        for (int z = lo; z <= hi; z++)
            if (x > 0 && x < GW - 1 && z > 0 && z < GH - 1) Floor[x, z] = true;
    }

    bool IsFloor(int x, int z)
    {
        return x >= 0 && z >= 0 && x < GW && z < GH && Floor[x, z];
    }

    // ---------- geometry ----------

    const int ChunkCells = 4;

    class ChunkedMeshes
    {
        public readonly Dictionary<Vector2Int, MeshBuilder> Map = new Dictionary<Vector2Int, MeshBuilder>();

        public MeshBuilder At(int cellX, int cellZ)
        {
            Vector2Int key = new Vector2Int(cellX / ChunkCells, cellZ / ChunkCells);
            MeshBuilder mb;
            if (!Map.TryGetValue(key, out mb))
            {
                mb = new MeshBuilder();
                Map[key] = mb;
            }
            return mb;
        }

        public void Build(string prefix, Material mat, Transform parent, bool collider)
        {
            foreach (KeyValuePair<Vector2Int, MeshBuilder> kv in Map)
                kv.Value.BuildObject(prefix + "_" + kv.Key.x + "_" + kv.Key.y, mat, parent, collider);
        }
    }

    void BuildShell()
    {
        shellRoot = new GameObject("Shell").transform;
        shellRoot.SetParent(transform, false);

        ChunkedMeshes walls = new ChunkedMeshes();
        ChunkedMeshes floors = new ChunkedMeshes();
        ChunkedMeshes ceilings = new ChunkedMeshes();

        for (int x = 0; x < GW; x++)
        {
            for (int z = 0; z < GH; z++)
            {
                if (Floor[x, z]) continue;
                bool touches = false;
                for (int dx = -1; dx <= 1 && !touches; dx++)
                    for (int dz = -1; dz <= 1 && !touches; dz++)
                        if (IsFloor(x + dx, z + dz)) touches = true;
                if (!touches) continue;
                walls.At(x, z).Box(CellCenter(x, z) + Vector3.up * (WallH * 0.5f), new Vector3(Cell, WallH, Cell), 0.45f);
            }
        }

        for (int cx = 0; cx < GW; cx += ChunkCells)
        {
            for (int cz = 0; cz < GH; cz += ChunkCells)
            {
                float x0 = cx * Cell, z0 = cz * Cell;
                float x1 = Mathf.Min(cx + ChunkCells, GW) * Cell, z1 = Mathf.Min(cz + ChunkCells, GH) * Cell;
                floors.At(cx, cz).Quad(new Vector3(x0, 0f, z0), new Vector3(x0, 0f, z1), new Vector3(x1, 0f, z1), new Vector3(x1, 0f, z0), 0.42f);
                ceilings.At(cx, cz).Quad(new Vector3(x0, WallH, z0), new Vector3(x1, WallH, z0), new Vector3(x1, WallH, z1), new Vector3(x0, WallH, z1), 0.42f);
            }
        }

        walls.Build("Walls", Mat.Lit("Concrete046", new Color(1.0f, 0.97f, 0.92f), 1f, 0.22f), shellRoot, true);
        floors.Build("Floor", Mat.Lit("Tiles141", new Color(0.85f, 0.85f, 0.82f), 1f, 0.45f), shellRoot, true);
        ceilings.Build("Ceiling", Mat.Lit("Concrete046", new Color(0.6f, 0.6f, 0.58f), 1f, 0.15f), shellRoot, true);

        ChunkedMeshes woodFloors = new ChunkedMeshes();
        for (int i = 0; i < Rooms.Count; i++)
        {
            if (Rng.NextDouble() > 0.28) continue;
            RectInt r = Rooms[i];
            float x0 = r.x * Cell + 0.02f, z0 = r.y * Cell + 0.02f;
            float x1 = r.xMax * Cell - 0.02f, z1 = r.yMax * Cell - 0.02f;
            woodFloors.At(r.x, r.y).Quad(new Vector3(x0, 0.012f, z0), new Vector3(x0, 0.012f, z1), new Vector3(x1, 0.012f, z1), new Vector3(x1, 0.012f, z0), 0.5f);
        }
        woodFloors.Build("WoodFloors", Mat.Lit("Planks037A", new Color(0.9f, 0.78f, 0.66f), 1f, 0.3f), shellRoot, false);
    }

    void BuildDetail()
    {
        propRoot = new GameObject("Props").transform;
        propRoot.SetParent(transform, false);
        lightRoot = new GameObject("Lights").transform;
        lightRoot.SetParent(transform, false);
        bloodMat = Mat.Transparent(PropBuilder.BloodTexture(), Color.white);

        for (int i = 0; i < Rooms.Count; i++)
            DecorateRoom(Rooms[i], i);

        DecorateCorridors();

        for (int i = 0; i < 26; i++)
        {
            Vector3 p = RandomFloorPoint();
            AddDecal(p + Vector3.up * 0.02f);
        }
    }

    enum RoomType { Ward, Office, Storage, Lobby, Bathroom, Morgue }

    void DecorateRoom(RectInt r, int index)
    {
        Vector3 c = RoomCenter(r);
        float w = r.width * Cell, d = r.height * Cell;
        RoomType type = (RoomType)Rng.Next(6);

        int propCount = Mathf.Clamp(Mathf.RoundToInt(w * d / 22f), 1, 6);
        for (int i = 0; i < propCount; i++)
        {
            float px = c.x + ((float)Rng.NextDouble() - 0.5f) * (w - 2.4f);
            float pz = c.z + ((float)Rng.NextDouble() - 0.5f) * (d - 2.4f);
            Vector3 p = new Vector3(px, 0f, pz);
            float rot = Rng.Next(4) * 90f;
            switch (type)
            {
                case RoomType.Ward: PropBuilder.Bed(propRoot, p, rot); break;
                case RoomType.Office: if (i == 0) PropBuilder.Desk(propRoot, p, rot); else PropBuilder.Chair(propRoot, p + Vector3.right * 0.9f, rot); break;
                case RoomType.Storage: if (Rng.Next(2) == 0) PropBuilder.Shelf(propRoot, p, rot); else PropBuilder.Crate(propRoot, p, 0.8f + (float)Rng.NextDouble() * 0.6f, rot); break;
                case RoomType.Lobby: if (i == 0) PropBuilder.Desk(propRoot, p, rot); else PropBuilder.Chair(propRoot, p, rot); break;
                case RoomType.Bathroom: PropBuilder.Crate(propRoot, p, 0.6f, rot); break;
                case RoomType.Morgue: PropBuilder.Gurney(propRoot, p, rot); break;
            }
        }

        // wall-side clutter
        if (Rng.Next(2) == 0)
        {
            Vector3 side = new Vector3(c.x - w * 0.5f + 0.6f, 0f, c.z + ((float)Rng.NextDouble() - 0.5f) * (d - 2f));
            PropBuilder.Locker(propRoot, side, 90f);
        }

        int lamps = Mathf.Clamp(Mathf.RoundToInt(w * d / 40f), 1, 2);
        for (int i = 0; i < lamps; i++)
        {
            float lx = c.x + ((float)Rng.NextDouble() - 0.5f) * (w - 3f);
            float lz = c.z + ((float)Rng.NextDouble() - 0.5f) * (d - 3f);
            AddLamp(new Vector3(lx, WallH, lz), Rng.NextDouble() < 0.22);
        }
    }

    void DecorateCorridors()
    {
        int placed = 0;
        for (int x = 1; x < GW - 1 && placed < 90; x++)
        {
            for (int z = 1; z < GH - 1 && placed < 90; z++)
            {
                if (!Floor[x, z]) continue;
                if (InRoom(x, z)) continue;
                bool ew = IsFloor(x - 1, z) && IsFloor(x + 1, z);
                bool ns = IsFloor(x, z - 1) && IsFloor(x, z + 1);
                if ((ew && x % 4 == 0) || (ns && z % 4 == 0))
                {
                    AddLamp(new Vector3((x + 0.5f) * Cell, WallH, (z + 0.5f) * Cell), Rng.NextDouble() < 0.22);
                    placed++;
                }
            }
        }

        for (int i = 0; i < 18; i++)
        {
            Vector3 p = RandomFloorPoint();
            if (InAnyRoom(p)) continue;
            float rot = Rng.Next(2) == 0 ? 0f : 90f;
            if (Rng.Next(2) == 0) PropBuilder.Gurney(propRoot, p, rot);
            else PropBuilder.Locker(propRoot, p, rot);
        }

        // ceiling pipes along a few corridor runs
        for (int i = 0; i < 8; i++)
        {
            Vector3 p = RandomFloorPoint();
            if (InAnyRoom(p)) continue;
            float y = WallH - 0.35f;
            PropBuilder.Pipe(propRoot, p + new Vector3(0f, y, -6f), p + new Vector3(0f, y, 6f), 0.07f);
        }
    }

    bool InRoom(int x, int z)
    {
        for (int i = 0; i < Rooms.Count; i++)
        {
            RectInt r = Rooms[i];
            if (x >= r.x && x < r.xMax && z >= r.y && z < r.yMax) return true;
        }
        return false;
    }

    bool InAnyRoom(Vector3 world)
    {
        int x = Mathf.FloorToInt(world.x / Cell);
        int z = Mathf.FloorToInt(world.z / Cell);
        return InRoom(x, z);
    }

    public Vector3 RandomFloorPoint()
    {
        for (int i = 0; i < 200; i++)
        {
            int x = Rng.Next(2, GW - 2);
            int z = Rng.Next(2, GH - 2);
            if (Floor[x, z] && Floor[x + 1, z] && Floor[x, z + 1] && Floor[x + 1, z + 1])
                return CellCenter(x, z);
        }
        return Center;
    }

    void AddLamp(Vector3 pos, bool broken)
    {
        for (int i = 0; i < lightPositions.Count; i++)
            if ((lightPositions[i] - pos).sqrMagnitude < 49f) return;

        Light light;
        PropBuilder.CeilingLamp(lightRoot, pos, broken, out light);
        lightPositions.Add(pos);
        Lights.Add(light);

        if (broken)
        {
            Flicker f = light.gameObject.AddComponent<Flicker>();
            f.Setup(light, 12f, 45f);
        }
        else if (Rng.NextDouble() < 0.3)
        {
            Flicker f = light.gameObject.AddComponent<Flicker>();
            f.Setup(light, 100f, 165f);
        }
    }

    void AddDecal(Vector3 pos)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "Blood";
        q.transform.SetParent(propRoot, false);
        q.transform.position = pos;
        q.transform.rotation = Quaternion.Euler(90f, Rng.Next(360), 0f);
        float s = 1.2f + (float)Rng.NextDouble() * 2.2f;
        q.transform.localScale = new Vector3(s, s, 1f);
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.GetComponent<MeshRenderer>().sharedMaterial = bloodMat;
        q.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ---------- objectives ----------

    void PlaceObjectives()
    {
        List<RectInt> sorted = new List<RectInt>(Rooms);
        RectInt spawnRoom = Rooms[Rng.Next(Rooms.Count)];
        SpawnPoint = RoomCenter(spawnRoom) + Vector3.up * 1.05f;
        SpawnForward = (Center - RoomCenter(spawnRoom)).normalized;

        Vector3 sp = RoomCenter(spawnRoom);
        sorted.Sort((a, b) => Vector3.Distance(RoomCenter(a), sp).CompareTo(Vector3.Distance(RoomCenter(b), sp)));

        ExitPoint = RoomCenter(sorted[sorted.Count - 1]);
        BreakerPoint = RoomCenter(sorted[sorted.Count - 3]);

        int step = Mathf.Max(1, (sorted.Count - 6) / 3);
        for (int i = 0; i < 3; i++)
        {
            int idx = sorted.Count - 2 - i * step;
            idx = Mathf.Clamp(idx, 0, sorted.Count - 1);
            FusePoints.Add(RoomCenter(sorted[idx]) + Vector3.up * 0.55f);
        }

        SpawnPoint = new Vector3(SpawnPoint.x, 1.05f, SpawnPoint.z);
    }

    void BuildNav()
    {
        NavMeshSurface surface = gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
        surface.BuildNavMesh();
    }

    public Vector3 FarthestFloorPoint(Vector3 from)
    {
        Vector3 best = from;
        float bestD = -1f;
        for (int i = 0; i < Rooms.Count; i++)
        {
            Vector3 c = RoomCenter(Rooms[i]);
            float d = (c - from).sqrMagnitude;
            if (d > bestD) { bestD = d; best = c; }
        }
        return best;
    }

    public bool TryGetCorridor(out Vector3 pos, out Vector3 dir)
    {
        for (int i = 0; i < 600; i++)
        {
            int x = Rng.Next(2, GW - 2);
            int z = Rng.Next(2, GH - 2);
            if (!Floor[x, z] || InRoom(x, z)) continue;
            if (Floor[x - 1, z] && Floor[x + 1, z] && Floor[x, z - 1] && Floor[x, z + 1])
            {
                pos = CellCenter(x, z);
                dir = Vector3.right;
                return true;
            }
        }
        pos = Center;
        dir = Vector3.forward;
        return false;
    }

    public Vector3 RandomPointNear(Vector3 origin, float radius)
    {
        for (int i = 0; i < 40; i++)
        {
            Vector2 r = Random.insideUnitCircle * radius;
            int x = Mathf.FloorToInt((origin.x + r.x) / Cell);
            int z = Mathf.FloorToInt((origin.z + r.y) / Cell);
            if (IsFloor(x, z)) return CellCenter(x, z);
        }
        return origin;
    }
}
