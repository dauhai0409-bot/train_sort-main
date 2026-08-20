using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using TrainSort.Audio;

namespace TrainSort.Core
{
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager instance;
        public static AudioManager Instance => instance;

        private const string PREFS_MUSIC_VOLUME = "MusicVolume";
        private const string PREFS_SFX_VOLUME = "SFXVolume";
        private const string PREFS_MUSIC_ENABLED = "MusicEnabled";
        private const string PREFS_SFX_ENABLED = "SFXEnabled";

        private const float DEFAULT_MUSIC_VOLUME = 0.3f;
        private const float DEFAULT_SFX_VOLUME = 0.8f;

        public event Action<bool> OnMusicEnabledChanged;
        public event Action<bool> OnSFXEnabledChanged;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Audio Settings")]
        [SerializeField] private float musicVolume = 0.5f;
        [SerializeField] private float sfxVolume = 1f;
        [SerializeField] private bool musicEnabled = true;
        [SerializeField] private bool sfxEnabled = true;

        [Header("Audio Config")]
        [SerializeField] private AudioConfig audioConfig;

        [Header("Fallback (Optional)")]
        [SerializeField] private AudioClip defaultMusicClip;
        [SerializeField] private List<SoundEffectData> soundEffects = new();

        [Header("Auto Play")]
        [SerializeField] private bool autoPlayMusicOnStart = true;

        private Dictionary<string, AudioClip> soundEffectDict = new();
        private AudioClip currentMusicClip;

        public bool MusicEnabled => musicEnabled;
        public bool SFXEnabled => sfxEnabled;

        private void Awake()
        {
            if (instance != null)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeAudioSources();
            InitializeSoundEffects(); 
            LoadSettings();
            EnsureDefaultMusic();

            if (musicSource != null && musicSource.clip != null && musicSource.isPlaying)
            {
                currentMusicClip = musicSource.clip;
            }
        }

        private void Start()
        {
            if (autoPlayMusicOnStart)
                PlayDefaultMusic();
        }

        private void InitializeAudioSources()
        {
            if (musicSource == null)
            {
                musicSource = new GameObject("MusicSource").AddComponent<AudioSource>();
                musicSource.transform.SetParent(transform);
                musicSource.loop = true;
                musicSource.playOnAwake = false;
            }

            if (sfxSource == null)
            {
                sfxSource = new GameObject("SFXSource").AddComponent<AudioSource>();
                sfxSource.transform.SetParent(transform);
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
            }
        }

        private void InitializeSoundEffects()
        {
            soundEffectDict.Clear();

            if (audioConfig != null)
            {
                if (audioConfig.defaultMusicClip != null)
                    defaultMusicClip = audioConfig.defaultMusicClip;

                foreach (var s in audioConfig.soundEffects)
                {
                    if (!string.IsNullOrEmpty(s.name) && s.clip != null)
                        soundEffectDict[s.name] = s.clip;
                }
            }

            foreach (var s in soundEffects)
            {
                if (!string.IsNullOrEmpty(s.name) && s.clip != null)
                    soundEffectDict[s.name] = s.clip;
            }
        }

        private void EnsureDefaultMusic()
        {
            if (musicSource != null && musicSource.clip == null)
                musicSource.clip = defaultMusicClip;
        }

        private void LoadSettings()
        {
            musicVolume = PlayerPrefs.GetFloat(PREFS_MUSIC_VOLUME, DEFAULT_MUSIC_VOLUME);
            sfxVolume = PlayerPrefs.GetFloat(PREFS_SFX_VOLUME, DEFAULT_SFX_VOLUME);
            musicEnabled = PlayerPrefs.GetInt(PREFS_MUSIC_ENABLED, 1) == 1;
            sfxEnabled = PlayerPrefs.GetInt(PREFS_SFX_ENABLED, 1) == 1;

            ApplySettings();
        }

        private void ApplySettings()
        {
            if (musicSource != null)
                musicSource.volume = musicEnabled ? musicVolume : 0f;

            if (sfxSource != null)
                sfxSource.volume = sfxEnabled ? sfxVolume : 0f;
        }

        private void SaveMusicEnabled()
        {
            PlayerPrefs.SetInt(PREFS_MUSIC_ENABLED, musicEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void SaveSFXEnabled()
        {
            PlayerPrefs.SetInt(PREFS_SFX_ENABLED, sfxEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void ToggleMusic()
        {
            musicEnabled = !musicEnabled;
            ApplySettings();
            SaveMusicEnabled();
            OnMusicEnabledChanged?.Invoke(musicEnabled);
        }

        public void ToggleSFX()
        {
            sfxEnabled = !sfxEnabled;
            ApplySettings();
            SaveSFXEnabled();
            OnSFXEnabledChanged?.Invoke(sfxEnabled);
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (!musicEnabled || clip == null) return;

            if (musicSource != null && musicSource.isPlaying && musicSource.clip == clip)
                return;
            
            currentMusicClip = clip;
            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.Play();
        }

        public void PlayDefaultMusic()
        {
            if (defaultMusicClip == null) return;
            if (musicSource != null && musicSource.isPlaying && musicSource.clip == defaultMusicClip)
                return;
            PlayMusic(defaultMusicClip);
        }

        public void PlaySFX(string name)
        {
            if (!sfxEnabled || !soundEffectDict.TryGetValue(name, out var clip))
                return;

            sfxSource.PlayOneShot(clip, sfxVolume);
        }
    }

    [Serializable]
    public class SoundEffectData
    {
        public string name;
        public AudioClip clip;
    }
}