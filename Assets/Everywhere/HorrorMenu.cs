using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static partial class HorrorUI
{
    static TMP_FontAsset heading;
    static Texture2D gradient;

    static TMP_Text Caption(Transform parent, string value, float size, Color ink)
    {
        var label = new GameObject("Caption", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        label.transform.SetParent(parent, false);
        label.text = value;
        label.color = ink;
        label.fontSize = size;
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        return label;
    }

    static void StyleLobby(Canvas canvas)
    {
        var menu = canvas.GetComponent<CanvasManager>();
        if (!menu) return;
        var root = menu.EveryButton.transform;
        var curtain = new GameObject("Shadow", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        curtain.transform.SetParent(root, false);
        curtain.transform.SetAsFirstSibling();
        curtain.rectTransform.anchorMin = Vector2.zero;
        curtain.rectTransform.anchorMax = Vector2.one;
        curtain.rectTransform.offsetMin = curtain.rectTransform.offsetMax = Vector2.zero;
        curtain.raycastTarget = false;
        if (!gradient)
        {
            gradient = new Texture2D(128,1, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < 128; i++)
                gradient.SetPixel(i, 0, new Color(.009f, .027f, .044f, 1f - .94f * Mathf.SmoothStep(0,1,(i - 21f)/72)));
            gradient.Apply(false, true);
        }
        curtain.texture = gradient;
        var left = new Vector2(0, .5f);
        var header = (RectTransform)root.Find("GameInfo_Panel");
        Place(header, left, new Vector2(135, 208), new Vector2(750,270));
        if (header.TryGetComponent(out Image matte)) matte.enabled = false;
        var title = header.Find("NameOfgame").GetComponent<TMP_Text>();
        if (title.text=="Name" || string.IsNullOrWhiteSpace(title.text)) title.text=Application.productName;
        if (!heading)
        {
            var art = Resources.Load<CampaignArt>("CampaignArt");
            if (art && art.displayFont) heading = TMP_FontAsset.CreateFontAsset(art.displayFont);
        }
        if (heading) title.font = heading;
        title.fontStyle = FontStyles.Normal;
        title.enableAutoSizing = true;
        title.fontSizeMin = 28;
        title.fontSizeMax = 72;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.characterSpacing = 3;
        title.alignment = TextAlignmentOptions.MidlineLeft;
        Place(title.rectTransform, left, new Vector2(-4, 38), new Vector2(760,116));
        var index = Caption(header, "01     /     LAND           02     /     OCEAN           03     /     ORBIT", 18, Signal);
        index.characterSpacing = 3;
        Place(index.rectTransform, left, new Vector2(0,125), new Vector2(750,36));
        var lore = header.Find("Description").GetComponent<TMP_Text>();
        Place(lore.rectTransform, left, new Vector2(0,-86), new Vector2(585,118));
        lore.margin = Vector4.zero;
        lore.fontSizeMax = 25;
        lore.lineSpacing = 10;
        lore.color = new Color32(177,199,208,255);
        lore.alignment = TextAlignmentOptions.MidlineLeft;
        lore.textWrappingMode = TextWrappingModes.Normal;

        var rows = new[] { "Play_button", "Continue_button", "Settings_button" };
        for (int i = 0; i < rows.Length; i++)
        {
            var row = (RectTransform)root.Find(rows[i]);
            Place(row, left, new Vector2(135,-37 - i * 95), new Vector2(425,76));
            StyleRow(row);
            var ordinal = Caption(row,"0" + (i + 1), 18, Signal);
            Place(ordinal.rectTransform, left, new Vector2(30,0), new Vector2(46,45));
            var text = row.GetComponentInChildren<Button>(true).GetComponentInChildren<TMP_Text>(true);
            Label(text, 30, TextAlignmentOptions.MidlineLeft);
            text.rectTransform.offsetMin = new Vector2(94,8);
            text.characterSpacing = 2;
            var mark = Caption(row, "/", 24, Signal);
            Place(mark.rectTransform, left, new Vector2(380,0), new Vector2(34,40));
        }

        Checkpoint(root);
        var settings = menu.SettingsPanel.transform;
        if (settings.TryGetComponent(out Image shade)) shade.color = new Color(.01f,.025f,.04f,.78f);
        var deck = (RectTransform)settings.Find("Deco");
        if (deck.TryGetComponent(out Image fill)) fill.enabled = false;
        Place(deck, Vector2.one * .5f, Vector2.zero, new Vector2(1320,532));
        deck.Find("OtherSettings/ResolutionDropdown").SetParent(deck.Find("CameraSettings"), false);
        var sections = new[] {"AudioSettings", "CameraSettings", "OtherSettings"};
        for (int i = 0; i < sections.Length; i++)
        {
            var panel = (RectTransform)deck.Find(sections[i]);
            Place(panel, Vector2.one * .5f, new Vector2((i - 1) * 444, 0), new Vector2(412,530));
            Panel(panel);
            var caption = panel.Find(sections[i].Replace("Settings","name")).GetComponent<TMP_Text>();
            Place(caption.rectTransform, left, new Vector2(40,196), new Vector2(340,55));
            caption.color = Signal;
            caption.alignment = TextAlignmentOptions.MidlineLeft;
            caption.fontSizeMax = 33;
            foreach (var slider in panel.GetComponentsInChildren<Slider>(true))
            {
                float y = slider.name == "MouseSet" ? -12 : 86;
                Place((RectTransform)slider.transform, left, new Vector2(42,y), new Vector2(325,26));
                var label = slider.GetComponentInChildren<TMP_Text>(true);
                if (label)
                {
                    Place(label.rectTransform, left, new Vector2(0,38), new Vector2(325,42));
                    label.alignment = TextAlignmentOptions.MidlineLeft;
                    label.fontSizeMax = 24;
                }
            }
            foreach (var drop in panel.GetComponentsInChildren<TMP_Dropdown>(true))
            {
                float y = drop.name == "ResolutionDropdown" ? -3 : drop.name == "ChangeLanguage" ? -120 : 101;
                foreach (var option in drop.options)
                    if (option.text == "Hight") option.text = "High";
                drop.RefreshShownValue();
                Place((RectTransform)drop.transform, left, new Vector2(42,y), new Vector2(325,56));
                var bg = Panel((RectTransform)drop.transform);
                bg.raycastTarget = true;
                drop.captionText.fontSizeMax = 23;
                drop.captionText.color = Paper;
                if (drop.itemText) drop.itemText.color = new Color32(14,32,41,255);
                var arrow = drop.transform.Find("Arrow");
                if (arrow) arrow.GetComponent<Image>().color = Signal;
            }
        }
        var close = (RectTransform)settings.Find("Exit_Button");
        Place(close, Vector2.one, new Vector2(-48,-44), new Vector2(74,66));
        var cross = Caption(close, "X", 25, Signal);
        Label(cross, 25, TextAlignmentOptions.Center);
        var reset = (RectTransform)settings.Find("Reset_button");
        Place(reset, new Vector2(.5f,0), new Vector2(0,99), new Vector2(290,66));
        StyleRow(reset);
        Label(reset.GetComponentInChildren<TMP_Text>(true), 27, TextAlignmentOptions.Center);
        var name = settings.Find("Name").GetComponent<TMP_Text>();
        Place(name.rectTransform, new Vector2(.5f,1),new Vector2(0,-116), new Vector2(670,80));
        name.alignment = TextAlignmentOptions.Center;
        name.characterSpacing = 5;
    }

    static void StyleRow(RectTransform row)
    {
        if (row.TryGetComponent(out Image surround)) surround.enabled = false;
        var button = row.GetComponentInChildren<Button>(true);
        var rect = (RectTransform)button.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.localScale = Vector3.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var bg = Panel(rect);
        bg.raycastTarget = true;
        button.targetGraphic = bg;
    }
}
