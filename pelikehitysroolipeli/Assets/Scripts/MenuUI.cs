using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class MenuUI
{
    public static GameObject CreateCanvas(string name, Transform parent, int sortingOrder)
    {
        GameObject root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        if (parent != null)
        {
            root.transform.SetParent(parent, false);
        }

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        EnsureEventSystem();
        return root;
    }

    public static Image CreateBackground(Transform parent, Color color)
    {
        Image background = CreateElement<Image>("Background", parent);
        Stretch(background.rectTransform);
        background.color = color;
        return background;
    }

    public static TextMeshProUGUI CreateText(Transform parent, string text, float fontSize, Vector2 position, Vector2 size, Color color)
    {
        TextMeshProUGUI label = CreateElement<TextMeshProUGUI>("Text", parent);
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = size;
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        return label;
    }

    public static Button CreateButton(Transform parent, string text, Vector2 position, UnityAction onClick)
    {
        Image image = CreateElement<Image>(text + "Button", parent);
        image.rectTransform.sizeDelta = new Vector2(520, 110);
        image.rectTransform.anchoredPosition = position;
        image.color = new Color(0.95f, 0.95f, 0.95f);

        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        if (onClick != null)
        {
            button.onClick.AddListener(onClick);
        }

        TextMeshProUGUI label = CreateElement<TextMeshProUGUI>("Text", image.transform);
        Stretch(label.rectTransform);
        label.text = text;
        label.fontSize = 52;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.15f, 0.15f, 0.15f);

        return button;
    }

    public static T CreateElement<T>(string name, Transform parent) where T : Component
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.AddComponent<T>();
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
