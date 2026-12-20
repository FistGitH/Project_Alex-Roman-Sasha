using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class OpenDoor : MonoBehaviour
{
    private Animator animator;
    private DoorSceneLoader sceneExit;

    public bool IsOpen => animator != null && animator.GetBool("EnterTrigger");

    [Header("Door")]
    [SerializeField] private bool Needkey;
    [SerializeField] private bool Getkey;

    [SerializeField] private GameObject Locker;

    [SerializeField] private float HoldTime = 2f;

    [Header("UI")]
    [SerializeField] private Slider openSlider;
    [SerializeField] private CanvasGroup sliderCanvasGroup;

    [SerializeField] private GameObject interactionPanel;
    [SerializeField] private TMP_Text interactionText;

    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color successColor = Color.green;
    [SerializeField] private Color failColor = Color.red;

    [SerializeField] private float fadeSpeed = 3f;
    [SerializeField] private float resultTime = 0.3f;

    private Image sliderFill;

    private bool playerInside;
    private string landingMessage;

    public void MarkPrivateLanding(int floorsDown)
    {
        landingMessage = floorsDown == 1 ? "Private apartment. EXIT one floor down." :
            $"Private apartment. EXIT {floorsDown} floors down.";
    }

    private void ShowDoorPrompt()
    {
        if (!interactionText) return;
        if (landingMessage != null) interactionText.text = landingMessage;
        else if (sceneExit) interactionText.text = sceneExit.CanOpen ? "[E]  Leave for work" : sceneExit.LockedMessage;
        else interactionText.text = Needkey ? "Hold [E] to Unlock" : "Press [E] to Open";
    }
    private float gripDelay;
    private float leafSpeed;

    private void ReleaseHinge()
    {
        if(gripDelay>0 && animator)
        {
            animator.speed=leafSpeed;
            // Do not wait for the next exit time of the looping closed pose.
            int opening=Animator.StringToHash("Base Layer.Door_5Opening");
            if(playerInside && animator.isActiveAndEnabled && IsOpen && animator.HasState(0,opening))
                animator.Play(opening,0,0);
        }
        gripDelay=0;
    }

    private void OnDisable() => ReleaseHinge();
    private float holdTimer;
    private float resultTimer;
    private bool showingResult;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        sceneExit = GetComponent<DoorSceneLoader>();
        // Mission progress owns the street exit, including a resumed save.
        if (sceneExit && gameObject.scene.name == "TheLand_Scene") Needkey = false;

        if (openSlider != null)
        {
            sliderFill = openSlider.fillRect.GetComponent<Image>();
            openSlider.value = 0;
            openSlider.gameObject.SetActive(false);
        }

        if (sliderCanvasGroup != null)
        {
            sliderCanvasGroup.alpha = 0;
        }

        if (interactionPanel != null)
        {
            interactionPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if(gripDelay>0)
        {
            if(gripDelay<=Time.deltaTime)ReleaseHinge();
            else gripDelay-=Time.deltaTime;
        }
        if(playerInside && !IsOpen && landingMessage==null)FocusLine.Offer(transform);
        if (!playerInside || Time.timeScale == 0f || Keyboard.current == null)
            return;

        if (landingMessage != null || sceneExit)
        {
            if (!IsOpen) ShowDoorPrompt();
            if (landingMessage != null || !sceneExit.CanOpen) return;
        }

        // ==============================
        // ÄÂÅÐÜ ÁÅÇ ÊËÞ×À
        // ==============================
        if (!IsOpen && Keyboard.current.eKey.wasPressedThisFrame)
        {
            FieldHands.Pull(animator ? animator.transform : transform);
            if(!Needkey && animator && name.StartsWith("Door_5Prefab") && gameObject.scene.name=="TheLand_Scene")
            {
                leafSpeed=animator.speed;
                animator.speed=0;
                gripDelay=.285f;
            }
        }

        if (!Needkey)
        {
            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                if(!IsOpen)AcousticPath.Door(transform,true,false);
                animator.SetBool("EnterTrigger", true);

                Locker.SetActive(false);

                if (interactionText != null)
                    interactionText.text = "Opened";
            }

            return;
        }

        // ==============================
        // Àíèìàöèÿ ðåçóëüòàòà
        // ==============================
        if (showingResult)
        {
            resultTimer -= Time.deltaTime;

            if (resultTimer <= 0)
            {
                sliderCanvasGroup.alpha = Mathf.MoveTowards(
                    sliderCanvasGroup.alpha,
                    0,
                    fadeSpeed * Time.deltaTime);

                if (sliderCanvasGroup.alpha <= 0)
                {
                    showingResult = false;

                    openSlider.gameObject.SetActive(false);
                    openSlider.value = 0;
                    holdTimer = 0;

                    sliderFill.color = normalColor;

                    if (interactionText != null)
                        interactionText.text = "Hold [E] to Unlock";
                }
            }

            return;
        }

        // ==============================
        // Äâåðü ñ êëþ÷îì
        // ==============================
        if (Keyboard.current.eKey.isPressed)
        {
            openSlider.gameObject.SetActive(true);
            sliderCanvasGroup.alpha = 1;

            sliderFill.color = normalColor;

            holdTimer += Time.deltaTime;
            openSlider.value = holdTimer / HoldTime;

            if (holdTimer >= HoldTime)
            {
                showingResult = true;
                resultTimer = resultTime;

                if (Getkey)
                {
                    sliderFill.color = successColor;
                    if(!IsOpen)AcousticPath.Door(transform,true,false);
                    animator.SetBool("EnterTrigger", true);

                    Locker.SetActive(false);

                    if (interactionText != null)
                        interactionText.text = "Opened";
                }
                else
                {
                    sliderFill.color = failColor;

                    if (interactionText != null)
                        interactionText.text = "Door is Locked";

                    Debug.Log("Door is closed...");
                }
            }
        }
        else
        {
            holdTimer = 0;

            if (openSlider.gameObject.activeSelf)
            {
                openSlider.value = 0;
                openSlider.gameObject.SetActive(false);
                sliderCanvasGroup.alpha = 0;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInside = true;

        if (interactionPanel != null)
        {
            interactionPanel.SetActive(true);

            ShowDoorPrompt();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        ReleaseHinge();
        playerInside = false;
        holdTimer = 0;
        showingResult = false;

        if (!Needkey)
        {
            if(IsOpen)AcousticPath.Door(transform,false,false);
            animator.SetBool("EnterTrigger", false);
            Locker.SetActive(true);
        }

        if (openSlider != null)
        {
            openSlider.value = 0;
            openSlider.gameObject.SetActive(false);
        }

        if (sliderCanvasGroup != null)
        {
            sliderCanvasGroup.alpha = 0;
        }

        if (sliderFill != null)
        {
            sliderFill.color = normalColor;
        }

        if (interactionPanel != null)
        {
            interactionPanel.SetActive(false);
        }
    }

    public void GiveKey()
    {
        Getkey = true;
    }
}