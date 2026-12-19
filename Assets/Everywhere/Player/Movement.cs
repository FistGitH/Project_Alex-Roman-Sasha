using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class Movement : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference move;
    [SerializeField] private InputActionReference jump;

    [Header("Player Sounds")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] walkSounds;
    [SerializeField] private AudioClip[] runSounds;
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip tiredSound;

    private float stepTimer;
    private AudioSource foot;

    [Header("Footsteps")]
    public float walkStepDelay = 1f;
    public float runStepDelay = 1.5f;

    [Header("Movement")]
    public float walkSpeed = 5f;
    public float runSpeed = 8f;
    public float crouchSpeed = 2.5f;

    [Header("Stamina")]
    public float maxStamina = 5f;
    public float staminaDrain = 1f;
    public float staminaRecover = 1.5f;
    public float tiredTime = 2f;

    [SerializeField] private UnityEngine.UI.Slider staminaSlider;

    private float stamina;
    private bool exhausted;
    private float exhaustedTimer;

    [Header("Movement Smooth")]
    public float acceleration = 12f;
    public float deceleration = 18f;
    public float airControl = 0.35f;

    [Header("Low Stamina Effects")]
    public float lowStaminaPercent = 0.2f;
    public float tiredRunMultiplier = 0.5f;
    public float staminaUIFadeSpeed = 3f;

    private CanvasGroup staminaCanvas;

    [Header("Jump")]
    public float jumpForce = 7f;
    public bool Airborne => jumps != 0;

    [Header("Ladder")]
    [SerializeField] private Transform ladderDirection;
    [SerializeField] private float ladderUpSpeed = 5f;
    [SerializeField] private float ladderDownSpeed = 3f;
    [SerializeField] private float ladderForce = 30f;

    private bool isOnLadder;
    private ApartmentStairs stairs;
    private bool onSteps;
    private ConstantForce ladderGravity;
    private Vector3 ladderNormal;

    [Header("Camera")]
    [SerializeField] private Transform cameraTransform;

    public float mouseSensitivity = 2f;
    public float minLook = -80f;
    public float maxLook = 80f;
    public float cameraHeight = 1.7f;

    [Header("FOV")]
    [SerializeField] private Camera playerCamera;

    public bool MorningBusy { get; set; }
    public Camera View => playerCamera;
    public float normalFOV = 75f;
    public float runFOV = 85f;
    public float fovSmooth = 8f;

    [Header("Crouch")]
    public float standHeight = 2f;
    public float crouchHeight = 1.1f;
    public float crouchSmooth = 10f;

    [Header("Camera Crouch")]
    public float standCameraHeight = 1.7f;
    public float crouchCameraHeight = 0.9f;
    public float cameraCrouchSmooth = 10f;

    float wakeTime;
    private float currentCameraHeight;

    [Header("Head Bob")]
    public float bobSpeed = 12f;
    public float bobAmount = 0.05f;

    [Header("Jump Camera")]
    public float jumpCameraOffset = -0.12f;
    public float landCameraOffset = 0.15f;
    public float cameraAnimSmooth = 8f;

    private Rigidbody rb;
    private CapsuleCollider capsule;

    private Vector2 input;

    private float rotX;
    private float rotY;

    private bool jumpPressed;
    private bool isRunning;
    private bool isCrouching;
    private readonly Collider[] headroomHits = new Collider[16];

    private int jumps;

    private float currentHeight;
    private float bobTimer, stepOffset, stairLean;
    private float cameraOffsetY;

    private Vector3 currentVelocity;

    // ==============================
    // CAR
    // ==============================

    private bool inCar;
    public bool OnFoot => isActiveAndEnabled && !inCar;
    private bool nearCar;

    private Car currentCar;

    // ==============================
    // AWAKE
    // ==============================

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();

        rb.freezeRotation = true;
        rotY = transform.eulerAngles.y;
        switch (gameObject.scene.name)
        {
            case "TheLand_Scene":
                rotY = 176;
                wakeTime=2.65f;
                // The apartment is authored at a larger scale than the vehicles and ship.
                standCameraHeight = 2.46f;
                standHeight = 2.71f;
                crouchCameraHeight = 1.32f;
                crouchHeight = 1.58f;
                capsule.radius = .405f;
                stairs = new GameObject("Apartment stair runs").AddComponent<ApartmentStairs>();
                stairs.Install();
                break;
            case "Office_Scene": rotY=90; standCameraHeight=1.77f; standHeight=2; break;
            case "RideToWork": rotY = 19; standCameraHeight=1.77f; break;
            case "Pier_Scene":
                standCameraHeight=1.78f;
                walkSpeed=Mathf.Min(walkSpeed,4.6f);
                runSpeed=Mathf.Min(runSpeed,8.35f);
                crouchSpeed=Mathf.Min(crouchSpeed,2.1f);
                break;
            case "SpaceShipHorrorStart_Scene": rotY = -128; break;
            case "UnderWaterBase_Scene":
                rotY = 84;
                float scaleY=Mathf.Abs(transform.lossyScale.y);
                standHeight=1.96f/scaleY;
                crouchHeight=1.14f/scaleY;
                standCameraHeight=1.76f;
                break;
        }
        if (SettingsManager.Instance) mouseSensitivity *= SettingsManager.Instance.mouseSensitivity;

        move.action.Enable();
        jump.action.Enable();

        currentHeight = standHeight;
        capsule.height = currentHeight;
        capsule.center = Vector3.up * (currentHeight * .5f);
        currentCameraHeight = standCameraHeight;

        stamina = maxStamina;

        if (staminaSlider != null)
        {
            staminaSlider.maxValue = maxStamina;
            staminaSlider.value = stamina;

            staminaCanvas =
                staminaSlider.GetComponent<CanvasGroup>();

            if (staminaCanvas == null)
            {
                staminaCanvas =
                    staminaSlider.gameObject.AddComponent<CanvasGroup>();
            }

            staminaCanvas.alpha = 0f;
        }

        if (playerCamera != null)
        {
            CampaignPause.ApplyView(this);
            playerCamera.fieldOfView = normalFOV;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        ladderGravity = GetComponent<ConstantForce>();

        if (ladderGravity != null)
        {
            ladderGravity.enabled = false;
        }
    }

    // ==============================
    // UPDATE
    // ==============================

    private void Update()
    {
        if (MorningBusy) return;
        if (inCar || Time.timeScale <= 0)
            return;

        // E = войти в машину
        if (Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (nearCar && currentCar != null)
            {
                currentCar.EnterCar(gameObject);
                return;
            }
        }

        input = move.action.ReadValue<Vector2>();

        // Прыжок
        if (jump.action.WasPressedThisFrame())
        {
            jumpPressed = true;
        }

        // Мышь
        if (Mouse.current != null)
        {
            Vector2 mouse =
                Mouse.current.delta.ReadValue();

            rotY += mouse.x *
                    mouseSensitivity *
                    0.1f;

            rotX -= (CampaignPause.Invert ? -mouse.y : mouse.y) *
                    mouseSensitivity *
                    0.1f;

            rotX =
                Mathf.Clamp(
                    rotX,
                    minLook,
                    maxLook
                );
        }

        bool crouchRequested = Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;
        isCrouching = crouchRequested || !CheckCanStand();

        if (Keyboard.current != null)
        {

            // Бег
            isRunning =
                Keyboard.current.leftShiftKey.isPressed &&
                input.sqrMagnitude > 0.01f &&
                !isCrouching &&
                !exhausted;
        }

        HandleStamina();
        HandleFootsteps();
    }

    // ==============================
    // FIXED UPDATE
    // ==============================

    private void FixedUpdate()
    {
        if (MorningBusy) return;
        if (inCar || Time.timeScale <= 0)
            return;

        Vector3 stairNormal=Vector3.up;
        onSteps=stairs && stairs.Support(rb,capsule,out stairNormal);
        float targetSpeed = walkSpeed;

        if (isOnLadder)
        {
            targetSpeed =
                walkSpeed * 0.5f;
        }

        if (isRunning && !isOnLadder)
        {
            targetSpeed = runSpeed;

            float staminaPercent =
                stamina / maxStamina;

            if (staminaPercent <=
                lowStaminaPercent)
            {
                targetSpeed *=
                    tiredRunMultiplier;
            }
        }

        if (isCrouching &&
            !isOnLadder)
        {
            targetSpeed =
                crouchSpeed;
        }

        Vector3 forward =
            Quaternion.Euler(
                0f,
                rotY,
                0f
            ) * Vector3.forward;

        Vector3 right =
            Quaternion.Euler(
                0f,
                rotY,
                0f
            ) * Vector3.right;

        Vector3 targetVelocity =
            (
                forward * input.y +
                right * input.x
            ).normalized *
            targetSpeed;

        if (onSteps)
        {
            targetVelocity = Vector3.ClampMagnitude(targetVelocity,isRunning ? 4.3f : 3.1f);
            targetVelocity = Vector3.ProjectOnPlane(targetVelocity, stairNormal).normalized * targetVelocity.magnitude;
        }
        float control =
            IsGrounded() || isOnLadder
                ? 1f
                : airControl;

        float smooth =
            targetVelocity.magnitude >
            currentVelocity.magnitude
                ? acceleration
                : deceleration;

        currentVelocity =
            Vector3.Lerp(
                currentVelocity,
                targetVelocity,
                smooth *
                control *
                Time.fixedDeltaTime
            );

        if (onSteps)
        {
            currentVelocity=Vector3.ProjectOnPlane(currentVelocity,stairNormal);
            rb.linearVelocity=currentVelocity-stairNormal*.12f;
        }
        else
        {
            currentVelocity.y=0;
            rb.linearVelocity=new Vector3(currentVelocity.x,rb.linearVelocity.y,currentVelocity.z);
        }

        rb.MoveRotation(
            Quaternion.Euler(
                0f,
                rotY,
                0f
            )
        );

        // LADDER
        if (isOnLadder &&
            ladderDirection != null)
        {
            float speed =
                input.y > 0f
                    ? ladderUpSpeed
                    : ladderDownSpeed;

            Vector3 climbVelocity =
                ladderDirection.forward *
                (input.y * speed);

            rb.linearVelocity =
                climbVelocity;
        }

        if(onSteps)jumpPressed=false;
        // JUMP
        if (jumpPressed &&
            !isOnLadder)
        {
            if (jumps == 0 && IsGrounded() && stamina >= maxStamina * .1f)
            {
                rb.linearVelocity =
                    new Vector3(
                        rb.linearVelocity.x,
                        0f,
                        rb.linearVelocity.z
                    );

                rb.AddForce(
                    Vector3.up * jumpForce,
                    ForceMode.Impulse
                );

                if (jumpSound != null &&
                    audioSource != null)
                {
                    audioSource.PlayOneShot(
                        jumpSound
                    );
                }

                jumps = 1;
                stamina = Mathf.Max(0, stamina - maxStamina * .1f);
                if (staminaSlider) { staminaSlider.value = stamina; ShowStaminaUI(); }

                cameraOffsetY =
                    jumpCameraOffset;
            }

            jumpPressed = false;
        }

        // LADDER GRAVITY
        if (isOnLadder)
        {
            rb.useGravity = false;

            rb.AddForce(
                -ladderNormal *
                ladderForce,
                ForceMode.Force
            );
        }
        else
        {
            rb.useGravity = !onSteps;
        }
    }

    // ==============================
    // CAMERA
    // ==============================

    private void LateUpdate()
    {
        if (MorningBusy) return;
        if (inCar || Time.timeScale <= 0)
            return;

        HandleCrouch();

        if (cameraTransform == null)
            return;
        HandleHeadBob();
        HandleCameraAnimation();
        HandleFOV();

        Vector3 cameraPosition =
            transform.position +
            Vector3.up *
            currentCameraHeight;

        cameraPosition.y += cameraOffsetY + stepOffset;

        if(wakeTime>0)
        {
            wakeTime=Mathf.Max(0,wakeTime-Time.deltaTime);
            var unroll=Mathf.SmoothStep(0,1,Mathf.Clamp01((2.65f-wakeTime)/1.45f));
            var rise=Mathf.SmoothStep(0,1,Mathf.Clamp01((1.7f-wakeTime)/1.7f));
            var sitting=Mathf.Sin(Mathf.PI*rise);
            cameraPosition+=Vector3.down*(1-rise)*1.21f+transform.forward*.19f*sitting;
            cameraTransform.SetPositionAndRotation(cameraPosition,
                Quaternion.Euler(rotX-44*(1-unroll)+sitting*16,rotY+11*(1-unroll),-37*(1-unroll)));
            if(rb.linearVelocity.sqrMagnitude>1 && Mathf.Abs(rb.linearVelocity.y)<.2f)wakeTime=0;
            return;
        }
        cameraTransform.position =
            cameraPosition;

        cameraTransform.rotation =
            Quaternion.Euler(
                rotX,
                rotY,
                0f
            );
    }

    // ==============================
    // CAR
    // ==============================

    public void ResetMotion()
    {
        currentVelocity = Vector3.zero;
        jumpPressed = isOnLadder = false;
        jumps = 0;
        rb.useGravity = true;
        if (ladderGravity) ladderGravity.enabled = false;
    }

    public void SetInCar(bool value)
    {
        inCar = value;
        if (!value) rotY = transform.eulerAngles.y;

        input = Vector2.zero;
        currentVelocity = Vector3.zero;

        jumpPressed = false;
        isRunning = false;
        isCrouching = false;

        if (rb != null)
        {
            rb.linearVelocity =
                Vector3.zero;

            rb.angularVelocity =
                Vector3.zero;
        }

        // Выключаем обычную камеру игрока
        if (playerCamera != null)
        {
            playerCamera.gameObject
                .SetActive(!value);
        }
        else if (cameraTransform != null)
        {
            cameraTransform.gameObject
                .SetActive(!value);
        }
    }

    // ==============================
    // FOV
    // ==============================

    private void HandleFOV()
    {
        if (playerCamera == null)
            return;

        float targetFOV =
            isRunning
                ? runFOV
                : normalFOV;

        playerCamera.fieldOfView =
            Mathf.Lerp(
                playerCamera.fieldOfView,
                targetFOV,
                Time.deltaTime *
                fovSmooth
            );
    }

    // ==============================
    // HEAD BOB
    // ==============================

    private void HandleHeadBob()
    {
        Vector3 horizontalVelocity =
            rb.linearVelocity;

        horizontalVelocity.y = 0f;

        bool walking = !isOnLadder && horizontalVelocity.sqrMagnitude > .2f && IsGrounded();
        float amplitude = CampaignPause.Sway ? Mathf.Min(.028f, bobAmount * .5f) : 0f;
        float target = Mathf.Sin(Time.time * 1.65f) * .0028f;
        if (walking)
        {
            bobTimer += Time.deltaTime * bobSpeed * (isCrouching ? .66f : isRunning ? 1.28f : 1);
            target += Mathf.Sin(bobTimer) * amplitude * (isCrouching ? .32f : isRunning ? 1 : .58f);
        }
        float slope=onSteps ? Mathf.Clamp(rb.linearVelocity.y*.4f,-1,1) : 0;
        stairLean=Mathf.Lerp(stairLean,slope,1-Mathf.Exp(-7*Time.deltaTime));
        target+=stairLean*.023f;
        stepOffset = Mathf.Lerp(stepOffset, target, 1 - Mathf.Exp(-14 * Time.deltaTime));
    }

    // ==============================
    // CAMERA ANIMATION
    // ==============================

    private void HandleCameraAnimation()
    {
        cameraOffsetY =
            Mathf.Lerp(
                cameraOffsetY,
                0f,
                Time.deltaTime *
                cameraAnimSmooth
            );
    }

    // ==============================
    // CROUCH
    // ==============================

    private void HandleCrouch()
    {
        float targetHeight = isCrouching ? crouchHeight : standHeight;

        currentHeight =
            Mathf.Lerp(
                currentHeight,
                targetHeight,
                Time.deltaTime *
                crouchSmooth
            );

        capsule.height =
            currentHeight;

        capsule.center =
            new Vector3(
                0f,
                currentHeight / 2f,
                0f
            );

        float targetCameraHeight =
            isCrouching
                ? crouchCameraHeight
                : standCameraHeight;

        currentCameraHeight =
            Mathf.Lerp(
                currentCameraHeight,
                targetCameraHeight,
                Time.deltaTime *
                cameraCrouchSmooth
            );
    }

    private bool CheckCanStand()
    {
        Vector3 scale = transform.lossyScale;
        float radius = capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float crouched = Mathf.Max(crouchHeight * Mathf.Abs(scale.y), 2f * radius);
        float standing = Mathf.Max(standHeight * Mathf.Abs(scale.y), crouched);
        Vector3 up = transform.up;
        Vector3 bottom = transform.position + up * (crouched - radius);
        Vector3 top = transform.position + up * (standing - radius);

        // Inspect the extra headroom, including ceilings already touching the capsule.
        int count = Physics.OverlapCapsuleNonAlloc(bottom, top, Mathf.Max(0.001f, radius - 0.01f),
            headroomHits, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider hit = headroomHits[i];
            if (hit.attachedRigidbody != rb &&
                !Physics.GetIgnoreLayerCollision(gameObject.layer, hit.gameObject.layer) &&
                !Physics.GetIgnoreCollision(capsule, hit))
                return false;
        }

        return count < headroomHits.Length;
    }

    // ==============================
    // GROUND
    // ==============================

    private bool IsGrounded()
    {
        if (onSteps) return true;
        return Physics.Raycast(transform.position + Vector3.up * .15f, Vector3.down,
            out var floor, .32f, ~0, QueryTriggerInteraction.Ignore) && floor.normal.y > .55f;
    }

    // ==============================
    // STAMINA
    // ==============================

    private void HandleStamina()
    {
        bool runningNow =
            isRunning &&
            input.sqrMagnitude >
            0.01f;

        if (runningNow)
        {
            stamina -=
                staminaDrain *
                Time.deltaTime;

            if (staminaSlider != null)
            {
                ShowStaminaUI();
            }

            if (stamina <= 0f)
            {
                stamina = 0f;

                exhausted = true;
                exhaustedTimer =
                    tiredTime;

                if (tiredSound != null &&
                    audioSource != null)
                {
                    audioSource.PlayOneShot(
                        tiredSound
                    );
                }

                if (staminaSlider != null)
                {
                    staminaSlider
                        .fillRect
                        .GetComponent<
                            UnityEngine.UI.Image>()
                        .color =
                        HorrorUI.Alert;
                }
            }
        }
        else
        {
            if (!exhausted)
            {
                stamina +=
                    staminaRecover *
                    Time.deltaTime;
            }
        }

        if (exhausted)
        {
            exhaustedTimer -=
                Time.deltaTime;

            if (exhaustedTimer <= 0f)
            {
                exhausted = false;

                if (staminaSlider != null)
                {
                    staminaSlider
                        .fillRect
                        .GetComponent<
                            UnityEngine.UI.Image>()
                        .color =
                        HorrorUI.Signal;
                }
            }
        }

        stamina =
            Mathf.Clamp(
                stamina,
                0f,
                maxStamina
            );

        if (staminaSlider != null)
        {
            staminaSlider.value =
                stamina;
        }

        if (stamina >= maxStamina)
        {
            HideStaminaUI();
        }
        else
        {
            ShowStaminaUI();
        }
    }

    private void ShowStaminaUI()
    {
        if (staminaCanvas == null)
            return;

        staminaSlider.gameObject
            .SetActive(true);

        staminaCanvas.alpha =
            Mathf.Lerp(
                staminaCanvas.alpha,
                1f,
                Time.deltaTime *
                staminaUIFadeSpeed
            );
    }

    private void HideStaminaUI()
    {
        if (staminaCanvas == null)
            return;

        staminaCanvas.alpha =
            Mathf.Lerp(
                staminaCanvas.alpha,
                0f,
                Time.deltaTime *
                staminaUIFadeSpeed
            );

        if (staminaCanvas.alpha <=
            0.01f)
        {
            staminaSlider.gameObject
                .SetActive(false);
        }
    }

    // ==============================
    // FOOTSTEPS
    // ==============================

    private void HandleFootsteps()
    {
        Vector3 horizontalVelocity =
            rb.linearVelocity;

        horizontalVelocity.y = 0f;

        bool moving =
            horizontalVelocity.magnitude >
            0.5f &&
            IsGrounded();

        if (!moving)
            return;

        stepTimer -= Time.deltaTime;

        if (stepTimer > 0) return;
        PlayStepSound();
        float cadence = isCrouching ? .61f : isRunning ? Mathf.Clamp(runStepDelay,.25f,.31f) : Mathf.Clamp(walkStepDelay,.36f,.47f);
        if(onSteps && !isCrouching)cadence=isRunning?.265f:.345f;
        stepTimer = cadence + Random.Range(-.025f,.025f);
    }

    private void PlayStepSound()
    {
        if (audioSource == null)
            return;

        AudioClip[] clips =
            isRunning
                ? runSounds
                : walkSounds;

        if (clips == null ||
            clips.Length == 0)
            return;

        int random =
            Random.Range(
                0,
                clips.Length
            );

        if (!clips[random]) return;
        if (!foot)
        {
            foot = gameObject.AddComponent<AudioSource>();
            foot.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
            foot.playOnAwake = false;
        }
        bool metal = onSteps || gameObject.scene.name == "UnderWaterBase_Scene" || gameObject.scene.name == "SpaceShipHorrorStart_Scene";
        bool soft = false;
        if (Physics.Raycast(transform.position+Vector3.up*.3f,Vector3.down,out var hit,1.8f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var surface = hit.collider.name.ToLowerInvariant();
            soft = surface.Contains("rug") || surface.Contains("carpet") || surface.Contains("grass");
            metal |= surface.Contains("steel") || surface.Contains("metal");
        }
        foot.pitch = (soft ? .86f : metal ? 1.07f : .98f) * Random.Range(.96f,1.04f);
        foot.volume = audioSource.volume * (isCrouching ? .24f : isRunning ? .9f : .6f) * (soft ? .65f : 1);
        foot.PlayOneShot(clips[random]);
    }

    // ==============================
    // COLLISIONS
    // ==============================

    private static bool SupportingContact(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
            if (collision.GetContact(i).normal.y > .55f) return true;
        return false;
    }

    private void OnCollisionEnter(
        Collision collision)
    {
        if (rb.linearVelocity.y <= .1f && SupportingContact(collision))
        {
            jumps = 0;

            cameraOffsetY =
                landCameraOffset;
        }
    }

    private void OnCollisionStay(
        Collision collision)
    {
        if (rb.linearVelocity.y <= .1f && SupportingContact(collision))
        {
            jumps = 0;
        }
    }

    // ==============================
    // TRIGGERS
    // ==============================

    private void OnTriggerEnter(
        Collider other)
    {
        // LADDER
        if (other.CompareTag("Ladder"))
        {
            isOnLadder = true;

            ladderNormal =
                -other.transform.forward;

            if (ladderGravity != null)
            {
                ladderGravity.enabled =
                    true;
            }
        }

        // CAR
        if (other.CompareTag("Car"))
        {
            Car foundCar =
                other.GetComponentInParent<Car>();

            if (foundCar != null)
            {
                nearCar = true;
                currentCar = foundCar;
            }
        }
    }

    private void OnTriggerExit(
        Collider other)
    {
        // LADDER
        if (other.CompareTag("Ladder"))
        {
            isOnLadder = false;

            if (ladderGravity != null)
            {
                ladderGravity.enabled =
                    false;
            }
        }

        // CAR
        if (other.CompareTag("Car"))
        {
            Car foundCar =
                other.GetComponentInParent<Car>();

            if (foundCar ==
                currentCar)
            {
                nearCar = false;
                currentCar = null;
            }
        }
    }
}