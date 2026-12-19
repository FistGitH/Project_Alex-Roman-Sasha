using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static partial class HorrorUI
{
    public static readonly Color Signal = new Color32(119, 222, 216, 255);
    public static readonly Color Paper = new Color32(225, 238, 241, 255);
    public static readonly Color Alert = new Color32(255, 116, 95, 255);
    static Sprite frame;
    static GUIStyle box;

    // One nine-slice for both the canvas HUD and the ship's immediate-mode displays.
    static Sprite Frame
    {
        get
        {
            if (frame) return frame;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Instrument bezel", wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(63 - x, 63 - y));
                int bevel = Mathf.Min(x + y, 126 - x - y) - 9;
                Color ink = Color.Lerp(new Color32(7, 13, 19, 232), new Color32(18, 31, 39, 239), y / 63f);
                if (edge == 0 || bevel == 0) ink = new Color32(100, 147, 155, 176);
                if (x < 3 && y > 16 && y < 57 || y == 63 && x > 4 && x < 17) ink = Signal;
                if (x > 53 && x < 61 && y > 3 && y < 6) ink = new Color32(132, 181, 184, 145);
                texture.SetPixel(x, y, bevel < 0 ? Color.clear : ink);
            }
            texture.Apply(false, true);
            frame = Sprite.Create(texture, new Rect(0,0,size,size), Vector2.one * .5f, 100, 0,
                SpriteMeshType.FullRect, new Vector4(18,18,18,18));
            frame.hideFlags = HideFlags.HideAndDontSave;
            box = null;
            return frame;
        }
    }

    public static void DrawFrame(Rect rect)
    {
        var sprite = Frame;
        if (box == null)
        {
            box = new GUIStyle { border = new RectOffset(18,18,18,18) };
            box.normal.background = sprite.texture;
        }
        GUI.Box(rect, GUIContent.none, box);
    }

    public static Image Panel(RectTransform rect)
    {
        if (!rect.TryGetComponent(out Image image))
        {
            image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
        }
        image.sprite = Frame;
        image.type = Image.Type.Sliced;
        image.color = Color.white;
        return image;
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 offset, Vector2 size)
    {
        rect.localScale = Vector3.one;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
    }

    static void Label(TMP_Text label, float max, TextAlignmentOptions alignment)
    {
        var rect = label.rectTransform;
        rect.localScale = Vector3.one;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(18, 6);
        rect.offsetMax = new Vector2(-16, -6);
        label.raycastTarget = false;
        label.color = Paper;
        label.fontStyle = FontStyles.Normal;
        label.enableAutoSizing = true;
        label.fontSizeMin = 13;
        label.fontSizeMax = max;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.Normal;
    }

    public static TMP_Text Objective(Canvas canvas, string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(canvas.transform, false);
        Place(rect, new Vector2(0,1), new Vector2(20,-20), new Vector2(506,78));
        Panel(rect);
        var text = new GameObject("Readout", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        text.transform.SetParent(rect, false);
        Label(text, 21, TextAlignmentOptions.MidlineLeft);
        return text;
    }

    public static void Prepare(Canvas canvas, bool lobby)
    {
        if (canvas.renderMode == RenderMode.WorldSpace || !canvas.isRootCanvas) return;
        if (!canvas.TryGetComponent(out CanvasScaler scaler)) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = lobby ? new Vector2(1920,1080) : new Vector2(1280,720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        if (lobby)
        {
            foreach (var label in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                label.color = Paper;
                label.enableAutoSizing = true;
                label.fontSizeMax = Mathf.Clamp(label.fontSize, 21, 46);
                label.fontSizeMin = 14;
            }
            foreach (var button in canvas.GetComponentsInChildren<Button>(true))
            {
                if (button.targetGraphic is Image bg) Panel(bg.rectTransform);
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(.68f,1f,1f);
                colors.pressedColor = new Color(.5f,.8f,.86f);
                colors.selectedColor = colors.highlightedColor;
                button.colors = colors;
            }
            StyleLobby(canvas);
        }
        foreach (var slider in canvas.GetComponentsInChildren<Slider>(true))
        {
            if (slider.fillRect && slider.fillRect.TryGetComponent(out Image fill)) fill.color = Signal;
            if (slider.name == "OpenSlider")
                Place((RectTransform)slider.transform, new Vector2(.5f,0), new Vector2(0,84), new Vector2(350,8));
            if (slider.name == "StaminaSlider" || slider.name == "Stamina")
                Place((RectTransform)slider.transform, Vector2.zero, new Vector2(24,30), new Vector2(196,9));
        }
        foreach (var rect in canvas.GetComponentsInChildren<RectTransform>(true))
        {
            if (rect.name == "InteractionPanelProgress")
            {
                Place(rect, new Vector2(.5f,0), new Vector2(0,78), new Vector2(350,16));
                if (rect.TryGetComponent(out Image backdrop)) backdrop.color = Color.clear;
                var progress = rect.GetComponentInChildren<Slider>(true);
                if (progress) Place((RectTransform)progress.transform, Vector2.one * .5f, Vector2.zero, new Vector2(338,9));
            }
            if (rect.name != "InteractionPanel" && rect.name != "InteractionPanelForMission") continue;
            Prompt(rect);
        }
    }

    public static void Prompt(RectTransform rect)
    {
        Place(rect, new Vector2(.5f,0), new Vector2(0,98), new Vector2(510,54));
        Panel(rect);
        var label = rect.GetComponentInChildren<TMP_Text>(true);
        if (label) Label(label, 19, TextAlignmentOptions.Center);
    }
}
