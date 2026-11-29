using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FinishCarMission : MonoBehaviour
{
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
    [SerializeField] private string destination = "Pier_Scene";

    private enum Stage { OnFoot, Driving, Parking, Arrest }
    private Stage stage;
    private int nextSignal;
    private Vector3 lastBumper;
    private int shownDistance = -1;

    private void Awake()
    {
        CarForAnim.SetActive(false);
        AnimationCamera.SetActive(false);
        var label = new GameObject("Drive objective", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(hud.transform, false);
        objective = label.GetComponent<TextMeshProUGUI>();
        objective.rectTransform.anchorMin = objective.rectTransform.anchorMax = new Vector2(0,1);
        objective.rectTransform.pivot = new Vector2(0,1);
        objective.rectTransform.anchoredPosition = new Vector2(24,-18);
        objective.rectTransform.sizeDelta = new Vector2(425,85);
        objective.fontSize = 24;
        objective.fontStyle = FontStyles.Bold;
        objective.raycastTarget = false;
        objective.outlineWidth = .18f;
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
        int meters = Mathf.RoundToInt(Vector3.Distance(bumper, target) / 5f) * 5;
        if (meters == shownDistance) return;
        shownDistance = meters;
        objective.text = parking
            ? $"Park at work\n<size=75%>Enter the marked parking area  ·  {meters} m</size>"
            : $"Drive to work  ·  {nextSignal}/{signals.Length}\n<size=75%>Next traffic light  ·  {meters} m</size>";
    }

    private IEnumerator Arrest(traficlight signal)
    {
        objective.text = "Red light violation\n<size=75%>Pull over for the patrol.</size>";
        Vector3 forward = signal.transform.forward;
        Vector3 across = signal.transform.right;
        Vector3 roadCenter = signal.StopLine;
        float side = Vector3.Dot(car.transform.position - roadCenter, across) > 0f ? -1f : 1f;
        // Bring the oncoming patrol down the opposite lane and stop in front of the driver.
        Vector3 stop = car.transform.position + forward * 10f;
        stop += across * (Vector3.Dot(roadCenter - stop, across) + side * 3f);
        var vehicle = Instantiate(CarForAnim, stop + forward * 38f, Quaternion.identity);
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
        Quaternion rotation = car.transform.rotation;
        CarForAnim.transform.SetPositionAndRotation(start, rotation);
        CarForAnim.SetActive(true);
        car.gameObject.SetActive(false);
        CurrentCamera.SetActive(false);
        AnimationCamera.SetActive(true);

        for (float timer = 0f; timer < driveTime; timer += Time.deltaTime)
        {
            float t = movementCurve.Evaluate(timer / driveTime);
            CarForAnim.transform.SetPositionAndRotation(Vector3.Lerp(start, ParkingPoint.position, t),
                Quaternion.Slerp(rotation, ParkingPoint.rotation, t));
            yield return null;
        }
        CarForAnim.transform.SetPositionAndRotation(ParkingPoint.position, ParkingPoint.rotation);
        objective.text = "Arrived at work";
        yield return new WaitForSeconds(1.5f);
        SceneManager.LoadSceneAsync(destination);
    }
}
