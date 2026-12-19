using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


public class inventory : MonoBehaviour
{
    [SerializeField] private InputActionReference drop;
    [SerializeField] private int invsize = 6;
    public item[] inv;
    public List<InputActionReference> nums;
    public List<Image> slotpics;
    public List<TextMeshProUGUI> amounts;
    [SerializeField] private GameObject player;
    [SerializeField] private Vector3 dispos;
    public System.Action<item> dropHandler;
    public void RefreshSlots() { showumages(); showamounts(); }
    public int cci;
    public item SelectedItem => inv != null && cci >= 0 && cci < inv.Length ? inv[cci] : null;

    private void Awake()
    {
        inv = new item[Mathf.Max(1, invsize)];
        cci = Mathf.Clamp(cci, 0, inv.Length - 1);
    }

    private Image[] frames;
    private int previousSlot = -1;

    private void Start()
    {
        if (!player || !player.scene.IsValid())
        {
            var owner = FindFirstObjectByType<Movement>();
            if (owner) player = owner.gameObject;
        }
        if (!(transform is RectTransform panel) || slotpics.Count == 0) return;
        if (!panel.GetComponentInParent<Canvas>() || !panel.parent.GetComponent<Canvas>())
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas) panel.SetParent(canvas.transform, false);
        }
        panel.localRotation = Quaternion.identity;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, 0);
        panel.localScale = Vector3.one;
        panel.anchoredPosition3D = new Vector3(0, 18, 0);
        panel.sizeDelta = new Vector2(inv.Length * 60, 56);
        frames = new Image[Mathf.Min(slotpics.Count, inv.Length)];
        for (int i = 0; i < frames.Length; i++)
        {
            var icon = slotpics[i];
            if (!icon) continue;
            var background = new GameObject("Slot " + (i + 1), typeof(RectTransform)).GetComponent<RectTransform>();
            background.SetParent(panel, false);
            background.SetAsFirstSibling();
            background.sizeDelta = Vector2.one * 54;
            background.anchoredPosition = new Vector2((i - (frames.Length - 1) * .5f) * 60, 0);
            frames[i] = HorrorUI.Panel(background);
            var view = icon.rectTransform;
            view.anchorMin = view.anchorMax = view.pivot = Vector2.one * .5f;
            view.localScale = Vector3.one;
            view.sizeDelta = Vector2.one * 42;
            view.anchoredPosition3D = background.anchoredPosition;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            if (i >= amounts.Count || !amounts[i]) continue;
            var label = amounts[i];
            label.margin = Vector4.zero;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.localScale = Vector3.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.fontSize = 15;
            label.alignment = TextAlignmentOptions.BottomRight;
            label.color = HorrorUI.Paper;
        }
        RefreshSlots();
    }

    private void LateUpdate()
    {
        if (frames == null || previousSlot == cci) return;
        previousSlot = cci;
        for (int i = 0; i < frames.Length; i++)
            if (frames[i]) frames[i].color = i == cci ? Color.white : new Color(.54f, .62f, .72f, .76f);
    }

    private void Update()
    {
        if(Time.timeScale<=0)return;
        chooseindex();
        if (!SelectedItem || Time.timeScale <= 0) return;
        bool pressed = Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
        if (dropHandler != null)
        {
            if (pressed) dropHandler(SelectedItem);
            return;
        }
        if (pressed || (drop && drop.action.WasPressedThisFrame())) DropOnFloor();
    }

    private void DropOnFloor()
    {
        if (!player || !player.scene.IsValid()) return;
        var origin = player.transform.position + Vector3.up;
        var forward = player.transform.forward;
        if (Physics.SphereCast(origin, .25f, forward, out _, 1.15f, ~0, QueryTriggerInteraction.Ignore)) return;
        if (!Physics.Raycast(origin + forward * 1.15f, Vector3.down, out var hit, 1.65f, ~0,
                QueryTriggerInteraction.Ignore) || hit.normal.y < .8f || hit.collider.GetComponentInParent<item>()) return;
        var selected = SelectedItem;
        var box = selected.GetComponent<Collider>();
        Vector3 half = selected.mr ? selected.mr.bounds.extents : Vector3.one * .15f;
        Vector3 center = hit.point + Vector3.up * (half.y + .025f);
        if (Physics.CheckBox(center, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return;
        it_remove(selected);
        selected.transform.position += center - (selected.mr ? selected.mr.bounds.center : selected.transform.position);
        selected.RestorePhysics();
        if (box) box.enabled = true;
        FindFirstObjectByType<GoInRocket>()?.Snapshot();
        FieldHands.Reach(center);
    }

    public void it_add(item i) => TryAdd(i);

    public bool TryAdd(item incoming)
    {
        if (!incoming || !incoming.data || incoming.amount <= 0) return false;
        int slot = ininv(incoming);
        if (slot >= 0)
        {
            if (inv[slot] == incoming) return false;
            inv[slot].amount += incoming.amount;
            Destroy(incoming.gameObject);
        }
        else
        {
            slot = System.Array.FindIndex(inv, current => !current);
            if (slot < 0) return false;
            inv[slot] = incoming;
            incoming.invslot = slot;
        }
        RefreshSlots();
        return true;
    }

    public void it_remove(item i)
    {
        int slot = System.Array.IndexOf(inv, i);
        if (slot < 0 || !i) return;
        i.invslot = 10;
        if (i.mr) i.mr.enabled = true;
        i.interact = true;
        if (player) i.transform.position = player.transform.position + dispos;
        inv[slot] = null;
        RefreshSlots();
    }

    public void it_remove(item i, int count)
    {
        if (!i || count <= 0 || System.Array.IndexOf(inv, i) < 0) return;
        i.amount = Mathf.Max(0, i.amount - count);
        if (i.amount == 0)
        {
            it_remove(i);
            i.gameObject.SetActive(false);
            Destroy(i.gameObject);
        }
        else showamounts();
    }

    public int ininv(item it)
    {
        for(int i =0; i<inv.Length; i++)
        {
            if(inv[i] != null && it.data == inv[i].data)
            {
                return i;
            }
        }
        return -1;
    }
    public int ininv(itemdata it)
    {
        for(int i =0; i<inv.Length; i++)
        {
            if(inv[i] != null && it == inv[i].data)
            {
                return i;
            }
        }
        return -1;
    }

    private void showumages()
    {
        for(int i = 0; i < inv.Length; i++)
        {
            if (i >= slotpics.Count) break;
            if (slotpics[i]) slotpics[i].color = inv[i] && inv[i].data.pic ? Color.white : Color.clear;
            if (inv[i] != null && slotpics[i] != null)
            {
                slotpics[i].sprite = inv[i].data.pic;
            }
            if (inv[i] == null && slotpics[i] != null)
            {
                slotpics[i].sprite = null;
            }
        }
    }

    private void showamounts()
    {
        for(int i = 0;i < inv.Length; i++)
        {
            if (i >= amounts.Count) break;
            if(inv[i] != null && amounts[i] != null)
            {
                if (inv[i].amount == 1)
                {
                    amounts[i].text = " ";
                }
                else if(inv[i].amount == 0)
                {
                    inv[i] = null;
                }
                else
                {
                    amounts[i].text = inv[i].amount.ToString();
                }
            }
            if (inv[i] == null && amounts[i] != null)
            {
                amounts[i].text = " ";
            }
        }
    } 

    private void chooseindex()
    {
        for(int i = 0; i < nums.Count && i < inv.Length; i++)
        {
            if ((nums[i] && nums[i].action.IsPressed()) || (Keyboard.current != null && Keyboard.current[Key.Digit1 + i].wasPressedThisFrame))
            {
                cci = i;
            }
        }
    }

}
