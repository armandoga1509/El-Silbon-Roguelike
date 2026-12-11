using System.Collections.Generic;
using UnityEngine;

// Generador procedural: salas rectangulares unidas por pasillos en L.
public class DungeonGenerator : MonoBehaviour
{
    [Header("Tamaño")]
    public int width = 40;
    public int height = 40;
    public int roomAttempts = 40;
    public int minRoomSize = 4;
    public int maxRoomSize = 9;
    public float cellSize = 3f;
    public float wallHeight = 3.5f;

    [Header("Piso del jefe final")]
    public int bossStartRoomSize = 6;      // sala donde empieza el jugador (en celdas)
    public int bossCorridorLength = 10;    // largo del pasillo entre ambas salas (en celdas)
    public int bossArenaSize = 20;         // lado de la sala grande del jefe (en celdas)

    [Header("Materiales (opcional)")]
    public Material floorMaterial;
    public Material wallMaterial;
    public Material ceilingMaterial;

    public GameObject Root { get; private set; }
    // Centros de las salas en coordenadas de mundo (la primera = inicio, la última = salida)
    public List<Vector3> RoomCenters { get; private set; } = new List<Vector3>();
    public List<Vector2Int> RoomSizes { get; private set; } = new List<Vector2Int>();

    bool[,] grid;
    public bool[,] Grid => grid;   // true = celda libre; lo usa el minimapa
    readonly List<RectInt> rooms = new List<RectInt>();

    public void Generate(int seed)
    {
        if (Root != null) Destroy(Root);
        Root = new GameObject("Dungeon");
        RoomCenters.Clear();
        RoomSizes.Clear();
        rooms.Clear();
        grid = new bool[width, height];

        var rng = new System.Random(seed);
        CreateRooms(rng);
        ConnectRooms();
        BuildMeshes();

        foreach (var r in rooms)
        {
            Vector2 c = r.center;
            RoomCenters.Add(CellToWorld(c.x - 0.5f, c.y - 0.5f));
            RoomSizes.Add(new Vector2Int(r.width, r.height));
        }
    }

    // Piso del jefe: una sala pequeña de inicio, un pasillo recto y una sala grande para el combate.
    public void GenerateBossFloor()
    {
        if (Root != null) Destroy(Root);
        Root = new GameObject("Dungeon");
        RoomCenters.Clear();
        RoomSizes.Clear();
        rooms.Clear();

        int s = bossStartRoomSize, c = bossCorridorLength, a = bossArenaSize;

        // Si la cuadrícula es muy pequeña para este diseño, se agranda solo durante esta generación
        int oldW = width, oldH = height;
        width = Mathf.Max(width, 2 + s + c + a + 2);
        height = Mathf.Max(height, Mathf.Max(a, s) + 4);
        grid = new bool[width, height];

        int midY = height / 2;
        rooms.Add(new RectInt(2, midY - s / 2, s, s));                 // sala de inicio
        rooms.Add(new RectInt(2 + s + c, midY - a / 2, a, a));         // sala grande del jefe

        foreach (var r in rooms)
            for (int cx = r.xMin; cx < r.xMax; cx++)
                for (int cy = r.yMin; cy < r.yMax; cy++)
                    grid[cx, cy] = true;

        ConnectRooms();   // pasillo recto entre los centros de ambas salas
        BuildMeshes();

        foreach (var r in rooms)
        {
            Vector2 center = r.center;
            RoomCenters.Add(CellToWorld(center.x - 0.5f, center.y - 0.5f));
            RoomSizes.Add(new Vector2Int(r.width, r.height));
        }

        width = oldW;
        height = oldH;
    }

    void CreateRooms(System.Random rng)
    {
        for (int i = 0; i < roomAttempts; i++)
        {
            int w = rng.Next(minRoomSize, maxRoomSize + 1);
            int h = rng.Next(minRoomSize, maxRoomSize + 1);
            int x = rng.Next(2, width - w - 2);
            int y = rng.Next(2, height - h - 2);
            var room = new RectInt(x, y, w, h);

            bool overlaps = false;
            foreach (var other in rooms)
            {
                // margen de 2 celdas entre salas
                if (room.xMin < other.xMax + 2 && room.xMax > other.xMin - 2 &&
                    room.yMin < other.yMax + 2 && room.yMax > other.yMin - 2)
                { overlaps = true; break; }
            }
            if (overlaps) continue;

            rooms.Add(room);
            for (int cx = room.xMin; cx < room.xMax; cx++)
                for (int cy = room.yMin; cy < room.yMax; cy++)
                    grid[cx, cy] = true;
        }
    }

    void ConnectRooms()
    {
        for (int i = 1; i < rooms.Count; i++)
        {
            Vector2Int a = Vector2Int.RoundToInt(rooms[i - 1].center);
            Vector2Int b = Vector2Int.RoundToInt(rooms[i].center);
            int x = a.x, y = a.y;
            while (x != b.x) { x += x < b.x ? 1 : -1; Carve(x, y); }
            while (y != b.y) { y += y < b.y ? 1 : -1; Carve(x, y); }
        }
    }

    void Carve(int x, int y)
    {
        if (x < 1 || y < 1 || x >= width - 1 || y >= height - 1) return;
        grid[x, y] = true;
        // pasillo de 2 de ancho para que no se sienta tan estrecho
        if (x + 1 < width - 1) grid[x + 1, y] = true;
    }

    Vector3 CellToWorld(float x, float y) => new Vector3(x * cellSize, 0f, y * cellSize);

    void BuildMeshes()
    {
        var floorMat = floorMaterial != null ? floorMaterial : MakeMat(new Color(0.25f, 0.23f, 0.22f));
        var wallMat = wallMaterial != null ? wallMaterial : MakeMat(new Color(0.38f, 0.34f, 0.3f));
        var ceilMat = ceilingMaterial != null ? ceilingMaterial : MakeMat(new Color(0.15f, 0.14f, 0.14f));

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3 pos = CellToWorld(x, y);
                if (grid[x, y])
                {
                    Cube("Floor", pos + Vector3.down * 0.5f, new Vector3(cellSize, 1f, cellSize), floorMat);
                    Cube("Ceiling", pos + Vector3.up * (wallHeight + 0.5f), new Vector3(cellSize, 1f, cellSize), ceilMat);
                }
                else if (TouchesFloor(x, y))
                {
                    Cube("Wall", pos + Vector3.up * (wallHeight * 0.5f), new Vector3(cellSize, wallHeight, cellSize), wallMat);
                }
            }
        }
    }

    bool TouchesFloor(int x, int y)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx >= 0 && ny >= 0 && nx < width && ny < height && grid[nx, ny]) return true;
            }
        return false;
    }

    void Cube(string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(Root.transform);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.isStatic = true;
    }

    static Material baseMaterial;

    // En una build, Shader.Find puede devolver null (o un shader equivocado) porque Unity descarta
    // los shaders que ningún asset usa. Por eso se parte de un material guardado en Resources:
    // Assets/Resources/BaseLit.mat (shader Universal Render Pipeline/Lit), que siempre viaja en la build.
    public static Material MakeMat(Color color)
    {
        if (baseMaterial == null) baseMaterial = Resources.Load<Material>("BaseLit");

        Material m;
        if (baseMaterial != null)
        {
            m = new Material(baseMaterial);
        }
        else
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Sprites/Default");   // siempre incluido; se ve plano pero no rosado
            m = new Material(sh);
        }
        m.color = color;
        return m;
    }
}
