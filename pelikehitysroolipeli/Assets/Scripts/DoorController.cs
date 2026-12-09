using System;
using UnityEngine;
using UnityEngine.Rendering;
using static DoorController;

public class DoorController : MonoBehaviour
{
    public enum Oventila
    {
        auki,
        kiinni,
        lukossa
    }

    public enum Toiminto
    {
        avaa,
        sulje,
        lukitse,
        avaalukko
    }

    [SerializeField]
    Sprite ClosedDoorSprite;
    [SerializeField]
    Sprite OpenDoorSprite;
    [SerializeField]
    Sprite LockedSprite;
    [SerializeField]
    Sprite UnlockedSprite;

    BoxCollider2D colliderComp;

    public static Color lockedColor;
    public static Color openColor;

    SpriteRenderer doorSprite;
    SpriteRenderer lockSprite;

    // Debug ui
    [SerializeField]
    bool ShowDebugUI;
    [SerializeField]
    int DebugFontSize = 32;

    [SerializeField]
    Oventila ovenTila;



    void Start()
    {
        ovenTila = Oventila.lukossa;
        doorSprite = GetComponent<SpriteRenderer>();
        colliderComp = GetComponent<BoxCollider2D>();
        SpriteRenderer[] sprites = GetComponentsInChildren<SpriteRenderer>();
        if (sprites.Length == 2 && sprites[0] == doorSprite)
        {
            lockSprite = sprites[1];
        }

        
        lockedColor = new Color(1.0f, 0.63f, 0.23f);
        openColor = new Color(0.5f, 0.8f, 1.0f);
    }

    public void ReceiveAction(Toiminto toiminto)
    {
        switch (toiminto)
        {
            case Toiminto.sulje when ovenTila == Oventila.auki:
                ovenTila = Oventila.kiinni;
                doorSprite.sprite = ClosedDoorSprite;
                AudioManager.Play(SoundEffect.DoorClose);
                break;

            case Toiminto.avaa when ovenTila == Oventila.kiinni:
                ovenTila = Oventila.auki;
                doorSprite.sprite = OpenDoorSprite;
                AudioManager.Play(SoundEffect.DoorOpen);
                break;

            case Toiminto.lukitse when ovenTila == Oventila.kiinni:
                ovenTila = Oventila.lukossa;
                lockSprite.sprite = LockedSprite;
                AudioManager.Play(SoundEffect.DoorLock);
                break;

            case Toiminto.avaalukko when ovenTila == Oventila.lukossa:
                ovenTila = Oventila.kiinni;
                lockSprite.sprite = UnlockedSprite;
                AudioManager.Play(SoundEffect.DoorLock);
                break;

            default:
                // Esim. lukitun oven avaaminen ei onnistu
                Console.WriteLine("Virhe");
                AudioManager.Play(SoundEffect.InvalidAction);
                break;
        }
    }
    private void OpenDoor()
    {
        doorSprite.sprite = OpenDoorSprite;
        colliderComp.isTrigger = true;
    }

    private void CloseDoor()
    {
        doorSprite.sprite = ClosedDoorSprite;
        colliderComp.isTrigger = false;
    }

    private void LockDoor()
    {
        lockSprite.sprite = LockedSprite;
        lockSprite.color = lockedColor;
    }

    private void UnlockDoor()
    {
        lockSprite.sprite = UnlockedSprite;
        lockSprite.color = openColor;
    }

    private void OnGUI()
    {
        if (ShowDebugUI == false)
        {
            return;
        }
        GUIStyle buttonStyle = GUI.skin.GetStyle("button");
        GUIStyle labelStyle = GUI.skin.GetStyle("label");
        buttonStyle.fontSize = DebugFontSize;
        labelStyle.fontSize = DebugFontSize;
        Rect guiRect = GetGuiRect();
        GUILayout.BeginArea(guiRect);
        
        GUILayout.Label("Door");
        if (GUILayout.Button("Open"))
        {
            OpenDoor();
        }
        if (GUILayout.Button("Close"))
        {
            CloseDoor();
        }
        if (GUILayout.Button("Lock"))
        {
            LockDoor();
        }
        if (GUILayout.Button( "Unlock"))
        {
            UnlockDoor();
        }
        
        GUILayout.EndArea();
    }

    private Rect GetGuiRect()
    {
        Vector3 buttonPos = transform.position;
        buttonPos.x += 1;
        buttonPos.y -= 0.25f;
        Vector3 screenPoint = Camera.main.WorldToScreenPoint(buttonPos);
        float screenHeight = Screen.height;
        return new Rect(screenPoint.x, screenHeight - screenPoint.y, 
            DebugFontSize * 8,  
            DebugFontSize * 100);
    }    
}
