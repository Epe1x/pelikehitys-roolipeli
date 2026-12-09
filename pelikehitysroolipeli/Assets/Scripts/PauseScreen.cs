using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class PauseScreen : MonoBehaviour
{
    private TextMeshProUGUI messageText;

    public static PauseScreen Create(Transform parent, UnityAction onResume, UnityAction onSave, UnityAction onLoad, UnityAction onMainMenu)
    {
        GameObject root = MenuUI.CreateCanvas("PauseScreen", parent, 80);
        MenuUI.CreateBackground(root.transform, new Color(0f, 0f, 0f, 0.6f));

        MenuUI.CreateText(root.transform, "Tauko", 120, new Vector2(0, 360), new Vector2(1000, 200), Color.white);
        MenuUI.CreateText(root.transform, "Paina Esc jatkaaksesi", 40, new Vector2(0, 260), new Vector2(1000, 80), new Color(0.8f, 0.8f, 0.8f));

        MenuUI.CreateButton(root.transform, "Jatka", new Vector2(0, 130), onResume);
        MenuUI.CreateButton(root.transform, "Save", new Vector2(0, 5), onSave);
        MenuUI.CreateButton(root.transform, "Load", new Vector2(0, -120), onLoad);
        MenuUI.CreateButton(root.transform, "Päävalikko", new Vector2(0, -245), onMainMenu);

        PauseScreen screen = root.AddComponent<PauseScreen>();
        screen.messageText = MenuUI.CreateText(root.transform, "", 44, new Vector2(0, -370), new Vector2(1400, 80), new Color(1f, 0.85f, 0.3f));
        return screen;
    }

    public void SetMessage(string message)
    {
        messageText.text = message;
    }
}
