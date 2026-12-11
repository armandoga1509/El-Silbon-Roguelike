using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
    public float mouseSensitivity = 2f;
    public float gravity = -20f;
    public Transform cameraPivot;

    CharacterController cc;
    float pitch;
    float verticalVelocity;
    PlayerCombat combat;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        combat = GetComponent<PlayerCombat>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        // Mirar
        float mx = Input.GetAxis("Mouse X") * mouseSensitivity;
        float my = Input.GetAxis("Mouse Y") * mouseSensitivity;
        transform.Rotate(0f, mx, 0f);
        pitch = Mathf.Clamp(pitch - my, -85f, 85f);
        if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        // Mover
        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        input = Vector3.ClampMagnitude(input, 1f);
        bool blocking = combat != null && combat.IsBlocking;
        float speed = (!blocking && Input.GetKey(KeyCode.LeftShift)) ? sprintSpeed : walkSpeed;
        if (blocking) speed *= combat.blockMoveMultiplier;
        Vector3 move = transform.TransformDirection(input) * speed;

        if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        cc.Move(move * Time.deltaTime);
    }

    public void Teleport(Vector3 position)
    {
        cc = GetComponent<CharacterController>();
        cc.enabled = false;
        transform.position = position;
        cc.enabled = true;
        verticalVelocity = 0f;
    }
}
