using UnityEngine;

namespace BotPack.Core
{
    /// <summary>
    /// Procedural ASMR sound synthesizer using AudioClip.Create — zero external audio files required!
    /// Plays pitch-escalating marimba pops, ice crack, pod thump, drone swoosh, fever fanfare, win/fail.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        public bool Muted { get; private set; }

        private AudioSource _source;
        private int _comboStep;
        private float _lastPopTime;
        private static readonly float[] Pentatonic = { 261.63f, 293.66f, 329.63f, 392.0f, 440.0f, 523.25f, 587.33f, 659.25f, 783.99f };
        private AudioClip _popClip, _iceClip, _dropClip, _droneClip, _feverClip, _winClip, _failClip;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            BuildClips();
        }

        private void BuildClips()
        {
            _popClip = CreateTone("pop", 520f, 680f, 0.09f, 0.35f, false);
            _iceClip = CreateTone("ice", 1250f, 480f, 0.08f, 0.25f, true);
            _dropClip = CreateTone("drop", 190f, 88f, 0.09f, 0.38f, false);
            _droneClip = CreateTone("drone", 420f, 920f, 0.16f, 0.28f, false);
            _feverClip = CreateChord("fever", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.32f, 0.24f);
            _winClip = CreateChord("win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.45f, 0.26f);
            _failClip = CreateTone("fail", 250f, 130f, 0.35f, 0.24f, true);
        }

        public void ToggleMute() => Muted = !Muted;

        public void PlayCubePop(bool isFever)
        {
            if (Muted) return;
            if (Time.unscaledTime - _lastPopTime > 0.9f) _comboStep = 0;
            else _comboStep = Mathf.Min(_comboStep + 1, Pentatonic.Length - 1);
            _lastPopTime = Time.unscaledTime;

            float targetPitch = (Pentatonic[_comboStep] / 520f) * (isFever ? 1.22f : 1.0f);
            _source.pitch = targetPitch;
            _source.PlayOneShot(_popClip, 0.6f);
        }

        public void PlayIceCrack() => PlaySimple(_iceClip, 1f, 0.55f);
        public void PlayPodDrop() => PlaySimple(_dropClip, 1f, 0.65f);
        public void PlayDroneLift() => PlaySimple(_droneClip, 1f, 0.55f);
        public void PlayFeverStart() => PlaySimple(_feverClip, 1f, 0.7f);
        public void PlayWin() => PlaySimple(_winClip, 1f, 0.75f);
        public void PlayFail() => PlaySimple(_failClip, 1f, 0.65f);

        private void PlaySimple(AudioClip clip, float pitch, float vol)
        {
            if (Muted || clip == null) return;
            _source.pitch = pitch;
            _source.PlayOneShot(clip, vol);
        }

        private static AudioClip CreateTone(string name, float startFreq, float endFreq, float duration, float amp, bool edgy)
        {
            int sr = 44100;
            int len = Mathf.CeilToInt(sr * duration);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Min(1f, t * 20f) * Mathf.Pow(1f - t, 1.8f);
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += (2f * Mathf.PI * freq) / sr;
                float wave = edgy ? Mathf.Sign(Mathf.Sin(phase)) * 0.5f + Mathf.Sin(phase) * 0.5f : Mathf.Sin(phase);
                data[i] = wave * env * amp;
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChord(string name, float[] freqs, float duration, float amp)
        {
            int sr = 44100;
            int len = Mathf.CeilToInt(sr * duration);
            float[] data = new float[len];
            float step = duration / freqs.Length;

            for (int n = 0; n < freqs.Length; n++)
            {
                int start = Mathf.FloorToInt(n * step * sr * 0.6f);
                float f = freqs[n];
                for (int i = start; i < len; i++)
                {
                    float localT = (float)(i - start) / Mathf.Max(1, len - start);
                    float env = Mathf.Min(1f, localT * 18f) * Mathf.Pow(1f - localT, 1.7f);
                    float phase = 2f * Mathf.PI * f * ((float)(i - start) / sr);
                    data[i] += Mathf.Sin(phase) * env * (amp / freqs.Length * 2.2f);
                }
            }
            var clip = AudioClip.Create(name, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
