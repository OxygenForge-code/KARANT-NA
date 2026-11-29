using UnityEngine;

public static class MobileInput
{
    public static Vector2 Move;
    public static Vector2 LookDelta;
    public static bool Sprint;
    public static bool InteractPressed;
    public static bool FlashlightPressed;
}

public class PlayerController : MonoBehaviour
{
    public CharacterController Controller;
    public Camera Cam;
    public Transform CamPivot;
    public Flashlight Torch;
    public PlayerStats Stats;

    public float WalkSpeed = 3.0f;
    public float SprintSpeed = 5.4f;
    public float CrouchSpeed = 1.55f;
    public float MouseSensitivity = 2.4f;
    public float EyeHeight = 1.62f;
    public float CrouchEyeHeight = 1.05f;

    float yaw;
    float pitch;
    float bobTime;
    float bobAmount;
    float shake;
    float stepDistance;
    float eyeHeight;
    Vector3 velocity;
    bool sprinting;
    bool crouching;
    bool cursorLocked;

    public IInteractable Focus { get; private set; }

    public void Setup()
    {
        yaw = transform.eulerAngles.y;
        eyeHeight = EyeHeight;
        CamPivot.localPosition = new Vector3(0f, EyeHeight, 0f);
        LockCursor(true);
    }

    public void LockCursor(bool locked)
    {
        cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void AddShake(float amount)
    {
        shake = Mathf.Max(shake, amount);
    }

    public void Teleport(Vector3 pos)
    {
        Controller.enabled = false;
        transform.position = pos;
        Controller.enabled = true;
    }

    void Update()
    {
        if (GameManager.I == null || GameManager.I.Current != GameManager.GameState.Playing) return;

        HandleLook();
        HandleMove();
        HandleInteract();
        HandleFlashlight();
    }

    void HandleLook()
    {
        float mx = 0f, my = 0f;
        if (cursorLocked)
        {
            mx = Input.GetAxis("Mouse X") * MouseSensitivity;
            my = Input.GetAxis("Mouse Y") * MouseSensitivity;
        }
        mx += MobileInput.LookDelta.x;
        my += MobileInput.LookDelta.y;
        MobileInput.LookDelta = Vector2.zero;

        yaw += mx;
        pitch = Mathf.Clamp(pitch - my, -85f, 85f);

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        CamPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void HandleMove()
    {
        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        input += MobileInput.Move;
        input = Vector2.ClampMagnitude(input, 1f);

        bool wantSprint = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || MobileInput.Sprint)
                          && input.y > 0.1f && !crouching;
        sprinting = wantSprint && Stats != null && Stats.CanSprint;

        bool wantCrouch = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        if (wantCrouch != crouching)
        {
            crouching = wantCrouch;
        }

        float targetEye = crouching ? CrouchEyeHeight : EyeHeight;
        eyeHeight = Mathf.Lerp(eyeHeight, targetEye, Time.deltaTime * 8f);

        float speed = crouching ? CrouchSpeed : (sprinting ? SprintSpeed : WalkSpeed);
        if (Stats != null && Stats.Fear > 70f) speed *= 0.95f;

        Vector3 dir = (transform.right * input.x + transform.forward * input.y);
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        if (Controller.isGrounded && velocity.y < 0f) velocity.y = -2f;
        velocity.y += -18f * Time.deltaTime;

        Controller.Move((dir * speed + velocity) * Time.deltaTime);

        if (Stats != null) Stats.SetMovement(sprinting, crouching, dir.sqrMagnitude > 0.05f);

        UpdateHeadBob(speed, dir.magnitude);
        UpdateFootsteps(speed, dir.magnitude);
    }

    void UpdateHeadBob(float speed, float moveAmount)
    {
        if (moveAmount > 0.05f && Controller.isGrounded)
        {
            bobTime += Time.deltaTime * (sprinting ? 11f : (crouching ? 4.5f : 7.5f));
            bobAmount = Mathf.Lerp(bobAmount, sprinting ? 0.055f : 0.03f, Time.deltaTime * 5f);
        }
        else
        {
            bobTime += Time.deltaTime * 1.6f;
            bobAmount = Mathf.Lerp(bobAmount, 0f, Time.deltaTime * 4f);
        }

        float fearSway = Stats != null ? Stats.Fear * 0.00012f : 0f;
        Vector3 offset = new Vector3(
            Mathf.Sin(bobTime * 0.5f) * bobAmount * 0.6f,
            Mathf.Abs(Mathf.Cos(bobTime)) * bobAmount - bobAmount * 0.4f,
            0f);
        offset.x += Mathf.Sin(Time.time * 1.7f) * fearSway;
        offset.y += Mathf.Sin(Time.time * 2.3f) * fearSway;

        if (shake > 0.001f)
        {
            shake = Mathf.Max(0f, shake - Time.deltaTime * 1.8f);
            offset += new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * shake * 0.06f;
        }

        CamPivot.localPosition = Vector3.Lerp(CamPivot.localPosition,
            new Vector3(offset.x, eyeHeight + offset.y, 0f), Time.deltaTime * 14f);
        CamPivot.localRotation = Quaternion.Euler(pitch + offset.y * 6f, 0f, -offset.x * 12f);
    }

    void UpdateFootsteps(float speed, float moveAmount)
    {
        if (!Controller.isGrounded || moveAmount < 0.1f) return;

        float stride = crouching ? 2.9f : (sprinting ? 2.05f : 2.35f);
        stepDistance += speed * Time.deltaTime;
        if (stepDistance < stride) return;
        stepDistance = 0f;

        float noise = crouching ? 2.5f : (sprinting ? 15f : 7f);
        if (Stats != null) Stats.SetNoise(noise);
        AudioDirector.I.PlayFootstep(transform.position, crouching ? 0.35f : (sprinting ? 1f : 0.65f), sprinting);
        EnemyAI.NotifyNoise(transform.position, noise);
    }

    void HandleInteract()
    {
        Focus = FindFocus();

        if (Input.GetKeyDown(KeyCode.E) || MobileInput.InteractPressed)
        {
            MobileInput.InteractPressed = false;
            if (Focus != null && Focus.CanInteract) Focus.Interact();
        }
    }

    IInteractable FindFocus()
    {
        Ray ray = new Ray(Cam.transform.position, Cam.transform.forward);
        RaycastHit hit;
        if (!Physics.Raycast(ray, out hit, 2.8f, ~0, QueryTriggerInteraction.Collide)) return null;
        return hit.collider.GetComponentInParent<IInteractable>();
    }

    void HandleFlashlight()
    {
        if (Input.GetKeyDown(KeyCode.F) || MobileInput.FlashlightPressed)
        {
            MobileInput.FlashlightPressed = false;
            if (Torch != null) Torch.Toggle();
        }
    }
}
