using UnityEngine;

// The Dead Hour - first-person player (WASD + mouse, F flashlight)
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance;

    [Header("References")]
    public Camera playerCamera;          // Main Camera (child of Player)
    public Light flashlight;             // Spot Light (child of camera)

    [Header("Movement")]
    public float walkSpeed = 2.5f;
    public float runSpeed = 4.5f;        // hold Left Shift
    public float gravity = -9.81f;
    public float mouseSensitivity = 2f;
    public float eyeHeight = 1.7f;

    [Header("Spawn")]
    public bool snapToPlayerStart = true;
    public string spawnMarkerName = "PlayerStart";

    // Other scripts (dialogue, terminal, board) set this false to freeze the player
    [HideInInspector] public bool canMove = true;
    [HideInInspector] public bool canLook = true;

    CharacterController cc;
    float pitch;
    float yVelocity;

    void Awake()
    {
        Instance = this;
        cc = GetComponent<CharacterController>();
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
    }

    void Start()
    {
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f;

        if (playerCamera != null)
        {
            playerCamera.transform.localPosition = new Vector3(0f, eyeHeight, 0f);
            playerCamera.transform.localRotation = Quaternion.identity;
            playerCamera.nearClipPlane = 0.05f;
        }

        if (snapToPlayerStart)
        {
            Transform spawn = FindByPrefix(spawnMarkerName);
            if (spawn != null)
            {
                cc.enabled = false;
                transform.position = spawn.position + Vector3.up * 0.05f;
                cc.enabled = true;
            }
            else Debug.LogWarning("PlayerController: no object named " + spawnMarkerName);
        }

        if (flashlight != null) flashlight.enabled = false;
        SetCursorLocked(true);
    }

    void Update()
    {
        // --- Mouse look ---
        if (canLook && Cursor.lockState == CursorLockMode.Locked)
        {
            float mx = Input.GetAxis("Mouse X") * mouseSensitivity;
            float my = Input.GetAxis("Mouse Y") * mouseSensitivity;
            transform.Rotate(0f, mx, 0f);
            pitch = Mathf.Clamp(pitch - my, -80f, 80f);
            if (playerCamera != null)
                playerCamera.transform.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        // --- Walking ---
        Vector3 move = Vector3.zero;
        if (canMove)
        {
            float h = Input.GetAxisRaw("Horizontal");   // A / D
            float v = Input.GetAxisRaw("Vertical");     // W / S
            move = transform.right * h + transform.forward * v;
            if (move.sqrMagnitude > 1f) move.Normalize();
            float speed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;
            move *= speed;
        }

        // --- Gravity ---
        if (cc.isGrounded && yVelocity < 0f) yVelocity = -2f;
        yVelocity += gravity * Time.deltaTime;
        move.y = yVelocity;
        cc.Move(move * Time.deltaTime);

        // --- Flashlight (F) ---
        if (Input.GetKeyDown(KeyCode.F) && flashlight != null)
            flashlight.enabled = !flashlight.enabled;

        // --- Temporary cursor control (GameManager pause menu replaces this later) ---
        if (Input.GetKeyDown(KeyCode.Escape)) SetCursorLocked(false);
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked && canLook)
            SetCursorLocked(true);
    }

    public void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void Freeze(bool frozen)
    {
        canMove = !frozen;
        canLook = !frozen;
        SetCursorLocked(!frozen);
    }

    // Blender names can end in .001, so match the start of the name
    public static Transform FindByPrefix(string prefix)
    {
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name.StartsWith(prefix)) return t;
        return null;
    }
}