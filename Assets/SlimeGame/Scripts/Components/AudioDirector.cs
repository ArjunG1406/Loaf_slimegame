using UnityEngine;

namespace SlimeMechanics
{
    public enum Sfx { Jump, Land, Thud, Step, IceStep, Stomp, Coin, Checkpoint, Spring, Hurt, Death, Click, Switch, Tip, Complete, Win }

    /// <summary>
    /// Cross-fading music plus a small ring of effect sources, so each effect can have its own pitch.
    /// Clips are loaded once in Awake.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        private const int Voices = 8;
        private const float FadeSeconds = 0.8f;
        private const float ComboWindow = 1.2f;

        private static readonly string[] Files =
        {
            "jump", "land", "thud", "step", "icestep", "stomp", "coin", "checkpoint",
            "jump-high", "hurt", "death", "click", "switch", "tip", "complete", "win"
        };

        private readonly AudioClip[][] _clips = new AudioClip[Files.Length][];
        private readonly AudioSource[] _voices = new AudioSource[Voices];
        private readonly AudioClip[] _tracks = new AudioClip[4];
        private AudioSource _music;
        private AudioClip _pending;
        private float _musicVolume = 0.45f;
        private float _sfxVolume = 0.8f;
        private float _fade = 1f;
        private float _lastCoinTime = -10f;
        private int _combo;
        private int _voice;

        private void Awake()
        {
            for (int i = 0; i < Files.Length; i++)
            {
                AudioClip single = Resources.Load<AudioClip>("Audio/" + Files[i]);
                if (single != null) _clips[i] = new[] { single };
                else
                    _clips[i] = new[]
                    {
                        Resources.Load<AudioClip>("Audio/" + Files[i] + "_0"),
                        Resources.Load<AudioClip>("Audio/" + Files[i] + "_1"),
                        Resources.Load<AudioClip>("Audio/" + Files[i] + "_2")
                    };
            }

            _tracks[0] = Resources.Load<AudioClip>("Audio/music_menu");
            for (int i = 1; i < _tracks.Length; i++) _tracks[i] = Resources.Load<AudioClip>("Audio/music_" + i);

            for (int i = 0; i < Voices; i++) _voices[i] = gameObject.AddComponent<AudioSource>();
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
        }

        public void SetVolumes(float music, float sfx)
        {
            _musicVolume = music;
            _sfxVolume = sfx;
        }

        /// <summary>Track 0 is the menu; 1 to 3 are the levels.</summary>
        public void PlayMusic(int track)
        {
            AudioClip clip = _tracks[Mathf.Clamp(track, 0, _tracks.Length - 1)];
            if (_music.clip == clip && _pending == null) return;
            _pending = clip;
        }

        public void Play(Sfx effect, float volume = 1f, float pitchSpread = 0.06f)
        {
            float pitch = 1f + Random.Range(-pitchSpread, pitchSpread);
            // Coins picked up in quick succession climb in pitch.
            if (effect == Sfx.Coin)
            {
                _combo = Time.unscaledTime - _lastCoinTime < ComboWindow ? Mathf.Min(_combo + 1, 6) : 0;
                _lastCoinTime = Time.unscaledTime;
                pitch = 1f + _combo * 0.08f;
            }

            AudioClip[] variants = _clips[(int)effect];
            AudioSource source = _voices[_voice];
            _voice = (_voice + 1) % Voices;
            source.clip = variants[Random.Range(0, variants.Length)];
            source.volume = volume * _sfxVolume;
            source.pitch = pitch;
            source.Play();
        }

        private void Update()
        {
            float step = Time.unscaledDeltaTime / FadeSeconds;
            if (_pending != null)
            {
                _fade = Mathf.Max(0f, _fade - step * 2f);
                if (_fade <= 0f || _music.clip == null)
                {
                    _music.clip = _pending;
                    _pending = null;
                    _music.Play();
                }
            }
            else
            {
                _fade = Mathf.Min(1f, _fade + step);
            }
            _music.volume = _musicVolume * _fade;
        }
    }
}
