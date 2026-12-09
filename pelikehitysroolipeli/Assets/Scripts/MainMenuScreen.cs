using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Päävalikko: aloita alusta, lataa peli tai lopeta peli.
public class MainMenuScreen : MonoBehaviour
{
    public static MainMenuScreen Create(Transform parent, UnityAction onNewGame, UnityAction onLoadGame, UnityAction onQuit)
    {
        GameObject root = MenuUI.CreateCanvas("MainMenuScreen", parent, 90);
        MenuUI.CreateBackground(root.transform, new Color(0.05f, 0.05f, 0.1f, 0.92f));

        MenuUI.CreateText(root.transform, "Roolipeli", 130, new Vector2(0, 300), new Vector2(1400, 220), new Color(1f, 0.85f, 0.3f));

        MenuUI.CreateButton(root.transform, "Aloita alusta", new Vector2(0, 60), onNewGame);

        // Tallennukset tehdään seuraavassa tehtävässä. Ilman latausfunktiota nappi on harmaana.
        Button load = MenuUI.CreateButton(root.transform, "Lataa peli", new Vector2(0, -80), onLoadGame);
        load.interactable = onLoadGame != null;

        MenuUI.CreateButton(root.transform, "Lopeta peli", new Vector2(0, -220), onQuit);

        return root.AddComponent<MainMenuScreen>();
    }
}
