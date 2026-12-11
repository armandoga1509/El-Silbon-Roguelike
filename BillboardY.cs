using UnityEngine;

// Hace que una imagen 2D (SpriteRenderer) siempre mire hacia el jugador.
// Solo gira en el eje vertical (Y), así el personaje no se inclina al mirar arriba o abajo.
public class BillboardY : MonoBehaviour
{
    Transform target;

    void LateUpdate()
    {
        if (target == null)
        {
            var p = FindObjectOfType<PlayerController>();
            if (p == null) return;
            target = p.transform;
        }

        // El lado visible de un sprite es el -Z, así que el +Z debe apuntar lejos del jugador
        Vector3 away = transform.position - target.position;
        away.y = 0f;
        if (away.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(away);
    }
}
