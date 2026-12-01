using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] float moveSpeed = 7f;
    [SerializeField] float gravity = -20f;
    [SerializeField] Transform body;
    [SerializeField] Transform legL;
    [SerializeField] Transform legR;

    CharacterController controller;
    Vector3 velocity;
    float bobT;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (body == null) body = transform;
    }

    void Update()
    {
        var loop = GameLoop.Instance;
        if (loop != null && loop.State != RunState.Running && loop.State != RunState.Ready)
        {
            ApplyIdle();
            return;
        }

        if (loop != null && loop.State == RunState.Ready &&
            (Keyboard.current?.anyKey.wasPressedThisFrame == true ||
             Gamepad.current?.buttonSouth.wasPressedThisFrame == true))
        {
            loop.StartRun();
        }

        if (loop != null && (loop.State == RunState.Won || loop.State == RunState.Lost) &&
            Keyboard.current?.rKey.wasPressedThisFrame == true)
        {
            loop.Restart();
            return;
        }

        Vector2 input = Vector2.zero;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1;
        }
        if (Gamepad.current != null) input += Gamepad.current.leftStick.ReadValue();
        input = Vector2.ClampMagnitude(input, 1f);

        Vector3 move = new Vector3(input.x, 0f, input.y);
        if (move.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), 12f * Time.deltaTime);

        if (controller.isGrounded && velocity.y < 0f) velocity.y = -2f;
        velocity.y += gravity * Time.deltaTime;
        controller.Move((move * moveSpeed + velocity) * Time.deltaTime);

        float speedN = move.magnitude;
        bobT += Time.deltaTime * (2.5f * Mathf.Max(speedN, 0.15f));
        float bob = Mathf.Sin(bobT * Mathf.PI * 2f) * 0.04f * Mathf.Max(speedN, 0.2f);
        if (body != null) body.localPosition = new Vector3(0f, bob, 0f);
        if (legL != null) legL.localRotation = Quaternion.Euler(Mathf.Sin(bobT * Mathf.PI * 2f) * 20f * speedN, 0f, 0f);
        if (legR != null) legR.localRotation = Quaternion.Euler(Mathf.Sin(bobT * Mathf.PI * 2f + Mathf.PI) * 20f * speedN, 0f, 0f);
    }

    void ApplyIdle()
    {
        float breathe = Mathf.Sin(Time.time * 0.6f * Mathf.PI * 2f) * 0.015f;
        if (body != null) body.localPosition = new Vector3(0f, breathe, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Coin"))
        {
            var coin = other.GetComponent<CoinPickup>();
            if (coin != null) coin.Collect();
        }
        else if (other.CompareTag("Hazard"))
        {
            GameLoop.Instance?.HitHazard();
        }
    }
}
