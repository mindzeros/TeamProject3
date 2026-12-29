using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>효과음과 배경음 재생. 같은 소리가 한꺼번에 겹쳐 찢어지지 않게 간격을 둔다.</summary>
    public class Sfx : MonoBehaviour
    {
        [SerializeField] int voices = 18;

        readonly List<AudioSource> _sources = new List<AudioSource>();
        readonly Dictionary<AudioClip, float> _lastPlayed = new Dictionary<AudioClip, float>();
        AudioSource _musicA, _musicB;
        int _next;
        float _duck = 1f;

        public float SfxVolume { get; set; } = 0.8f;
        public float BgmVolume { get; set; } = 0.7f;

        void Awake()
        {
            for (int i = 0; i < voices; i++) _sources.Add(Make());
            _musicA = Make();
            _musicB = Make();
            _musicA.loop = _musicB.loop = true;
        }

        AudioSource Make()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        public void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || volume <= 0f) return;
            if (_lastPlayed.TryGetValue(clip, out float last) && Time.unscaledTime - last < 0.035f) return;
            _lastPlayed[clip] = Time.unscaledTime;

            var s = _sources[_next];
            _next = (_next + 1) % _sources.Count;
            s.Stop();
            s.clip = clip;
            s.volume = volume * SfxVolume;
            s.pitch = Mathf.Clamp(pitch, 0.3f, 3f);
            s.Play();
        }

        /// <summary>배경음을 부드럽게 바꾼다.</summary>
        public void Music(AudioClip clip)
        {
            if (_musicA.clip == clip) return;
            (_musicA, _musicB) = (_musicB, _musicA);
            _musicA.clip = clip;
            _musicA.volume = 0f;
            if (clip != null) _musicA.Play();
        }

        /// <summary>큰 순간에 배경음을 잠깐 줄인다.</summary>
        public void Duck(float level) => _duck = Mathf.Min(_duck, level);

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _duck = Mathf.MoveTowards(_duck, 1f, dt * 0.9f);
            float target = BgmVolume * _duck * (Time.timeScale == 0f ? 0.4f : 1f);
            _musicA.volume = Mathf.MoveTowards(_musicA.volume, _musicA.clip != null ? target : 0f, dt * 1.4f);
            _musicB.volume = Mathf.MoveTowards(_musicB.volume, 0f, dt * 1.4f);
            if (_musicB.volume <= 0f && _musicB.isPlaying) { _musicB.Stop(); _musicB.clip = null; }
        }
    }
}
