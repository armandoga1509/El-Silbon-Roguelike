using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Health))]
public class EnemyAI : MonoBehaviour
{
    public float moveSpeed = 2.8f;
    public float detectRange = 14f;
    public float attackRange = 2f;
    public float attackDamage = 10f;
    public float attackCooldown = 1.2f;
    public float gravity = -20f;

    CharacterController cc;
    Health health;
    Transform player;
    float nextAttack;
    float vy;
    bool aggro;
    float stunTimer;
    Renderer rend;
    SpriteRenderer spriteRend;   // si el enemigo usa una imagen 2D (el Silbón con sprite)
    Color baseColor;

    public bool IsStunned => stunTimer > 0f;
    public float stunMultiplier = 1f;   // los jefes aguantan menos tiempo aturdidos

    // Lo llama el parry del jugador
    public void Stun(float seconds)
    {
        stunTimer = seconds * stunMultiplier;
        nextAttack = Time.time + stunTimer + 0.3f;
        if (rend != null) rend.material.color = Color.yellow;
        if (spriteRend == null) spriteRend = GetComponentInChildren<SpriteRenderer>();
        if (spriteRend != null) spriteRend.color = Color.yellow;
    }

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        health = GetComponent<Health>();
        health.OnDied += Die;
        rend = GetComponent<Renderer>();
        if (rend != null) baseColor = rend.material.color;
    }

    void Start()
    {
        var p = FindObjectOfType<PlayerController>();
        if (p != null) player = p.transform;
    }

    // Escala la dificultad según el piso
    public void Init(int floor)
    {
        health.SetMax(40f + floor * 12f);
        attackDamage = 8f + floor * 2f;
        moveSpeed = Mathf.Min(2.6f + floor * 0.2f, 5f);
    }

    // Convierte a este enemigo en jefe (llamar después de Init)
    public void MakeBoss(float hp, float damage, float speed, float cooldown, float detect, float stunMult)
    {
        health.SetMax(hp);
        attackDamage = damage;
        moveSpeed = speed;
        attackCooldown = cooldown;
        detectRange = detect;
        stunMultiplier = stunMult;
        attackRange = 2.4f;
    }

    void Update()
    {
        if (health.IsDead || player == null) return;

        // Aturdido: solo cae por gravedad, no se mueve ni ataca
        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            if (stunTimer <= 0f)
            {
                if (rend != null) rend.material.color = baseColor;
                if (spriteRend != null) spriteRend.color = Color.white;
            }
            if (cc.isGrounded && vy < 0f) vy = -2f;
            vy += gravity * Time.deltaTime;
            cc.Move(new Vector3(0f, vy, 0f) * Time.deltaTime);
            return;
        }
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;

        if (!aggro && dist <= detectRange && HasLineOfSight()) aggro = true;

        Vector3 move = Vector3.zero;
        if (aggro)
        {
            if (toPlayer.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(toPlayer), 8f * Time.deltaTime);

            if (dist > attackRange)
                move = toPlayer.normalized * moveSpeed;
            else if (Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackCooldown;
                var combat = player.GetComponent<PlayerCombat>();
                if (combat != null) combat.ReceiveHit(attackDamage, transform.position, this);
                else player.GetComponent<Health>()?.TakeDamage(attackDamage);
            }
        }

        if (cc.isGrounded && vy < 0f) vy = -2f;
        vy += gravity * Time.deltaTime;
        move.y = vy;
        cc.Move(move * Time.deltaTime);
    }

    bool HasLineOfSight()
    {
        Vector3 origin = transform.position + Vector3.up * 1f;
        Vector3 target = player.position + Vector3.up * 1f;
        if (Physics.Linecast(origin, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            return hit.collider.GetComponentInParent<PlayerController>() != null;
        return true;
    }

    void Die()
    {
        GameManager.Instance?.RegisterKill();
        Destroy(gameObject);
    }
}
