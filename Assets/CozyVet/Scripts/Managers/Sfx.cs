using System.Collections.Generic;
using UnityEngine;

namespace CozyVet
{
    public enum Sound { Click, Good, Success, Bad, Coin, Door }

    /// <summary>Ses dosyası gerektirmeyen küçük, kodla üretilen ses efektleri.</summary>
    public static class Sfx
    {
        public static bool Enabled = true;

        static AudioSource source;
        static readonly Dictionary<Sound, AudioClip> clips = new Dictionary<Sound, AudioClip>();

        public static void Play(Sound sound)
        {
            if (!Enabled) return;
            if (source == null)
            {
                source = new GameObject("Sfx").AddComponent<AudioSource>();
                Object.DontDestroyOnLoad(source.gameObject);
            }
            if (!clips.TryGetValue(sound, out AudioClip clip) || clip == null)
                clips[sound] = clip = Build(sound);
            source.PlayOneShot(clip, 0.5f);
        }

        static AudioClip Build(Sound sound)
        {
            switch (sound)
            {
                case Sound.Good: return Tones(sound, 0.10f, 659f, 880f);
                case Sound.Success: return Tones(sound, 0.11f, 523f, 659f, 784f, 1047f);
                case Sound.Bad: return Tones(sound, 0.14f, 330f, 262f);
                case Sound.Coin: return Tones(sound, 0.08f, 988f, 1319f);
                case Sound.Door: return Tones(sound, 0.18f, 784f, 622f);
                default: return Tones(sound, 0.06f, 700f);
            }
        }

        static AudioClip Tones(Sound sound, float noteLength, params float[] notes)
        {
            const int rate = 22050;
            int perNote = (int)(rate * noteLength);
            int tail = rate / 5;
            var data = new float[perNote * notes.Length + tail];
            for (int n = 0; n < notes.Length; n++)
                for (int i = 0; i < perNote + tail; i++)
                {
                    float t = (float)i / rate;
                    float envelope = Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * 14f);
                    float wave = Mathf.Sin(2f * Mathf.PI * notes[n] * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * notes[n] * t);
                    data[n * perNote + i] += wave * envelope * 0.35f;
                }
            AudioClip clip = AudioClip.Create(sound.ToString(), data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
