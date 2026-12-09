using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] private PlayerSO stats;

    [Header("References")]
    [SerializeField] public Rigidbody rb;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private Transform playerCamera;
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private AudioSource sfxSource;

    public Animator anim;

    protected IPlayerState currentState;

    private bool isGrounded;
    private bool wasGrounded = true;
    private bool hasGroundCollision;
    private bool jumpRequested;
    private float jumpCooldownTimer;

    private float stepTimer;
    private bool isRunning;

    private InputSystem_Actions actions;
    private IEventBus _eventBus;

    [Header("Movement")]
    private Vector3 movementInput;
    public Vector3 MovementInput => movementInput;
    public PlayerSO Stats => stats;

    private Vector2 look;
    private float yaw;
    private float pitch;

    private int groundLayer;
    private int wallLayer;
    
    private bool isDead;
    
    private void OnEnable()
    {
        actions.Player.Enable();
        actions.Player.Jump.performed += DoJump;
    }

    public void Awake()
    {
        _eventBus = ServiceLocator.GetService<IEventBus>();

        actions = new InputSystem_Actions();
        yaw = transform.eulerAngles.y;
        pitch = 0f;
        
        groundLayer = LayerMask.NameToLayer("Ground");
        wallLayer = LayerMask.NameToLayer("Wall");
    }

    public void Start()
    {
        ChangeState(new PlayerIdleState(this));
        _eventBus.Subscribe<PlayerDeathEvent>(OnPlayerDeath);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    public void Update()
    {
        if (isDead)
            return;
        
        isRunning = actions.Player.Sprint.IsPressed();

        HandleFootsteps();

        if (currentState != null)
        {
            currentState.UpdateState();
        }
    }

    public void LateUpdate()
    {
        if (isDead)
            return;
        
        look = actions.Player.Look.ReadValue<Vector2>();
        yaw += look.x * stats.cameraSensitivity.x;
        pitch -= look.y * stats.cameraSensitivity.y;

        pitch = Mathf.Clamp(pitch, -90f, 90f);
    }

    public void FixedUpdate()
    {
        if (isDead)
            return;
        
        Vector2 move = actions.Player.Move.ReadValue<Vector2>();
        movementInput = new Vector3(move.x, 0f, move.y).normalized;

        UpdateGroundedState();
        HandleCameraRotate();
        HandleMovement();

        hasGroundCollision = false;
    }

    private void OnDisable()
    {
        actions.Player.Jump.performed -= DoJump;
        actions.Player.Disable();
    }

    private void OnDestroy()
    {
        _eventBus.Unsubscribe<PlayerDeathEvent>(OnPlayerDeath);
        actions.Dispose();
    }

    private void OnCollisionStay(Collision collision)
    {
        int layer = collision.gameObject.layer;
        if (layer != groundLayer && layer != wallLayer)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            if (Vector3.Angle(normal, Vector3.up) <= stats.maxSlopeAngle)
            {
                hasGroundCollision = true;
                return;
            }
        }
    }

    private void OnPlayerDeath(PlayerDeathEvent deathEvent)
    {
        if (isDead)
            return;

        isDead = true;
        actions.Player.Disable();

        movementInput = Vector3.zero;
        jumpRequested = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        ChangeState(new PlayerDeathState(this));;
    }

    public void ChangeState(IPlayerState newState)
    {
        if (currentState != null)
        {
            currentState.Exit();
        }

        currentState = newState;
        currentState.Enter();
    }

    private void UpdateGroundedState()
    {
        if (jumpCooldownTimer > 0f)
        {
            jumpCooldownTimer -= Time.fixedDeltaTime;
            isGrounded = false;
            wasGrounded = false;
            return;
        }

        bool rayGrounded = false;
        Vector3 rayOrigin = groundCheck.position + Vector3.up * 0.1f;
        float rayDistance = stats.groundDistance + 0.1f;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayDistance, groundMask, QueryTriggerInteraction.Ignore))
        {
            rayGrounded = Vector3.Angle(hit.normal, Vector3.up) <= stats.maxSlopeAngle;
        }

        isGrounded = hasGroundCollision || rayGrounded;

        if (!wasGrounded && isGrounded)
        {
            PlaySFX(stats.land);
        }

        wasGrounded = isGrounded;
    }

    private void HandleFootsteps()
    {
        float horizontalSpeed = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude;
        bool isMoving = isGrounded && horizontalSpeed > 0.1f;

        if (isMoving)
        {
            stepTimer -= Time.deltaTime;

            if (stepTimer <= 0f)
            {
                PlayRandomFootstep();
                stepTimer = isRunning ? stats.runStepInterval : stats.walkStepInterval;
            }
        }
        else
        {
            stepTimer = 0f;
        }
    }

    private void PlayRandomFootstep()
    {
        if (stats.footsteps == null || stats.footsteps.Length == 0 || footstepSource == null)
            return;

        int randomIndex = Random.Range(0, stats.footsteps.Length);
        AudioClip clipToPlay = stats.footsteps[randomIndex];

        footstepSource.pitch = Random.Range(0.9f, 1.0f);
        footstepSource.PlayOneShot(clipToPlay);
    }

    private void PlaySFX(AudioClip clip)
    {
        AudioSource target = sfxSource != null ? sfxSource : footstepSource;

        if (target == footstepSource)
            target.pitch = 1f;

        target.PlayOneShot(clip);
    }

    private void DoJump(InputAction.CallbackContext value)
    {
        if (isDead)
            return;
        
        if (value.performed && isGrounded)
        {
            jumpRequested = true;
        }
    }

    private void HandleMovement()
    {
        if (rb.useGravity && !Mathf.Approximately(stats.gravity, Physics.gravity.y))
        {
            rb.AddForce(Vector3.up * (stats.gravity - Physics.gravity.y), ForceMode.Acceleration);
        }

        rb.AddForce(-(new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z) * 0.75f), ForceMode.VelocityChange);

        float currentSpeed = isRunning ? stats.runSpeed : stats.walkSpeed;
        rb.AddRelativeForce(movementInput * currentSpeed, ForceMode.VelocityChange);

        if (jumpRequested && isGrounded)
        {
            float jumpVelocity = Mathf.Sqrt(2f * stats.jumpHeight * Mathf.Abs(stats.gravity));
            Vector3 velocity = rb.linearVelocity;
            velocity.y = jumpVelocity;
            rb.linearVelocity = velocity;

            jumpRequested = false;
            isGrounded = false;
            wasGrounded = false;
            jumpCooldownTimer = 0.15f;

            PlaySFX(stats.jump);
        }
        else
        {
            jumpRequested = false;
        }
    }

    private void HandleCameraRotate()
    {
        Quaternion bodyRotation = Quaternion.Euler(0f, yaw, 0f);
        rb.MoveRotation(bodyRotation);

        if (playerCamera != null)
        {
            playerCamera.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}