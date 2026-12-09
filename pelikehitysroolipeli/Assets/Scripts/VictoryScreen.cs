using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class VictoryScreen : MonoBehaviour
{
    public static VictoryScreen Create(UnityAction onRestart)
    {
        GameObject root = MenuUI.CreateCanvas("VictoryScreen", null, 100);
        MenuUI.CreateBackground(root.transform, new Color(0f, 0f, 0f, 0.8f));

        MenuUI.CreateText(root.transform, "Onneksi olkoon!\n<size=60%>Löysit aarteen ja voitit pelin!</size>",
            110, new Vector2(0, 150), new Vector2(1600, 400), new Color(1f, 0.85f, 0.3f));

        Button button = MenuUI.CreateButton(root.transform, "Uusi peli", new Vector2(0, -180), null);
        button.onClick.AddListener(() => button.interactable = false);
        button.onClick.AddListener(onRestart);

        return root.AddComponent<VictoryScreen>();
    }
}
