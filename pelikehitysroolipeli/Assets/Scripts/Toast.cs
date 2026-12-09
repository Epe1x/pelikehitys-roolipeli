using UnityEngine;

public class Toast : MonoBehaviour
{
    private float hideTime;

    public static void Show(string message, float seconds = 2f)
    {
        GameObject root = MenuUI.CreateCanvas("Toast", null, 110);
        MenuUI.CreateText(root.transform, message, 48, new Vector2(0, -420), new Vector2(1200, 100), new Color(1f, 0.85f, 0.3f));

        Toast toast = root.AddComponent<Toast>();
        toast.hideTime = Time.unscaledTime + seconds;
    }

    private void Update()
    {
        if (Time.unscaledTime >= hideTime)
        {
            Destroy(gameObject);
        }
    }
}
