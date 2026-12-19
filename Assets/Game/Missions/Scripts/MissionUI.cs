using TMPro;
using UnityEngine;

public class MissionUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text completedText;

    [Header("Animation")]
    [SerializeField] private RectTransform uiObject;

    private TMP_Text readout;

    private void OnEnable()
    {
        if (!readout)
        {
            readout = HorrorUI.Objective(GetComponentInParent<Canvas>(), "Current objective");
            if (!uiObject.TryGetComponent(out CanvasGroup original))
                original = uiObject.gameObject.AddComponent<CanvasGroup>();
            original.alpha = 0;
            original.blocksRaycasts = false;
        }
        readout.transform.parent.gameObject.SetActive(true);
        var manager = MissionManager.Instance;
        if (!manager) return;
        manager.OnMissionChanged += UpdateMission;
        manager.OnProgressChanged += UpdateProgress;
        manager.OnMissionCompleted += MissionCompleted;
        if (manager.HasMission()) UpdateMission(manager.GetCurrentMission());
    }

    private void OnDisable()
    {
        if (readout) readout.transform.parent.gameObject.SetActive(false);
        var manager = MissionManager.Instance;
        if (!manager) return;
        manager.OnMissionChanged -= UpdateMission;
        manager.OnProgressChanged -= UpdateProgress;
        manager.OnMissionCompleted -= MissionCompleted;
    }

    private void UpdateMission(MissionData mission)
    {
        if (!mission) return;
        titleText.text = mission.title;
        descriptionText.text = mission.description;
        UpdateProgress(MissionManager.Instance.GetCurrentAmount(), mission.requiredAmount);
    }

    private void UpdateProgress(int current, int required)
    {
        string count = required > 1 ? $"    {current} / {required}" : "";
        if (progressText) progressText.text = count;
        readout.text = $"<color=#77DED8>{titleText.text}{count}</color>\n<size=80%>{descriptionText.text}</size>";
    }

    private void MissionCompleted(MissionData mission)
    {
        if (completedText) completedText.text = mission.title;
        readout.text = mission.title + "    /    Complete";
    }
}
