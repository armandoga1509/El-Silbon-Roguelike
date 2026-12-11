using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    public Camera cam;

    // Estos valores los asigna GameManager al crear al jugador (cámbialos desde el Inspector de Game)
    [Header("Primera persona: escudo")]
    public Vector3 shieldRestPos = new Vector3(-0.55f, -0.55f, 0.55f);
    public Vector3 shieldBlockPos = new Vector3(0f, -0.1f, 0.65f);
    public Vector3 shieldThrustPos = new Vector3(0f, -0.05f, 1.0f);
    public Vector3 shieldScale = new Vector3(0.7f, 0.85f, 0.06f);

    [Header("Primera persona: mano derecha")]
    public Sprite handSprite;
    public float handHeight = 0.6f;
    public Vector3 handRestPos = new Vector3(0.5f, -0.5f, 0.6f);
    public Vector3 handAttackPos = new Vector3(0.2f, -0.25f, 0.8f);

    [Header("Ataque")]
    public float damage = 25f;
    public float range = 2.8f;
    public float cooldown = 0.5f;

    [Header("Bloqueo (clic derecho)")]
    [Range(0f, 1f)] public float unarmedBlock = 0.2f;   // sin escudo cubres 20%
    public float blockArc = 120f;                       // arco frontal que cubre el bloqueo
    public float blockMoveMultiplier = 0.5f;            // te mueves más lento al bloquear

    [Header("Parry (clic izquierdo mientras bloqueas con escudo)")]
    public float parryWindow = 0.35f;
    public float parryCooldown = 0.9f;
    public float stunDuration = 1.8f;
    public float riposteMultiplier = 2.5f;              // daño extra a enemigos aturdidos

    public bool IsBlocking { get; private set; }
    public ShieldInstance Shield { get; private set; }
    public float CurrentBlockPercent => Shield != null ? Shield.blockPercent : unarmedBlock;
    public bool ParryReady => Time.time >= nextParry;
    public bool HasMessage => Time.time < messageUntil;
    public string Message { get; private set; }

    float nextAttack, nextParry, parryUntil, thrustUntil, swingTimer, messageUntil;
    Transform shieldVisual;
    Renderer shieldRenderer;
    Transform handVisual;

    void Start()
    {
        if (cam == null) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "ShieldViewmodel";
        Destroy(go.GetComponent<Collider>()); // que no estorbe a los raycasts
        go.transform.SetParent(cam.transform);
        go.transform.localScale = shieldScale;
        go.transform.localPosition = shieldRestPos;
        shieldRenderer = go.GetComponent<Renderer>();
        shieldRenderer.material = DungeonGenerator.MakeMat(Color.gray);
        shieldVisual = go.transform;
        go.SetActive(false);

        // Mano derecha (opcional): una imagen pegada a la cámara
        if (handSprite != null)
        {
            var hand = new GameObject("HandViewmodel");
            hand.transform.SetParent(cam.transform);
            hand.transform.localPosition = handRestPos;
            hand.transform.localScale = Vector3.one * (handHeight / handSprite.bounds.size.y);
            var sr = hand.AddComponent<SpriteRenderer>();
            sr.sprite = handSprite;
            sr.sortingOrder = 10;
            handVisual = hand.transform;
        }
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            IsBlocking = false;
            return;
        }

        IsBlocking = Input.GetMouseButton(1);

        if (Input.GetMouseButtonDown(0))
        {
            if (IsBlocking)
            {
                if (Shield != null && Time.time >= nextParry) StartParry();
            }
            else if (Time.time >= nextAttack)
            {
                nextAttack = Time.time + cooldown;
                swingTimer = 0.15f;
                Attack();
            }
        }

        UpdateVisuals();
    }

    void StartParry()
    {
        parryUntil = Time.time + parryWindow;
        nextParry = Time.time + parryCooldown;
        thrustUntil = Time.time + 0.15f;
    }

    void Attack()
    {
        if (cam == null) return;
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
        {
            Health h = hit.collider.GetComponentInParent<Health>();
            if (h != null && h.gameObject != gameObject)
            {
                float dmg = damage;
                var ai = hit.collider.GetComponentInParent<EnemyAI>();
                if (ai != null && ai.IsStunned)
                {
                    dmg *= riposteMultiplier;
                    Show("¡COUNTER!");
                }
                h.TakeDamage(dmg);
            }
        }
    }

    // Los enemigos llaman a esto en lugar de dañar directamente al jugador.
    public void ReceiveHit(float rawDamage, Vector3 attackerPos, EnemyAI attacker)
    {
        Health hp = GetComponent<Health>();

        if (!IsBlocking || !IsInFront(attackerPos))
        {
            hp.TakeDamage(rawDamage);
            return;
        }

        // Parry: el golpe llega dentro de la ventana
        if (Shield != null && Time.time < parryUntil)
        {
            if (attacker != null) attacker.Stun(stunDuration);
            parryUntil = 0f;
            nextParry = Time.time;      // premio: puedes volver a parar de inmediato
            Show("¡PARRY!");
            return;
        }

        // Bloqueo normal
        hp.TakeDamage(rawDamage * (1f - CurrentBlockPercent));

        if (Shield != null)
        {
            Shield.durability--;
            if (Shield.durability <= 0)
            {
                Shield = null;
                if (shieldVisual != null) shieldVisual.gameObject.SetActive(false);
                Show("¡Tu escudo se rompió!");
            }
        }
    }

    bool IsInFront(Vector3 worldPos)
    {
        Vector3 to = worldPos - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.0001f) return true;
        return Vector3.Angle(transform.forward, to) <= blockArc * 0.5f;
    }

    public void EquipShield(ShieldInstance s)
    {
        Shield = s;
        Show("Equipaste: " + s.name);
    }

    void Show(string text)
    {
        Message = text;
        messageUntil = Time.time + 1.5f;
    }

    void UpdateVisuals()
    {
        // Inclinación de cámara al atacar
        if (cam != null)
        {
            swingTimer = Mathf.Max(0f, swingTimer - Time.deltaTime);
            float tilt = swingTimer > 0f ? Mathf.Sin(swingTimer / 0.15f * Mathf.PI) * 4f : 0f;
            cam.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        // Mano derecha: se adelanta un instante al atacar
        if (handVisual != null)
        {
            Vector3 handTarget = swingTimer > 0f ? handAttackPos : handRestPos;
            handVisual.localPosition = Vector3.Lerp(handVisual.localPosition, handTarget, 20f * Time.deltaTime);
        }

        // Escudo en pantalla
        if (shieldVisual == null) return;
        bool show = Shield != null;
        if (shieldVisual.gameObject.activeSelf != show) shieldVisual.gameObject.SetActive(show);
        if (!show) return;

        Vector3 targetPos = IsBlocking ? shieldBlockPos : shieldRestPos;
        Quaternion targetRot = IsBlocking ? Quaternion.identity : Quaternion.Euler(0f, 25f, 10f);
        if (Time.time < thrustUntil) targetPos = shieldThrustPos;

        shieldVisual.localPosition = Vector3.Lerp(shieldVisual.localPosition, targetPos, 18f * Time.deltaTime);
        shieldVisual.localRotation = Quaternion.Slerp(shieldVisual.localRotation, targetRot, 18f * Time.deltaTime);

        // El color se apaga conforme se desgasta
        float wear = (float)Shield.durability / Shield.maxDurability;
        shieldRenderer.material.color = Color.Lerp(new Color(0.2f, 0.2f, 0.2f), Shield.color, wear);
    }
}
