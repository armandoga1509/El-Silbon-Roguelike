using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pon este script en un GameObject vacío junto a DungeonGenerator. No necesitas nada más.
[RequireComponent(typeof(DungeonGenerator))]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Run")]
    public int startSeed = 0;           // 0 = aleatorio
    public int enemiesPerRoomMax = 3;
    [Range(0f, 1f)] public float potionChance = 0.4f;
    [Range(0f, 1f)] public float shieldChance = 0.25f;   // probabilidad de escudo por sala
    public int finalFloor = 5;                           // en este piso aparece el Silbón y termina la partida

    [Header("Silbón (opcional)")]
    [Tooltip("Imagen PNG (importada como Sprite) para el Silbón. Si queda vacío se usa la cápsula con costal.")]
    public Sprite silbonSprite;
    public float silbonHeight = 2.6f;                    // altura del personaje (también agranda su cuerpo de colisión)

    [Header("Enemigos comunes (opcional)")]
    [Tooltip("Imagen PNG (importada como Sprite) para los enemigos. Si queda vacío se usa la cápsula roja.")]
    public Sprite enemySprite;
    public float enemyHeight = 2f;

    [Header("Primera persona: mano derecha (opcional)")]
    [Tooltip("Imagen de la mano o arma que se ve a la derecha de la pantalla.")]
    public Sprite handSprite;
    public float handHeight = 0.6f;                                          // tamaño en pantalla
    public Vector3 handRestPos = new Vector3(0.5f, -0.5f, 0.6f);             // x: derecha, y: abajo, z: distancia a la cámara
    public Vector3 handAttackPos = new Vector3(0.2f, -0.25f, 0.8f);          // posición al atacar

    [Header("Primera persona: escudo (mano izquierda)")]
    public Vector3 shieldRestPos = new Vector3(-0.55f, -0.55f, 0.55f);       // posición normal
    public Vector3 shieldBlockPos = new Vector3(0f, -0.1f, 0.65f);           // posición al bloquear
    public Vector3 shieldThrustPos = new Vector3(0f, -0.05f, 1.0f);          // posición al hacer parry
    public Vector3 shieldScale = new Vector3(0.7f, 0.85f, 0.06f);            // tamaño del escudo

    [Header("Interfaz: textos y barra de vida")]
    public Vector2 hudPosition = new Vector2(20f, 20f);        // esquina superior izquierda
    public Vector2 healthBarSize = new Vector2(250f, 20f);
    public float hudLineHeight = 24f;                          // separación entre líneas de texto
    public int hudFontSize = 14;
    public Color textColor = Color.white;
    public Color barBackColor = Color.black;
    public Color fullHealthColor = Color.green;
    public Color lowHealthColor = Color.red;
    public bool showCrosshair = true;
    public string crosshairText = "+";

    [Header("Interfaz: mensajes y textos de la historia")]
    public int messageFontSize = 28;      // ¡PARRY!, ¡CONTRAGOLPE!...
    public int bannerFontSize = 22;       // texto al entrar a cada piso
    public int endTitleFontSize = 36;     // HAS MUERTO / ¡HAS VENCIDO AL SILBÓN!
    public int endDetailFontSize = 20;

    [Header("Interfaz: minimapa")]
    public bool showMinimap = true;
    public float minimapPixelsPerCell = 4f;       // tamaño en pantalla: 40 celdas x 4 = 160 píxeles
    public float minimapGap = 10f;                // espacio entre el texto del escudo y el minimapa
    public float minimapBorder = 2f;
    public float minimapMarkerSize = 6f;          // tamaño del punto del jugador
    public bool minimapRevealAll = false;         // true = muestra todo el piso desde el inicio
    public int minimapRevealRadius = 4;           // celdas que se descubren alrededor del jugador
    public Color minimapBackColor = new Color(0f, 0f, 0f, 0.6f);
    public Color floorColor = new Color(0.55f, 0.5f, 0.45f, 1f);
    public Color wallColor = new Color(0.25f, 0.22f, 0.2f, 1f);
    public Color playerColor = new Color(1f, 0.9f, 0.2f, 1f);
    public Color exitColor = new Color(0.3f, 0.8f, 1f, 1f);

    // ---------- Lore (texto original del juego, basado en leyendas venezolanas) ----------
    const string IntroLore =
        "Tu padre entró buscando el oro de Manoa. Nunca salió. Hoy entras tú, y no por oro. " +
        "Las huellas de los buscadores se pierden en la piedra. Ninguno volvió a salir.";
    static readonly string[] FloorLore =
    {
        "Dejaron sus picos y sus mapas. La cueva les enseñó lo que cuesta la codicia.",
        "Cada vez que caías, los pasillos se movían. Es el silbido quien los mueve.",
        "Aquí está el oro de Manoa. No es tuyo. Sigue buscando a tu padre."
    };
    const string FinalFloorLore =
        "Un silbido lejano, muy lejano. Si lo oyes lejos, ya está cerca.";
    const string VictoryLore =
        "El silbido se apaga. Entre los huesos del saco hay uno que no es de su padre: es el de tu padre. " +
        "El oro de Manoa queda atrás. Esta vez, alguien carga a un padre para enterrarlo y no para pagar una culpa.";
    const string DeathLore =
        "El silbido te devuelve a la entrada. La cueva ya cambió.";

    string banner;
    float bannerUntil;

    public int Floor { get; private set; } = 1;
    public int Kills { get; private set; }
    public bool IsGameOver { get; private set; }
    public bool IsVictory { get; private set; }

    DungeonGenerator dungeon;
    GameObject player;
    PlayerController playerController;
    Health playerHealth;
    PlayerCombat playerCombat;
    readonly List<GameObject> spawned = new List<GameObject>();
    int runSeed;

    void Awake()
    {
        Instance = this;
        dungeon = GetComponent<DungeonGenerator>();
    }

    void Start()
    {
        runSeed = startSeed != 0 ? startSeed : Random.Range(1, int.MaxValue);
        SetupAtmosphere();
        CreatePlayer();
        BuildFloor();
    }

    void Update()
    {
        if (IsGameOver && Input.GetKeyDown(KeyCode.R))
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        // Minimapa: descubre las celdas cercanas al jugador y actualiza la textura si cambió
        if (minimapTex != null)
        {
            if (!minimapRevealAll) RevealAroundPlayer();
            if (minimapDirty)
            {
                minimapTex.SetPixels32(minimapPixels);
                minimapTex.Apply();
                minimapDirty = false;
            }
        }
    }

    // ---------- Construcción del piso ----------
    void BuildFloor()
    {
        foreach (var go in spawned) if (go != null) Destroy(go);
        spawned.Clear();

        // En el piso final: sala de inicio, pasillo y sala grande del jefe
        if (Floor >= finalFloor) dungeon.GenerateBossFloor();
        else dungeon.Generate(runSeed + Floor * 7919);
        var centers = dungeon.RoomCenters;
        hasExit = false;
        BuildMinimap();

        playerController.Teleport(centers[0] + Vector3.up * 1.2f);
        ShowFloorBanner();

        // En el primer piso hay un escudo básico junto al inicio para probar el bloqueo
        if (Floor == 1) SpawnShield(centers[0] + new Vector3(2f, 0.9f, 2f), ShieldTier.Basic);

        // Última sala: portal al siguiente piso o, en el piso final, el jefe
        Vector3 exitPos = centers[centers.Count - 1] + Vector3.up * 1f;
        if (Floor >= finalFloor)
        {
            SpawnBoss(exitPos);
            return;   // en la sala del jefe no hay enemigos, pociones ni escudos: solo El Silbón
        }
        else
        {
            var exit = GameObject.CreatePrimitive(PrimitiveType.Cube);
            exit.name = "ExitPortal";
            exit.transform.position = exitPos;
            exit.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
            exit.GetComponent<Renderer>().material = DungeonGenerator.MakeMat(new Color(0.2f, 0.8f, 1f));
            exit.GetComponent<Collider>().isTrigger = true;
            exit.AddComponent<ExitPortal>();
            hasExit = true;
            exitWorldPos = exitPos;
            AddLight(exit.transform, new Color(0.3f, 0.8f, 1f), 8f, 1.5f);
            spawned.Add(exit);
        }

        // Enemigos y pociones en el resto de salas
        for (int i = 1; i < centers.Count; i++)
        {
            int max = Mathf.Min(enemiesPerRoomMax, 1 + Floor / 2);
            int count = Random.Range(1, max + 1);
            for (int e = 0; e < count; e++)
            {
                Vector2Int size = dungeon.RoomSizes[i];
                Vector3 offset = new Vector3(
                    Random.Range(-size.x * 0.35f, size.x * 0.35f) * dungeon.cellSize,
                    0f,
                    Random.Range(-size.y * 0.35f, size.y * 0.35f) * dungeon.cellSize);
                SpawnEnemy(centers[i] + offset + Vector3.up * 1.1f);
            }
            if (Random.value < potionChance) SpawnPotion(centers[i] + Vector3.up * 0.8f);

            if (Random.value < shieldChance)
            {
                // El escudo avanzado se vuelve más común en pisos profundos (máx. 50%)
                float advancedChance = Mathf.Min(0.1f + Floor * 0.05f, 0.5f);
                ShieldTier tier = Random.value < advancedChance ? ShieldTier.Advanced : ShieldTier.Basic;
                SpawnShield(centers[i] + new Vector3(-2f, 0.9f, -2f), tier);
            }
        }
    }

    void SpawnEnemy(Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Enemy";
        float h = enemySprite != null ? enemyHeight : 2f;
        go.transform.position = new Vector3(pos.x, h * 0.5f + 0.1f, pos.z);   // los pies quedan sobre el suelo
        go.GetComponent<Renderer>().material = DungeonGenerator.MakeMat(new Color(0.7f, 0.1f, 0.1f));
        Destroy(go.GetComponent<CapsuleCollider>());

        var cc = go.AddComponent<CharacterController>();
        cc.height = h; cc.radius = h * 0.25f; cc.center = Vector3.zero;

        go.AddComponent<Health>();
        var ai = go.AddComponent<EnemyAI>();
        ai.Init(Floor);
        if (enemySprite != null) AddSpriteVisual(go, enemySprite, h);
        spawned.Add(go);
    }

    void SpawnShield(Vector3 pos, ShieldTier tier)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "ShieldPickup_" + tier;
        go.transform.position = pos;
        go.transform.localScale = new Vector3(0.7f, 0.9f, 0.1f);
        go.GetComponent<Renderer>().material = DungeonGenerator.MakeMat(ShieldInstance.Create(tier).color);
        go.GetComponent<Collider>().isTrigger = true;
        go.AddComponent<ShieldPickup>().tier = tier;
        AddLight(go.transform, ShieldInstance.Create(tier).color, 5f, 1.2f);
        spawned.Add(go);
    }

    void SpawnBoss(Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "ElSilbon";
        float h = silbonSprite != null ? silbonHeight : 2f;
        go.transform.position = new Vector3(pos.x, h * 0.5f + 0.1f, pos.z);   // los pies quedan sobre el suelo
        go.GetComponent<Renderer>().material = DungeonGenerator.MakeMat(new Color(0.85f, 0.82f, 0.75f)); // color hueso
        Destroy(go.GetComponent<CapsuleCollider>());

        var cc = go.AddComponent<CharacterController>();
        cc.height = h; cc.radius = h * 0.25f; cc.center = Vector3.zero;

        go.AddComponent<Health>();
        var ai = go.AddComponent<EnemyAI>();
        ai.Init(Floor);
        ai.MakeBoss(hp: 350f + Floor * 20f, damage: 28f, speed: 3.6f, cooldown: 1f, detect: 20f, stunMult: 0.5f);
        go.AddComponent<SilbonBoss>();

        if (silbonSprite != null)
        {
            AddSpriteVisual(go, silbonSprite, h);   // modelo 2D que siempre mira al jugador
        }
        else
        {
            // El costal de huesos que carga a la espalda
            var sack = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sack.name = "CostalDeHuesos";
            Destroy(sack.GetComponent<Collider>());
            sack.transform.SetParent(go.transform);
            sack.transform.localPosition = new Vector3(0f, 0.3f, -0.6f);
            sack.transform.localScale = Vector3.one * 0.9f;
            sack.GetComponent<Renderer>().material = DungeonGenerator.MakeMat(new Color(0.35f, 0.28f, 0.2f));
        }

        AddLight(go.transform, new Color(0.8f, 0.85f, 1f), 7f, 1.2f);
        go.GetComponent<Health>().OnDied += Victory;
        spawned.Add(go);
    }

    // Oculta la cápsula de una entidad y coloca en su lugar una imagen 2D de la altura indicada,
    // que siempre mira al jugador. El cuerpo que recibe los golpes (CharacterController) no cambia.
    void AddSpriteVisual(GameObject go, Sprite sprite, float height)
    {
        go.GetComponent<Renderer>().enabled = false;
        var visual = new GameObject("Sprite");
        visual.transform.SetParent(go.transform);
        visual.transform.localPosition = Vector3.zero;   // el centro de la cápsula; los pies quedan en y = -height/2
        visual.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
        visual.AddComponent<SpriteRenderer>().sprite = sprite;
        visual.AddComponent<BillboardY>();
    }

    void Victory()
    {
        if (IsGameOver) return;
        IsVictory = true;
        IsGameOver = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void ShowFloorBanner()
    {
        string text;
        if (Floor == 1) text = IntroLore;
        else if (Floor >= finalFloor) text = FinalFloorLore;
        else text = FloorLore[Mathf.Clamp(Floor - 2, 0, FloorLore.Length - 1)];
        banner = $"PISO {Floor}\n{text}";
        bannerUntil = Time.time + (Floor == 1 ? 14f : 7f);
    }

    void SpawnPotion(Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "HealthPotion";
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.5f;
        go.GetComponent<Renderer>().material = DungeonGenerator.MakeMat(new Color(0.1f, 0.9f, 0.2f));
        go.GetComponent<Collider>().isTrigger = true;
        go.AddComponent<HealthPickup>();
        spawned.Add(go);
    }

    // ---------- Jugador ----------
    void CreatePlayer()
    {
        player = new GameObject("Player");
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f;

        var pivot = new GameObject("CameraPivot").transform;
        pivot.SetParent(player.transform);
        pivot.localPosition = new Vector3(0f, 1.6f, 0f);

        var camGo = new GameObject("PlayerCamera");
        camGo.transform.SetParent(pivot);
        camGo.transform.localPosition = Vector3.zero;
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        camGo.AddComponent<AudioListener>();
        camGo.tag = "MainCamera";

        // Antorcha
        AddLight(camGo.transform, new Color(1f, 0.75f, 0.45f), 14f, 2f);

        playerController = player.AddComponent<PlayerController>();
        playerController.cameraPivot = pivot;

        playerCombat = player.AddComponent<PlayerCombat>();
        playerCombat.cam = cam;
        playerCombat.handSprite = handSprite;
        playerCombat.handHeight = handHeight;
        playerCombat.handRestPos = handRestPos;
        playerCombat.handAttackPos = handAttackPos;
        playerCombat.shieldRestPos = shieldRestPos;
        playerCombat.shieldBlockPos = shieldBlockPos;
        playerCombat.shieldThrustPos = shieldThrustPos;
        playerCombat.shieldScale = shieldScale;

        playerHealth = player.AddComponent<Health>();
        playerHealth.OnDied += () => { IsGameOver = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; };

        // Quita la cámara por defecto de la escena si existe
        foreach (var other in FindObjectsOfType<Camera>())
            if (other != cam) other.gameObject.SetActive(false);
    }

    void AddLight(Transform parent, Color color, float range, float intensity)
    {
        var l = new GameObject("Light").AddComponent<Light>();
        l.transform.SetParent(parent);
        l.transform.localPosition = Vector3.zero;
        l.type = LightType.Point;
        l.color = color;
        l.range = range;
        l.intensity = intensity;
    }

    void SetupAtmosphere()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.04f, 0.04f, 0.05f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = Color.black;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.04f;
    }

    // ---------- Progresión ----------
    public void NextFloor()
    {
        Floor++;
        // Mejoras al completar un piso: más daño, más vida máxima y curación parcial
        playerCombat.damage += 4f;
        playerHealth.SetMax(playerHealth.maxHealth + 10f, false);
        playerHealth.Heal(playerHealth.maxHealth * 0.3f);
        BuildFloor();
    }

    public void RegisterKill() => Kills++;

    // ---------- Minimapa ----------
    Texture2D minimapTex;
    Color32[] minimapPixels;
    bool[,] explored;
    bool minimapDirty;
    bool hasExit;
    Vector3 exitWorldPos;

    void BuildMinimap()
    {
        if (minimapTex != null) Destroy(minimapTex);
        var g = dungeon.Grid;
        int w = g.GetLength(0), h = g.GetLength(1);
        minimapTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        minimapTex.filterMode = FilterMode.Point;
        minimapTex.wrapMode = TextureWrapMode.Clamp;
        minimapPixels = new Color32[w * h];          // todo transparente al inicio
        explored = new bool[w, h];
        minimapDirty = true;

        if (minimapRevealAll)
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    RevealCell(x, y);
    }

    void RevealCell(int x, int y)
    {
        var g = dungeon.Grid;
        int w = g.GetLength(0), h = g.GetLength(1);
        if (x < 0 || y < 0 || x >= w || y >= h || explored[x, y]) return;
        explored[x, y] = true;

        Color32 c = new Color32(0, 0, 0, 0);
        if (g[x, y]) c = floorColor;
        else if (TouchesFloor(g, x, y)) c = wallColor;
        minimapPixels[y * w + x] = c;
        minimapDirty = true;
    }

    static bool TouchesFloor(bool[,] g, int x, int y)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx >= 0 && ny >= 0 && nx < g.GetLength(0) && ny < g.GetLength(1) && g[nx, ny]) return true;
            }
        return false;
    }

    void RevealAroundPlayer()
    {
        if (player == null || explored == null) return;
        int cx = Mathf.RoundToInt(player.transform.position.x / dungeon.cellSize);
        int cy = Mathf.RoundToInt(player.transform.position.z / dungeon.cellSize);
        int r = minimapRevealRadius;
        for (int dx = -r; dx <= r; dx++)
            for (int dy = -r; dy <= r; dy++)
                RevealCell(cx + dx, cy + dy);
    }

    // Dibuja el minimapa con el norte (eje Z del mundo) hacia arriba
    void DrawMinimap(float x, float y)
    {
        if (!showMinimap || minimapTex == null || player == null || dungeon == null || explored == null) return;

        float s = minimapPixelsPerCell;
        var rect = new Rect(x, y, minimapTex.width * s, minimapTex.height * s);

        GUI.color = minimapBackColor;
        GUI.DrawTexture(new Rect(rect.x - minimapBorder, rect.y - minimapBorder,
            rect.width + 2f * minimapBorder, rect.height + 2f * minimapBorder), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.DrawTexture(rect, minimapTex);

        float m = minimapMarkerSize;

        // Salida del piso (solo si ya fue descubierta)
        if (hasExit)
        {
            int ex = Mathf.RoundToInt(exitWorldPos.x / dungeon.cellSize);
            int ey = Mathf.RoundToInt(exitWorldPos.z / dungeon.cellSize);
            bool known = minimapRevealAll ||
                (ex >= 0 && ey >= 0 && ex < explored.GetLength(0) && ey < explored.GetLength(1) && explored[ex, ey]);
            if (known)
            {
                float exPx = rect.x + (exitWorldPos.x / dungeon.cellSize + 0.5f) * s;
                float exPy = rect.yMax - (exitWorldPos.z / dungeon.cellSize + 0.5f) * s;
                GUI.color = exitColor;
                GUI.DrawTexture(new Rect(exPx - m * 0.5f, exPy - m * 0.5f, m, m), Texture2D.whiteTexture);
            }
        }

        // Jugador: un punto con una línea que indica hacia dónde mira
        Vector3 pp = player.transform.position;
        float px = rect.x + (pp.x / dungeon.cellSize + 0.5f) * s;
        float py = rect.yMax - (pp.z / dungeon.cellSize + 0.5f) * s;
        var oldMatrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(player.transform.eulerAngles.y, new Vector2(px, py));
        GUI.color = playerColor;
        GUI.DrawTexture(new Rect(px - m * 0.5f, py - m * 0.5f, m, m), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(px - 1f, py - m * 1.4f, 2f, m * 1.4f), Texture2D.whiteTexture);
        GUI.matrix = oldMatrix;
        GUI.color = Color.white;
    }

    // ---------- HUD ----------
    void OnGUI()
    {
        if (playerHealth == null) return;

        var hud = new GUIStyle(GUI.skin.label) { fontSize = hudFontSize };
        hud.normal.textColor = textColor;
        float x = hudPosition.x, y = hudPosition.y;

        // Barra de vida
        float pct = playerHealth.maxHealth > 0 ? playerHealth.Current / playerHealth.maxHealth : 0f;
        GUI.color = barBackColor;
        GUI.DrawTexture(new Rect(x, y, healthBarSize.x + 4f, healthBarSize.y + 4f), Texture2D.whiteTexture);
        GUI.color = Color.Lerp(lowHealthColor, fullHealthColor, pct);
        GUI.DrawTexture(new Rect(x + 2f, y + 2f, healthBarSize.x * pct, healthBarSize.y), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float rowY = y + healthBarSize.y + 8f;
        GUI.Label(new Rect(x, rowY, 600f, hudLineHeight),
            $"HP {Mathf.CeilToInt(playerHealth.Current)}/{Mathf.CeilToInt(playerHealth.maxHealth)}   Piso {Floor}/{finalFloor}   Kills {Kills}   Daño {playerCombat.damage}", hud);

        // Mira
        if (showCrosshair)
            GUI.Label(new Rect(Screen.width / 2f - 4f, Screen.height / 2f - 10f, 20f, 20f), crosshairText, hud);

        // Escudo
        var sh = playerCombat.Shield;
        string shieldTxt = sh != null
            ? $"{sh.name} {Mathf.RoundToInt(sh.blockPercent * 100)}% ({sh.durability}/{sh.maxDurability})"
            : $"Sin escudo ({Mathf.RoundToInt(playerCombat.unarmedBlock * 100)}%)";
        string state = "";
        if (playerCombat.IsBlocking)
        {
            state = "  [BLOQUEANDO]";
            if (sh != null && playerCombat.ParryReady) state += "  clic izq = parry";
        }
        GUI.Label(new Rect(x, rowY + hudLineHeight, 600f, hudLineHeight), "Escudo: " + shieldTxt + state, hud);

        // Minimapa, debajo del texto del escudo
        DrawMinimap(x, rowY + 2f * hudLineHeight + minimapGap);

        if (playerCombat.HasMessage)
        {
            var msg = new GUIStyle(GUI.skin.label) { fontSize = messageFontSize, alignment = TextAnchor.MiddleCenter };
            msg.normal.textColor = textColor;
            GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 50), playerCombat.Message, msg);
        }

        // Texto de la historia al entrar a cada piso
        if (!IsGameOver && Time.time < bannerUntil)
        {
            var bs = new GUIStyle(GUI.skin.label) { fontSize = bannerFontSize, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            bs.normal.textColor = textColor;
            float w = Mathf.Min(Screen.width - 80, 900);
            GUI.Label(new Rect((Screen.width - w) / 2f, Screen.height * 0.62f, w, 220), banner, bs);
        }

        if (IsGameOver)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = endTitleFontSize, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            style.normal.textColor = textColor;
            GUI.Label(new Rect(0, Screen.height / 2f - 60, Screen.width, 60), IsVictory ? "¡HAS VENCIDO AL SILBÓN!" : "HAS MUERTO", style);
            style.fontSize = endDetailFontSize;
            string detail = (IsVictory ? VictoryLore : DeathLore) + "\n" + $"Llegaste al piso {Floor} con {Kills} kills. Pulsa R para reintentar";
            GUI.Label(new Rect(Screen.width * 0.1f, Screen.height / 2f, Screen.width * 0.8f, 120), detail, style);
        }
    }
}
