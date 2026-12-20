using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Car : MonoBehaviour
{
    // RCCP reads its own actions and simulates the drivetrain and suspension.
    private RCCP_CarController vehicle;

    [Header("Camera")]
    [SerializeField] private GameObject carCamera;

    [Header("Audio")]
    [SerializeField] private AudioSource music;
    [SerializeField] private AudioSource engineSound;




    public Action onbreakrules;

    public float SpeedKmh => rb ? rb.linearVelocity.magnitude*3.6f : 0;
    public bool HasDriver => inCar;
    public float Steering => vehicle ? Mathf.Clamp(vehicle.steerAngle / 35f, -1f, 1f) : 0f;
    private AudioSource rushingAir,reverseWhine;

    private AudioSource DrivingLoop(AudioClip clip)
    {
        if(!clip)return null;
        var source=gameObject.AddComponent<AudioSource>();
        source.clip=clip;
        source.volume=0;
        source.loop=true;
        source.playOnAwake=false;
        if(engineSound)source.outputAudioMixerGroup=engineSound.outputAudioMixerGroup;
        return source;
    }

    private void LateUpdate()
    {
        if(!rb)return;
        float speed=Vector3.Dot(rb.linearVelocity,transform.forward);
        float wind=Mathf.SmoothStep(0,.24f,Mathf.Abs(speed)/40f);
        void Fade(AudioSource speaker,float gain,float pitch)
        {
            if(!speaker)return;
            speaker.volume=Mathf.MoveTowards(speaker.volume,inCar && !stoppedByPolice?gain:0,Time.deltaTime*.8f);
            speaker.pitch=pitch;
            if(speaker.volume>.002f && !speaker.isPlaying)speaker.Play();
            if(speaker.volume<=.002f && speaker.isPlaying)speaker.Stop();
        }
        Fade(rushingAir,wind,.84f+wind);
        Fade(reverseWhine,Mathf.Clamp01(-speed*.4f)*.16f,.8f+Mathf.Clamp01(-speed*.12f)*.4f);
    }
    private FieldHands driver;
    private Vector3 chasePosition;
    private Quaternion chaseRotation;
    private Renderer[] shell;
    private bool cockpit;
    public bool Cockpit => cockpit;
    public Transform DriverView => carCamera ? carCamera.transform : null;

    private void SwitchView()
    {
        if (!carCamera) return;
        var view = carCamera.transform;
        if (!driver)
        {
            chasePosition = view.localPosition;
            chaseRotation = view.localRotation;
            shell = Array.FindAll(GetComponentsInChildren<Renderer>(true),
                r => r.enabled && !r.forceRenderingOff && !r.transform.IsChildOf(view));
            driver = carCamera.AddComponent<FieldHands>();
            driver.Setup(rb, null, null);
        }
        cockpit = !cockpit;
        foreach (var r in shell) if (r) r.forceRenderingOff = cockpit;
        if (cockpit)
        {
            view.position = chassis.bounds.center + transform.up * .53f - transform.right * .4f + transform.forward * .25f;
            view.localRotation = Quaternion.Euler(4,0,0);
        }
        else view.SetLocalPositionAndRotation(chasePosition, chaseRotation);
        driver.ShowCockpit(cockpit);
    }
    private bool stoppedByPolice;
    private BoxCollider chassis;
    public Vector3 FrontBumper => transform.TransformPoint(chassis.center + Vector3.forward * (chassis.size.z * .5f));
    public void StopForPolice()
    {
        if (cockpit) SwitchView();
        stoppedByPolice = true;
        ReleaseControls();
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
        if (music != null) music.Stop();
        if (engineSound != null) engineSound.Stop();
    }

    private Rigidbody rb;

    private int lastExitFrame = -1;
    private bool inCar;
    private bool waitForERelease;

    private GameObject player;
    private Movement playerMovement;
    private Rigidbody playerRb;

    private Renderer[] playerRenderers;
    private Collider[] playerColliders;

    private void Awake()
    {
        var campaign=Resources.Load<CampaignArt>("CampaignArt");
        if(campaign && gameObject.scene.name=="RideToWork")
        {
            rushingAir=DrivingLoop(campaign.roadWind);
            reverseWhine=DrivingLoop(campaign.reverseGear);
        }
        rb = GetComponent<Rigidbody>();
        chassis = GetComponent<BoxCollider>();

        vehicle = GetComponent<RCCP_CarController>();
        if (vehicle) gameObject.AddComponent<CarDynamics>();
        if (vehicle) vehicle.canControl = false;

        if (carCamera != null)
        {
            carCamera.SetActive(false);
        }

        if (music != null)
        {
            music.Stop();
        }

        if (engineSound != null)
        {
            engineSound.loop = false;
            engineSound.Stop();
        }
    }

    private void Start()
    {
        if (vehicle && !inCar)
        {
            RCCP.SetControl(vehicle, false);
            RCCP.SetEngine(vehicle, false);
        }
    }

    private void ReleaseControls()
    {
        RCCP.SetControl(vehicle, false);
        RCCP.SetEngine(vehicle, false);
        RCCP.DeRegisterPlayerVehicle();
    }

    public void BeginParking()
    {
        ReleaseControls();
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!inCar || stoppedByPolice || Time.timeScale <= 0f) return;
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.cKey.wasPressedThisFrame) SwitchView();
        if (!keyboard.eKey.isPressed) waitForERelease = false;
        if (!waitForERelease && keyboard.eKey.wasPressedThisFrame) ExitCar();
    }

    public void EnterCar(GameObject newPlayer)
    {
        if (inCar || !vehicle || !newPlayer || lastExitFrame == Time.frameCount)
            return;

        player = newPlayer;
        playerMovement = player.GetComponent<Movement>();
        playerRb = player.GetComponent<Rigidbody>();
        playerRenderers = Array.FindAll(player.GetComponentsInChildren<Renderer>(true), r => r.enabled);
        playerColliders = Array.FindAll(player.GetComponentsInChildren<Collider>(true), c => c.enabled);

        inCar = true;
        waitForERelease = true;
        RCCP.RegisterPlayerVehicle(vehicle, true, true);
        if (playerMovement) playerMovement.SetInCar(true);
        if (playerRb)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
            playerRb.isKinematic = true;
        }
        foreach (var r in playerRenderers) if (r) r.enabled = false;
        foreach (var c in playerColliders) if (c) c.enabled = false;
        player.transform.SetPositionAndRotation(transform.position, transform.rotation);

        if (carCamera)
        {
            carCamera.SetActive(true);
            if (!cockpit) SwitchView();
        }
        if(engineSound && engineSound.clip)
        {
            engineSound.pitch=.92f;
            engineSound.time=0;
            engineSound.Play();
            engineSound.SetScheduledEndTime(AudioSettings.dspTime+1.35);
        }
    }

    private bool ExitPosition(out Vector3 feet)
    {
        float width = Mathf.Abs(transform.lossyScale.x) * chassis.size.x * .5f;
        foreach (float side in new[] { 1f, -1f })
        {
            Vector3 across = transform.right * side;
            Vector3 origin = chassis.bounds.center + across * (width + .72f);
            if (!Physics.Raycast(origin, Vector3.down, out var road, 3f, ~0,
                QueryTriggerInteraction.Ignore) || road.normal.y < .8f || road.rigidbody) continue;
            feet = road.point + Vector3.up * .05f;
            if (!Physics.CheckCapsule(feet + Vector3.up * .5f, feet + Vector3.up * 1.5f,
                .49f, ~0, QueryTriggerInteraction.Ignore)) return true;
        }
        feet = default;
        return false;
    }

    public void ExitCar()
    {
        if (!inCar || stoppedByPolice || !player || !ExitPosition(out var feet)) return;
        // Movement can see the same E press later in this frame.
        lastExitFrame = Time.frameCount;
        inCar = false;
        ReleaseControls();
        if (cockpit) SwitchView();
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        player.transform.SetPositionAndRotation(feet, Quaternion.Euler(0, transform.eulerAngles.y, 0));
        foreach (var r in playerRenderers) if (r) r.enabled = true;
        foreach (var c in playerColliders) if (c) c.enabled = true;
        if (playerRb)
        {
            playerRb.isKinematic = false;
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
        }
        if (playerMovement) playerMovement.SetInCar(false);
        if (carCamera) carCamera.SetActive(false);
        if (music) music.Stop();
        if (engineSound) engineSound.Stop();

        player = null;
        playerMovement = null;
        playerRb = null;

        playerRenderers = null;
        playerColliders = null;
    }

    public void breakroadrules()
    {
        onbreakrules?.Invoke();
    }
}