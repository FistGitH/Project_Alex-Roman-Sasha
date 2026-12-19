using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FinishCarMission : MonoBehaviour
{
    static readonly float[] crossings={55.6f,257.7f,385.6f,590.6f,750.6f};
    [SerializeField] private Car car;
    [SerializeField] private traficlight[] signals;
    [SerializeField] private Canvas hud;
    private TMP_Text objective;
    [SerializeField] private Material carPaint;
    [SerializeField] private AudioClip siren;
    [SerializeField] private GameObject CarForAnim, CurrentCamera, AnimationCamera;
    [SerializeField] private Transform ParkingPoint;
    [SerializeField] private float driveTime = 4f;
    [SerializeField] private AnimationCurve movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private string destination = "Office_Scene";

    private enum Stage { OnFoot, Driving, Parking, Arrest }
    private Stage stage;
    private int nextSignal;
    private Vector3 lastBumper;
    private int shownDistance = -1;
    private float overLimit, acrossLine;
    public int Corner => corner;
    public int SignalIndex => nextSignal;
    public traficlight[] Signals => signals;
    public bool Driving => stage==Stage.Driving;
    public Vector3[] Turns => turns;
    public string Warning { get; private set; }
    float warnUntil;
    bool cautioned;
    private void Warn(string message)
    {
        Warning=message;
        warnUntil=Time.time+3;
    }
    private string offence = "Red light violation";
    private int corner;
    private readonly Vector3[] turns = {
        new(52,5,0), new(52,5,64), new(261,5,64), new(261,5,0)
    };
    private readonly string[] actions = {"Turn left", "Turn right", "Turn right", "Turn left"};

    private void Violation(string reason,traficlight signal)
    {
        if(stage==Stage.Arrest)return;
        offence=reason;
        stage=Stage.Arrest;
        car.StopForPolice();
        StartCoroutine(Arrest(signal));
    }
    private void Start()
    {
        new GameObject("Avenue traffic").AddComponent<AvenueTraffic>().Build(signals);
        gameObject.AddComponent<RouteDisplay>().Setup(this,car);
    }


    private void Awake()
    {
        CarForAnim.SetActive(false);
        AnimationCamera.SetActive(false);
        objective = HorrorUI.Objective(hud, "Drive objective");
        ShowBoarding();
    }

    private void ShowBoarding()
    {
        objective.text = "Reach your car\n<size=75%>Press [E] beside the car to get in.</size>";
    }

    private void FixedUpdate()
    {
        if (stage == Stage.Arrest || stage == Stage.Parking) return;
        if (!car.HasDriver)
        {
            if (stage == Stage.Driving) ShowBoarding();
            stage = Stage.OnFoot;
            return;
        }

        Vector3 bumper = car.FrontBumper;
        if (stage == Stage.OnFoot)
        {
            lastBumper = bumper;
            stage = Stage.Driving;
            shownDistance = -1;
        }

        Vector3 position=car.transform.position;
        if(Time.time>=warnUntil)Warning=null;
        if(corner<turns.Length && Vector3.Distance(position,turns[corner])<10f)
        {
            // Keep the current instruction up until the driver actually turns.
            Vector3 exit=corner==0?Vector3.forward:corner==2?Vector3.back:Vector3.right;
            if(Vector3.Dot(car.transform.forward,exit)>.82f){corner++;shownDistance=-1;}
        }
        // Infer progress if a driver has taken the wide outside of a corner.
        if(nextSignal>=1 && position.z>15 && corner<1)corner=1;
        if(nextSignal>=1 && position.z>55 && position.x>73 && corner<2)corner=2;
        if(nextSignal>=2 && position.x>249 && position.z<47 && corner<3)corner=3;
        if(nextSignal>=2 && position.x>273 && position.z<7)corner=4;
        overLimit=car.SpeedKmh>80.5f?overLimit+Time.fixedDeltaTime:0;
        var active=signals[Mathf.Min(nextSignal,signals.Length-1)];
        bool junction=false;
        foreach(float x in crossings)
            if(Mathf.Abs(position.x-x)<9)junction=true;
        bool wrongLane=(!junction && position.z < -3.9f && position.z>-11f) ||
            (position.z>7 && position.z<56 && ((position.x>56.35f && position.x<64) || (position.x>249 && position.x<256.95f))) ||
            (position.x>64 && position.x<249 && position.z>52 && position.z<59.25f);
        acrossLine=wrongLane && car.SpeedKmh>3?acrossLine+Time.fixedDeltaTime:0;
        if(overLimit>.12f)Warn("Slow down   /   80 km/h");
        if(acrossLine>.15f)Warn("Return to your lane");
        if(overLimit>2.65f || acrossLine>2.4f)
        {
            if(cautioned){Violation(overLimit>2?"Speeding":"Solid line violation",active);return;}
            cautioned=true;
            Warn("First warning   /   Return to your lane and slow down");
            overLimit=acrossLine=0;
        }
        if(corner<4 && position.x>70 && position.z<7 && position.x<245)
            Warn("Missed turn   /   Go back to the first junction");
        foreach (var signal in signals)
        {
            if (!signal.Crossed(lastBumper, bumper)) continue;
            if (signal.RequiresStop)
            {
                stage = Stage.Arrest;
                car.StopForPolice();
                StartCoroutine(Arrest(signal));
                return;
            }
            if (nextSignal < signals.Length && signal == signals[nextSignal])
            {
                nextSignal++;
                shownDistance = -1;
            }
        }
        lastBumper = bumper;

        bool parking = nextSignal == signals.Length;
        Vector3 target = parking ? transform.position : signals[nextSignal].StopLine;
        string direction="Continue straight";
        if(corner<4 && nextSignal>0 && (corner!=2 || nextSignal>=2))
        {
            target=turns[corner];
            direction=actions[corner];
        }
        int meters = Mathf.RoundToInt(Vector3.Distance(bumper, target) / 5f) * 5;
        if (meters == shownDistance) return;
        shownDistance = meters;
        objective.text = parking
            ? $"Park at work\n<size=75%>Enter the marked parking area  /  {meters} m</size>"
            : $"Drive to work  /  {nextSignal}/{signals.Length}\n<size=75%>{direction}   {meters} m   /   80 km/h    [C] View</size>";
    }

    private IEnumerator Arrest(traficlight signal)
    {
        objective.text = offence + "\n<size=75%>Pull over for the patrol.</size>";
        Vector3 point=car.transform.position;
        bool vertical=point.z>8 && point.z<53;
        bool upper=point.z>=53;
        Vector3 axis=vertical?Vector3.forward:Vector3.right;
        float lane=vertical?(point.x<155?55.6f:257.7f):upper?60:-3;
        Vector3 cross=vertical?Vector3.right:Vector3.forward;
        float along=Vector3.Dot(point,axis);
        float lo=vertical?1:upper?52:-100;
        float hi=vertical?63:upper?261:779;
        float sign=Vector3.Dot(car.transform.forward,axis)>=0?1:-1;
        if((sign>0?hi-along:along-lo)<18)sign=-sign;
        Vector3 forward=axis*sign;
        float side=Vector3.Dot(point,cross)>lane?-2.4f:2.4f;
        Vector3 stop=axis*along+cross*(lane+side)+Vector3.up*5.03f+forward*8;
        float distance=Mathf.Min(40,(sign>0?hi-along:along-lo)-9);
        var vehicle = Instantiate(CarForAnim, stop + forward * distance, Quaternion.identity);
        vehicle.name = "Police patrol";
        vehicle.SetActive(true);
        var patrol = vehicle.AddComponent<RidePatrol>();
        patrol.Equip(carPaint, siren);
        yield return patrol.PullUp(stop, forward);
        objective.text = "Under arrest\n<size=75%>The drive will restart.</size>";
        yield return new WaitForSeconds(2.5f);
        SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (stage != Stage.Driving || !car.HasDriver || nextSignal != signals.Length ||
            other.isTrigger || other.attachedRigidbody != car.GetComponent<Rigidbody>()) return;

        stage = Stage.Parking;
        StartCoroutine(Park());
    }

    private IEnumerator Park()
    {
        objective.text = "Parking at work";
        Vector3 start = car.transform.position;
        // The cinematic model is authored nose along -Z. RCCP uses +Z.
        Quaternion rotation = car.transform.rotation * Quaternion.Euler(0, 180, 0);
        CarForAnim.transform.SetPositionAndRotation(start, rotation);
        CarForAnim.SetActive(true);
        car.BeginParking();
        CurrentCamera.SetActive(false);
        AnimationCamera.SetActive(true);

        Vector3 end=ParkingPoint.position;
        Vector3 control1=start+Vector3.ProjectOnPlane(car.transform.forward,Vector3.up).normalized*4.5f;
        Vector3 control2=end-Vector3.forward*7;
        ParkingPoint.rotation=Quaternion.Euler(0,180,0);
        for (float timer = 0f; timer < driveTime; timer += Time.deltaTime)
        {
            float t = movementCurve.Evaluate(timer / driveTime);
            Vector3 a=Vector3.Lerp(start,control1,t);
            Vector3 b=Vector3.Lerp(control1,control2,t);
            Vector3 c=Vector3.Lerp(control2,end,t);
            Vector3 u=Vector3.Lerp(a,b,t),v=Vector3.Lerp(b,c,t);
            CarForAnim.transform.SetPositionAndRotation(Vector3.Lerp(u,v,t), Quaternion.LookRotation(u-v));
            yield return null;
        }
        CarForAnim.transform.SetPositionAndRotation(ParkingPoint.position, ParkingPoint.rotation);
        objective.text = "Arrived at work";
        yield return new WaitForSeconds(1.5f);
        SceneManager.LoadSceneAsync(destination);
    }
}
