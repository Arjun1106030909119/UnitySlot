using UnityEngine;

namespace UnitySlot.Audio
{
    /// <summary>
    /// Synthesizes retro casino sound effects procedurally so audio works
    /// out-of-the-box in Unity Editor and WebGL without external audio files.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        private AudioSource _sfxSource;
        private AudioClip _clickClip;
        private AudioClip _spinStartClip;
        private AudioClip _reelStopClip;
        private AudioClip _winClip;
        private AudioClip _jackpotClip;
        private AudioClip _errorClip;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            _sfxSource = GetComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            BuildProceduralClips();
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            if (_sfxSource != null)
            {
                _sfxSource.mute = IsMuted;
            }
        }

        public void PlayButtonClick() => PlayOneShot(_clickClip, 0.55f, 1f);
        public void PlaySpinStart() => PlayOneShot(_spinStartClip, 0.7f, 1f);
        public void PlayReelStop(int reelIndex) => PlayOneShot(_reelStopClip, 0.75f, 0.92f + reelIndex * 0.08f);
        public void PlayWin(bool isJackpot) => PlayOneShot(isJackpot ? _jackpotClip : _winClip, 0.85f, 1f);
        public void PlayInsufficientBalance() => PlayOneShot(_errorClip, 0.65f, 1f);

        private void PlayOneShot(AudioClip clip, float volume, float pitch)
        {
            if (IsMuted || _sfxSource == null || clip == null)
            {
                return;
            }
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, volume);
        }

        private void BuildProceduralClips()
        {
            _clickClip = CreateToneClip("Click", 0.045f, (t, n) => Mathf.Sin(2f * Mathf.PI * 880f * t) * (1f - n));
            _spinStartClip = CreateToneClip("SpinStart", 0.18f, (t, n) =>
            {
                float freq = Mathf.Lerp(260f, 680f, n);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * (1f - n * 0.8f);
            });
            _reelStopClip = CreateToneClip("ReelStop", 0.09f, (t, n) =>
            {
                float freq = Mathf.Lerp(190f, 75f, n);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-n * 4.5f);
            });
            _winClip = CreateArpeggioClip("Win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f);
            _jackpotClip = CreateArpeggioClip("Jackpot", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f, 1567.98f }, 0.10f);
            _errorClip = CreateToneClip("Error", 0.22f, (t, n) =>
            {
                float freq = Mathf.Lerp(180f, 110f, n);
                return Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * t)) * 0.35f * (1f - n);
            });
        }

        private static AudioClip CreateToneClip(string clipName, float duration, System.Func<float, float, float> sampleFunc)
        {
            const int sampleRate = 22050;
            int length = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / sampleRate;
                float n = (float)i / length;
                data[i] = Mathf.Clamp(sampleFunc(t, n), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateArpeggioClip(string clipName, float[] notes, float noteDuration)
        {
            const int sampleRate = 22050;
            int noteSamples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * noteDuration));
            int totalSamples = noteSamples * notes.Length;
            float[] data = new float[totalSamples];

            for (int nIdx = 0; nIdx < notes.Length; nIdx++)
            {
                float freq = notes[nIdx];
                int offset = nIdx * noteSamples;
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = (float)i / sampleRate;
                    float env = 1f - ((float)i / noteSamples);
                    data[offset + i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.65f;
                }
            }

            AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
