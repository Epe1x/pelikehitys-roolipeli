using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Pelin äänten keskitetty hallinta (Singleton). Muut objektit kutsuvat esim.
//     AudioManager.Instance.PlaySound(SoundEffect.DoorOpen);
// eikä niiden tarvitse tietää onko ääni jo soimassa tai onko peli tauolla.
//
// AudioManager luodaan automaattisesti Resources/AudioManager-prefabista pelin alkaessa,
// joten sitä ei tarvitse lisätä jokaiseen kenttään. Äänet säädetään prefabin Inspectorissa.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateInstance()
    {
        if (Instance != null) return;

        AudioManager prefab = Resources.Load<AudioManager>("AudioManager");
        if (prefab != null)
        {
            Instantiate(prefab).name = "AudioManager";
        }
        else
        {
            Debug.LogWarning("Resources/AudioManager-prefabia ei löytynyt, AudioManager luodaan ilman ääniä");
            new GameObject("AudioManager").AddComponent<AudioManager>();
        }
    }

    // Yksi ääniefekti ja sen asetukset. Samaan efektiin voi liittyä monta ääntä,
    // joista valitaan satunnaisesti yksi.
    [Serializable]
    public class Sound
    {
        public SoundEffect effect;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.5f)] public float pitchVariation = 0.05f;

        [Tooltip("Lyhin aika (s) saman äänen kahden soiton välillä. Liian aikaiset soittokäskyt hylätään.")]
        public float minInterval = 0.05f;

        [Tooltip("Jos false, ääntä ei aloiteta uudelleen kun edellinen sama ääni soi vielä.")]
        public bool allowOverlap = true;

        [Tooltip("Tärkeä ääni keskeyttää vähemmän tärkeät äänet (esim. kävelyn) siksi aikaa kun se soi.")]
        public bool important;

        [Tooltip("Soi myös kun peli on tauolla (esim. voittoääni ja valikkoäänet).")]
        public bool playWhilePaused;
    }

    [Serializable]
    public class SceneMusic
    {
        public string sceneName;
        public AudioClip music;
    }

    // Kirjanpito: mitä kukin äänilähde soittaa juuri nyt
    private class Voice
    {
        public AudioSource source;
        public SoundEffect? effect;
        public bool important;
        public float endTime;
    }

    [Header("Ääniefektit")]
    [SerializeField] private Sound[] sounds = Array.Empty<Sound>();
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;
    [Tooltip("Kuinka monta ääniefektiä voi soida yhtä aikaa")]
    [SerializeField] private int maxSimultaneousSounds = 8;

    [Header("Musiikki")]
    [SerializeField] private SceneMusic[] sceneMusic = Array.Empty<SceneMusic>();
    [SerializeField] private AudioClip defaultMusic;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.4f;
    [Tooltip("Kuinka kauan musiikin hiljentäminen tai voimistaminen kestää (s)")]
    [SerializeField] private float musicFadeTime = 1f;
    [Tooltip("Musiikin voimakkuus tauon aikana (osuus normaalista)")]
    [SerializeField, Range(0f, 1f)] private float pausedMusicVolume = 0.25f;

    [Header("Yleiset")]
    [SerializeField] private bool muted;

    public bool Muted => muted;

    /// <summary>Lyhyt tapa soittaa ääni mistä tahansa: AudioManager.Play(SoundEffect.DoorOpen)</summary>
    public static void Play(SoundEffect effect)
    {
        if (Instance != null) Instance.PlaySound(effect);
    }

    private readonly Dictionary<SoundEffect, Sound> soundTable = new Dictionary<SoundEffect, Sound>();
    private readonly Dictionary<SoundEffect, float> lastPlayTime = new Dictionary<SoundEffect, float>();
    private readonly Dictionary<SoundEffect, AudioClip> lastClip = new Dictionary<SoundEffect, AudioClip>();
    private readonly List<Voice> voices = new List<Voice>();

    // Jatkuvat äänet (esim. kävely) ja niiden keskeytys tärkeän äänen ajaksi
    private readonly List<AudioSource> loopSources = new List<AudioSource>();
    private float loopsPausedUntil;

    private AudioSource musicSource;
    private AudioClip currentMusic;     // Musiikki jonka pitäisi soida (null = ei musiikkia)
    private float musicFade = 1f;       // 0..1, hiljennys musiikkia vaihdettaessa
    private float pauseFactor = 1f;     // 1 = normaali, pienempi tauolla
    private bool gamePaused;
    private Coroutine musicRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.Log("Pelissä on liikaa AudioManager-objekteja, poistetaan ylimääräinen");
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        foreach (Sound sound in sounds)
        {
            if (sound != null) soundTable[sound.effect] = sound;
        }

        for (int i = 0; i < Mathf.Max(1, maxSimultaneousSounds); i++)
        {
            voices.Add(new Voice { source = CreateSource("SFX " + i) });
        }

        musicSource = CreateSource("Music");
        musicSource.loop = true;
        // Musiikki ei pysähdy kun AudioListener pausetetaan, vaan hiljenee (ks. SetPaused)
        musicSource.ignoreListenerPause = true;

        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    private void Start()
    {
        PlaySceneMusic(SceneManager.GetActiveScene());
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        }
    }

    private AudioSource CreateSource(string sourceName)
    {
        GameObject child = new GameObject(sourceName);
        child.transform.SetParent(transform);
        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 2D-ääni
        return source;
    }

    private void Update()
    {
        // M = äänet päälle/pois
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            SetMuted(!muted);
        }

        // Tauon hiljennys tapahtuu pehmeästi
        float targetPause = gamePaused ? pausedMusicVolume : 1f;
        pauseFactor = Mathf.MoveTowards(pauseFactor, targetPause, Time.unscaledDeltaTime * 2f);
        musicSource.volume = muted ? 0f : musicVolume * musicFade * pauseFactor;

        // Jatketaan keskeytettyjä jatkuvia ääniä kun tärkeä ääni on soinut loppuun
        if (loopsPausedUntil > 0f && Time.unscaledTime >= loopsPausedUntil)
        {
            loopsPausedUntil = 0f;
            foreach (AudioSource loop in loopSources)
            {
                if (loop != null && loop.clip != null && !loop.isPlaying) loop.UnPause();
            }
        }
    }

    // ---------------------------------------------------------------- Ääniefektit

    /// <summary>Soittaa ääniefektin. Jos efektiin liittyy monta ääntä, valitaan satunnainen.</summary>
    public void PlaySound(SoundEffect effect)
    {
        if (!soundTable.TryGetValue(effect, out Sound sound) || sound.clips == null || sound.clips.Length == 0)
        {
            Debug.LogWarning("[AudioManager] Ääntä ei ole asetettu: " + effect);
            return;
        }

        // Sama ääni liian nopeasti peräkkäin -> hylätään
        if (lastPlayTime.TryGetValue(effect, out float last) && Time.unscaledTime - last < sound.minInterval)
            return;

        // Sama ääni soi vielä eikä päällekkäisyyttä sallita -> hylätään
        if (!sound.allowOverlap && IsPlaying(effect))
            return;

        Voice voice = FindVoice(sound.important);
        if (voice == null)
            return;     // Kaikki äänilähteet soittavat tärkeämpiä ääniä

        AudioClip clip = PickClip(effect, sound.clips);
        float pitch = 1f + UnityEngine.Random.Range(-sound.pitchVariation, sound.pitchVariation);

        voice.source.Stop();
        voice.source.clip = clip;
        voice.source.volume = muted ? 0f : sfxVolume * sound.volume;
        voice.source.pitch = pitch;
        voice.source.ignoreListenerPause = sound.playWhilePaused;
        voice.source.Play();

        voice.effect = effect;
        voice.important = sound.important;
        voice.endTime = Time.unscaledTime + clip.length / pitch;
        lastPlayTime[effect] = Time.unscaledTime;

        if (sound.important)
        {
            PauseLoops(voice.endTime);
        }
    }

    /// <summary>Soittaa minkä tahansa äänen kerran (esim. objektin oma ääni).</summary>
    public void PlaySound(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        Voice voice = FindVoice(false);
        if (voice == null) return;

        voice.source.Stop();
        voice.source.clip = clip;
        voice.source.volume = muted ? 0f : sfxVolume * volume;
        voice.source.pitch = 1f;
        voice.source.ignoreListenerPause = false;
        voice.source.Play();
        voice.effect = null;
        voice.important = false;
        voice.endTime = Time.unscaledTime + clip.length;
    }

    public bool IsPlaying(SoundEffect effect)
    {
        foreach (Voice voice in voices)
        {
            if (voice.effect == effect && voice.source.isPlaying) return true;
        }
        return false;
    }

    // Vapaa äänilähde, tai sellainen jonka vähemmän tärkeän äänen voi keskeyttää
    private Voice FindVoice(bool important)
    {
        Voice best = null;
        foreach (Voice voice in voices)
        {
            if (!voice.source.isPlaying && !IsPausedByListener(voice)) return voice;

            if (voice.important && !important) continue;
            if (best == null || voice.endTime < best.endTime) best = voice;
        }
        return best;
    }

    // Tauon aikana pysäytetyt äänet eivät ole "isPlaying", mutta niitä ei haluta katkaista
    private bool IsPausedByListener(Voice voice)
    {
        return AudioListener.pause && !voice.source.ignoreListenerPause && Time.unscaledTime < voice.endTime && voice.source.clip != null && voice.source.time > 0f;
    }

    // Satunnainen ääni, mutta ei samaa kahta kertaa peräkkäin
    private AudioClip PickClip(SoundEffect effect, AudioClip[] clips)
    {
        AudioClip clip = clips[UnityEngine.Random.Range(0, clips.Length)];
        if (clips.Length > 1 && lastClip.TryGetValue(effect, out AudioClip previous) && clip == previous)
        {
            clip = clips[(Array.IndexOf(clips, clip) + 1) % clips.Length];
        }
        lastClip[effect] = clip;
        return clip;
    }

    // ---------------------------------------------------------------- Jatkuvat äänet

    /// <summary>
    /// Soittaa jatkuvaa ääntä (esim. kävely) objektin omasta AudioSourcesta.
    /// Tärkeät äänet keskeyttävät jatkuvat äänet siksi aikaa kun ne soivat.
    /// </summary>
    public void PlayLoop(SoundEffect effect, AudioSource source)
    {
        if (source == null || !soundTable.TryGetValue(effect, out Sound sound) || sound.clips == null || sound.clips.Length == 0)
            return;

        if (!loopSources.Contains(source)) loopSources.Add(source);

        bool alreadyPlaying = source.clip != null && Array.IndexOf(sound.clips, source.clip) >= 0 && (source.isPlaying || loopsPausedUntil > 0f);
        if (alreadyPlaying) return;

        source.clip = sound.clips[UnityEngine.Random.Range(0, sound.clips.Length)];
        source.loop = true;
        source.volume = muted ? 0f : sfxVolume * sound.volume;
        source.Play();
        if (loopsPausedUntil > 0f) source.Pause();
    }

    public void StopLoop(AudioSource source)
    {
        if (source == null) return;
        source.Stop();
        source.clip = null;
    }

    private void PauseLoops(float until)
    {
        loopsPausedUntil = Mathf.Max(loopsPausedUntil, until);
        foreach (AudioSource loop in loopSources)
        {
            if (loop != null && loop.isPlaying) loop.Pause();
        }
    }

    // ---------------------------------------------------------------- Musiikki

    /// <summary>
    /// Alkaa soittaa annettua musiikkia. Jos jokin muu musiikki soi, se hiljennetään ensin
    /// ja uusi musiikki voimistuu vähitellen. Kaksi musiikkia ei soi yhtä aikaa.
    /// </summary>
    public void PlayMusic(AudioClip music)
    {
        if (music == null)
        {
            StopMusic();
            return;
        }

        // Sama musiikki soi jo
        if (music == currentMusic && musicSource.isPlaying) return;

        currentMusic = music;
        if (musicRoutine != null) StopCoroutine(musicRoutine);
        musicRoutine = StartCoroutine(ChangeMusicRoutine(music));
    }

    /// <summary>Lopettaa viimeksi aloitetun musiikin (hiljentäen).</summary>
    public void StopMusic()
    {
        currentMusic = null;
        if (musicRoutine != null) StopCoroutine(musicRoutine);
        musicRoutine = StartCoroutine(ChangeMusicRoutine(null));
    }

    private IEnumerator ChangeMusicRoutine(AudioClip next)
    {
        float halfFade = Mathf.Max(0.01f, musicFadeTime / 2f);

        // 1. Hiljennetään nykyinen musiikki
        if (musicSource.isPlaying)
        {
            while (musicFade > 0f)
            {
                musicFade = Mathf.MoveTowards(musicFade, 0f, Time.unscaledDeltaTime / halfFade);
                yield return null;
            }
            musicSource.Stop();
        }

        if (next == null)
        {
            musicSource.clip = null;
            musicRoutine = null;
            yield break;
        }

        // 2. Vaihdetaan musiikki ja voimistetaan
        musicFade = 0f;
        musicSource.clip = next;
        musicSource.Play();
        while (musicFade < 1f)
        {
            musicFade = Mathf.MoveTowards(musicFade, 1f, Time.unscaledDeltaTime / halfFade);
            yield return null;
        }
        musicRoutine = null;
    }

    private void OnActiveSceneChanged(Scene oldScene, Scene newScene)
    {
        PlaySceneMusic(newScene);
    }

    private void PlaySceneMusic(Scene scene)
    {
        foreach (SceneMusic entry in sceneMusic)
        {
            if (entry != null && entry.sceneName == scene.name)
            {
                PlayMusic(entry.music);
                return;
            }
        }
        if (defaultMusic != null) PlayMusic(defaultMusic);
    }

    // ---------------------------------------------------------------- Tauko ja mykistys

    /// <summary>Tauon aikana musiikki hiljenee ja ääniefektit pysähtyvät.</summary>
    public void SetPaused(bool paused)
    {
        gamePaused = paused;
        AudioListener.pause = paused;
    }

    public void SetMuted(bool mute)
    {
        muted = mute;
        foreach (Voice voice in voices) if (mute) voice.source.Stop();
        foreach (AudioSource loop in loopSources) if (loop != null) loop.mute = mute;
        Debug.Log("[AudioManager] Äänet " + (mute ? "pois" : "päällä"));
    }
}
