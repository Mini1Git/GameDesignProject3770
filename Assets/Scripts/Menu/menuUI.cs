using UnityEngine;
using UnityEngine.UI;
using TMPro;

// small helpers for building menu UI from code (used by the pause menu, main menu and save slot menu)
public static class menuUI
{
    public static Color buttonColor = new Color(0.12f, 0.12f, 0.14f, 0.9f);

    // make a rect fill its whole parent
    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // full screen tinted panel. it also blocks clicks on anything behind it
    public static GameObject MakePanel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>());
        go.GetComponent<Image>().color = color;
        return go;
    }

    // centred column that stacks its children top to bottom
    public static Transform MakeColumn(Transform parent, string name, float width, float height)
    {
        GameObject column = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
        column.transform.SetParent(parent, false);
        RectTransform colRT = column.GetComponent<RectTransform>();
        colRT.anchorMin = colRT.anchorMax = new Vector2(0.5f, 0.5f);
        colRT.sizeDelta = new Vector2(width, height);
        VerticalLayoutGroup layout = column.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 24;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return column.transform;
    }

    public static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    // title text inside a column
    public static TextMeshProUGUI MakeTitle(Transform column, string text, float size = 72)
    {
        TextMeshProUGUI title = MakeText(column, "Title", text, size);
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = size * 1.5f;
        return title;
    }

    public static Button MakeButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction onClick, float height = 80, float fontSize = 40)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        go.GetComponent<LayoutElement>().preferredHeight = height;
        go.GetComponent<Image>().color = Color.white; // tint comes from the button's color block

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = buttonColor;
        colors.selectedColor = colors.normalColor;
        colors.highlightedColor = new Color(0.32f, 0.32f, 0.36f, 0.95f);
        colors.pressedColor = new Color(0.06f, 0.06f, 0.07f, 1f);
        colors.disabledColor = new Color(0.12f, 0.12f, 0.14f, 0.5f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        if (onClick != null) button.onClick.AddListener(onClick);

        TextMeshProUGUI tmp = MakeText(go.transform, "Text (TMP)", label, fontSize);
        Stretch(tmp.rectTransform);
        return button;
    }

    // plain 0 to 1 slider
    public static Slider MakeSlider(Transform parent, string name, float value, UnityEngine.Events.UnityAction<float> onChange)
    {
        GameObject go = DefaultControls.CreateSlider(new DefaultControls.Resources());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = 30;
        go.transform.Find("Background").GetComponent<Image>().color = buttonColor;
        go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = new Color(0.6f, 0.6f, 0.65f);

        Slider slider = go.GetComponent<Slider>();
        slider.value = value;
        slider.onValueChanged.AddListener(onChange);
        return slider;
    }

    // a canvas that draws over everything else
    public static Canvas MakeCanvas(Transform parent, string name, int sortingOrder)
    {
        GameObject canvasGO = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(parent, false);
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true; // in case it ends up inside another canvas
        canvas.sortingOrder = sortingOrder;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }
}
