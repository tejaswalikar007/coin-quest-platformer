using UnityEngine;

namespace Week3
{
    public enum Sfx { Jump, Coin, Death, Win, Stomp }

    /// <summary>
    /// Background music plus one-shot sound effects, with a mute toggle saved between sessions.
    /// Call AudioManager.Instance.Play(Sfx.Coin) from anywhere.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        const string MutedKey = "week3_muted";

        [Header("Clips (generated .wav files in Assets/Audio)")]
        public AudioClip music;
        public AudioClip jump;
        public AudioClip coin;
        public AudioClip death;
        public AudioClip win;
        public AudioClip stomp;

        [Header("Volumes")]
        [Range(0, 1)] public float musicVolume = 0.45f;
        [Range(0, 1)] public float sfxVolume = 0.8f;

        AudioSource musicSource;
        AudioSource sfxSource;

        public bool IsMuted { get; private set; }
        public event System.Action<bool> MuteChanged;

        void Awake()
        {
            Instance = this;
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = musicVolume;
            musicSource.clip = music;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.volume = sfxVolume;

            SetMuted(PlayerPrefs.GetInt(MutedKey, 0) == 1);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (music != null) musicSource.Play();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.M)) ToggleMute();
        }

        public void Play(Sfx sfx)
        {
            AudioClip clip = ClipFor(sfx);
            if (clip != null) sfxSource.PlayOneShot(clip);
        }

        AudioClip ClipFor(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.Jump: return jump;
                case Sfx.Coin: return coin;
                case Sfx.Death: return death;
                case Sfx.Win: return win;
                case Sfx.Stomp: return stomp;
                default: return null;
            }
        }

        public void ToggleMute() { SetMuted(!IsMuted); }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            if (musicSource != null) musicSource.mute = muted;
            if (sfxSource != null) sfxSource.mute = muted;
            PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
            MuteChanged?.Invoke(muted);
        }
    }
}
