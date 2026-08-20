using UnityEngine;
using System.Collections.Generic;

namespace TrainSort.Audio
{
    [CreateAssetMenu(fileName = "AudioConfig", menuName = "TrainSort/Audio/AudioConfig", order = 1)]
    public class AudioConfig : ScriptableObject
    {
        [Header("Music")]
        public AudioClip defaultMusicClip;

        [Header("Sound Effects")]
        public List<SoundEffectEntry> soundEffects = new List<SoundEffectEntry>();

        public AudioClip GetSoundEffect(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            foreach (var entry in soundEffects)
            {
                if (entry != null && entry.name == name)
                {
                    return entry.clip;
                }
            }

            return null;
        }

        public bool HasSoundEffect(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            foreach (var entry in soundEffects)
            {
                if (entry != null && entry.name == name)
                {
                    return true;
                }
            }

            return false;
        }
    }

    [System.Serializable]
    public class SoundEffectEntry
    {
        public string name;
        public AudioClip clip;
        [TextArea(2, 4)]
        public string description;
    }
}

