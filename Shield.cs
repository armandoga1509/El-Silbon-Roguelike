using UnityEngine;

public enum ShieldTier { Basic, Advanced }

// Datos de un escudo equipado. Edita los valores aquí para balancear.
public class ShieldInstance
{
    public string name;
    public ShieldTier tier;
    public float blockPercent;   // 0.5 = absorbe el 50% del daño
    public int maxDurability;    // ataques que aguanta antes de romperse
    public int durability;
    public Color color;

    public static ShieldInstance Create(ShieldTier tier)
    {
        switch (tier)
        {
            case ShieldTier.Advanced:
                return new ShieldInstance
                {
                    name = "Escudo avanzado", tier = tier, blockPercent = 0.9f,
                    maxDurability = 20, durability = 20, color = new Color(0.3f, 0.55f, 1f)
                };
            default:
                return new ShieldInstance
                {
                    name = "Escudo básico", tier = tier, blockPercent = 0.5f,
                    maxDurability = 20, durability = 20, color = new Color(0.6f, 0.4f, 0.2f)
                };
        }
    }
}

// Escudo en el suelo: se equipa al tocarlo (reemplaza el que lleves).
public class ShieldPickup : MonoBehaviour
{
    public ShieldTier tier = ShieldTier.Basic;

    void Update()
    {
        transform.Rotate(0f, 60f * Time.deltaTime, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        var combat = other.GetComponent<PlayerCombat>();
        if (combat == null) return;
        combat.EquipShield(ShieldInstance.Create(tier));
        Destroy(gameObject);
    }
}
