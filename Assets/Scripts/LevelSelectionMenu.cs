using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal sealed class LevelSelectionMenu
{
    private static readonly Color PanelColor = new Color32(34, 28, 58, 255);
    private static readonly Color RowColor = new Color32(53, 45, 85, 255);
    private static readonly Color SelectedColor = new Color32(74, 57, 109, 255);
    private static readonly Color TextColor = new Color32(245, 237, 255, 255);
    private static readonly Color AccentColor = new Color32(108, 226, 204, 255);

    private readonly LevelLoader loader;
    private readonly GameObject root;
    private readonly Font font;
    private readonly List<Image> rows = new List<Image>();
    private readonly List<Text> markers = new List<Text>();

    public bool IsOpen => root.activeSelf;

    public LevelSelectionMenu(LevelLoader loader, LevelPool pool)
    {
        this.loader = loader;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        root = OverlayCanvas.Create("Level Selection", loader.gameObject.scene, 500);

        var backdrop = Rect("Dimmer", root.transform);
        Stretch(backdrop, Vector2.zero, Vector2.zero);
        AddImage(backdrop, new Color32(10, 7, 25, 143));

        float listHeight = Mathf.Clamp(pool.Count, 1, 5) * 93f - 12f;
        var card = Rect("Panel", backdrop);
        card.sizeDelta = new Vector2(710f, listHeight + 184f);
        AddImage(card, PanelColor);
        var outline = card.gameObject.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color32(126, 102, 160, 190);
        outline.effectDistance = new Vector2(2f, 2f);

        var title = Label("Level seç", card, 45, TextAnchor.MiddleLeft, TextColor);
        title.fontStyle = FontStyle.Bold;
        TopBox(title.rectTransform, 32f, 30f, 430f, 58f);
        var closeRect = Rect("Close", card);
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-32f, -33f);
        closeRect.sizeDelta = new Vector2(135f, 54f);
        var close = AddButton(closeRect, RowColor);
        close.onClick.AddListener(Close);
        Stretch(Label("Kapat", closeRect, 27, TextAnchor.MiddleCenter, TextColor).rectTransform,
            Vector2.zero, Vector2.zero);

        var viewport = Rect("Levels", card);
        viewport.anchorMin = new Vector2(0f, 0f);
        viewport.anchorMax = new Vector2(1f, 1f);
        viewport.offsetMin = new Vector2(32f, 32f);
        viewport.offsetMax = new Vector2(-32f, -120f);
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 55f;

        var list = Rect("Level List", viewport);
        list.anchorMin = new Vector2(0f, 1f);
        list.anchorMax = new Vector2(1f, 1f);
        list.pivot = new Vector2(0.5f, 1f);
        list.sizeDelta = new Vector2(0f, pool.Count * 93f - 12f);
        scroll.content = list;

        for (int i = 0; i < pool.Count; i++)
        {
            int index = i;
            var row = Rect(pool.GetLevel(i).name, list);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -i * 93f);
            row.sizeDelta = new Vector2(0f, 81f);
            var button = AddButton(row, RowColor);
            button.onClick.AddListener(() => Select(index));
            rows.Add((Image)button.targetGraphic);

            var name = Label(pool.GetLevel(i).name, row, 33, TextAnchor.MiddleLeft, TextColor);
            name.fontStyle = FontStyle.Bold;
            Stretch(name.rectTransform, new Vector2(23f, 0f), new Vector2(-129f, 0f));
            var marker = Label("Aktif", row, 25, TextAnchor.MiddleRight, AccentColor);
            Stretch(marker.rectTransform, new Vector2(0f, 0f), new Vector2(-22f, 0f));
            markers.Add(marker);
        }
        root.SetActive(false);
    }

    public void Open(int activeLevel)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].color = i == activeLevel ? SelectedColor : RowColor;
            markers[i].enabled = i == activeLevel;
        }
        root.SetActive(true);
    }

    public void Close() => root.SetActive(false);

    public void Dispose() => Object.Destroy(root);

    private void Select(int index)
    {
        if (index == loader.ActiveLevel || loader.LoadLevel(index))
            Close();
    }

    private Text Label(string text, Transform parent, int size, TextAnchor anchor, Color color)
    {
        var label = Rect(text, parent).gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.alignment = anchor;
        label.text = text;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    private static Button AddButton(RectTransform rect, Color color)
    {
        var image = AddImage(rect, color);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var states = button.colors;
        states.highlightedColor = new Color(0.90f, 0.94f, 1f);
        states.pressedColor = new Color(0.77f, 0.82f, 0.94f);
        button.colors = states;
        return button;
    }

    private static Image AddImage(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }

    private static void TopBox(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
    }
}
