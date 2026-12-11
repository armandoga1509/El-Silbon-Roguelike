using UnityEngine;

// Poción de vida: se recoge al tocarla.
public class HealthPickup : MonoBehaviour
{
    public float healAmount = 30f;

    void Update()
    {
        transform.Rotate(0f, 90f * Time.deltaTime, 0f);
        transform.position += Vector3.up * Mathf.Sin(Time.time * 3f) * 0.2f * Time.deltaTime;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerController>() == null) return;
        other.GetComponent<Health>()?.Heal(healAmount);
        Destroy(gameObject);
    }
}

// Escaleras de salida: llevan al siguiente piso.
public class ExitPortal : MonoBehaviour
{
    void Update()
    {
        transform.Rotate(0f, 45f * Time.deltaTime, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerController>() == null) return;
        GameManager.Instance?.NextFloor();
    }
}
