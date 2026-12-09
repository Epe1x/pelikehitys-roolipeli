using UnityEngine;
using UnityEngine.InputSystem;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    public enum SoundEffects
    {
        BuyItem,
        DoorOpen
    }

    bool isMusicPlaying = false;

    [SerializeField]
    AudioClip hitWall;
    [SerializeField]
    AudioClip invalidAction;
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.Log("Peliss� on liikaa AudioManager objekteka");
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);


    }

    public void PlaySound(SoundEffects sound)
    {

    }

    public void PlayMusic(AudioClip music)
    {

    }

    public void StopMusic()
    {

    }
}