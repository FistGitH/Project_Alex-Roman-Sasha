using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;

public class LampOnOff : MonoBehaviour
{
    [SerializeField] private GameObject lightObject;

    [SerializeField] private GameObject interactionPanel;
    [SerializeField] private TextMeshProUGUI interactionText;

    [SerializeField] private AudioSource audioSource;

    [SerializeField] private MissionData switchMission;
    [SerializeField] private bool startOn;
    private bool hasBeenUsed;

    private bool playerNear = false;

    private void Awake()
    {
        lightObject.SetActive(startOn);
        interactionPanel.SetActive(false);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (playerNear && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            var lens=GetComponent<Collider>();
            var viewer=Camera.main;
            FieldHands.Reach(viewer ? lens.ClosestPoint(viewer.transform.position) : lens.bounds.center,pointFinger:true);
            lightObject.SetActive(!lightObject.activeSelf);

            hasBeenUsed = true;
            if (audioSource != null) audioSource.Play();
        }

        // A switch used earlier in the morning still counts when its objective comes up.
        if (hasBeenUsed && switchMission != null && MissionManager.Instance != null &&
            MissionManager.Instance.GetCurrentMission() == switchMission)
        {
            hasBeenUsed = false;
            MissionManager.Instance.AddProgress(switchMission.targetID);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNear = true;

            interactionPanel.SetActive(true);
            interactionText.text = "Press [E] to turn the lamp on/off";
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNear = false;
            interactionPanel.SetActive(false);
        }
    }
}