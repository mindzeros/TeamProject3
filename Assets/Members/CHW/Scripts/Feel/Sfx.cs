using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>효과음과 배경음 재생. 같은 소리가 한꺼번에 겹쳐 찢어지지 않게 간격을 둔다.</summary>
    public class Sfx : MonoBehaviour
    {
        /// <summary>중간에 끊는 소리가 툭 끊기지 않게 줄어드는 시간 (초).</summary>
        const float CutFade = 0.06f;

        class Voice
        {
            public AudioSource source;
            public float volume;
            /// <summary>소리 파일의 이 시각에서 끊는다. 0이면 끝까지 낸다.</summary>
            public float end;
        }

        [SerializeField] int voices = 18;

        readonly List<Voice> _voices = new List<Voice>();
        readonly Dictionary<AudioClip, float> _lastPlayed = new Dictionary<AudioClip, float>();
        AudioSource _musicA, _musicB, _over;
        AudioClip _overClip;
        float _loopEnd;
        float _duck = 1f;

        public float SfxVolume { get; set; } = 0.8f;
        public float BgmVolume { get; set; } = 0.7f;

        void Awake()
        {
            for (int i = 0; i < voices; i++) _voices.Add(new Voice { source = Make() });
            _musicA = Make();
            _musicB = Make();
            _over = Make();
            _musicA.loop = _musicB.loop = _over.loop = true;
        }

        AudioSource Make()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        /// <summary>skip초부터 length초 동안 낸다. length가 0이면 끝까지 낸다.</summary>
        public void Play(AudioClip clip, float volume, float pitch, float skip = 0f, float length = 0f)
        {
            if (clip == null || volume <= 0f) return;
            if (_lastPlayed.TryGetValue(clip, out float last) && Time.unscaledTime - last < 0.035f) return;
            _lastPlayed[clip] = Time.unscaledTime;

            var v = FreeVoice();
            var s = v.source;
            s.Stop();
            s.clip = clip;
            s.volume = v.volume = volume * SfxVolume;
            s.pitch = Mathf.Clamp(pitch, 0.3f, 3f);
            s.time = skip < clip.length ? skip : 0f;
            v.end = length > 0f ? s.time + length : 0f;
            s.Play();
        }

        /// <summary>쉬는 자리를 쓴다. 다 차 있으면 가장 짧은 소리가 비켜서, 보스 처치 같은 긴 소리가 먹이 소리에 끊기지 않는다.</summary>
        Voice FreeVoice()
        {
            Voice best = null;
            foreach (var v in _voices)
            {
                if (!v.source.isPlaying) return v;
                if (best == null) { best = v; continue; }
                float gap = v.source.clip.length - best.source.clip.length;
                if (gap < 0f || gap == 0f && v.source.time > best.source.time) best = v;
            }
            return best;
        }

        /// <summary>나고 있는 소리를 거둔다.</summary>
        public void Stop(AudioClip clip)
        {
            foreach (var v in _voices)
                if (v.source.isPlaying && v.source.clip == clip) v.end = Mathf.Max(0.001f, v.source.time);
        }

        /// <summary>배경음을 부드럽게 바꾼다. 끝에 긴 빈 구간이 있는 곡은 loopEnd초에서 처음으로 돌아간다.</summary>
        public void Music(AudioClip clip, float loopEnd = 0f)
        {
            _loopEnd = loopEnd;
            if (_musicA.clip == clip) return;
            (_musicA, _musicB) = (_musicB, _musicA);
            _musicA.clip = clip;
            _musicA.volume = 0f;
            if (clip != null) _musicA.Play();
        }

        /// <summary>한 화면에서만 나는 배경음. null을 넣으면 원래 배경음이 멈췄던 곳부터 이어진다.</summary>
        public void MusicOver(AudioClip clip)
        {
            _overClip = clip;
            if (clip == null || _over.clip == clip && _over.isPlaying) return;
            _over.clip = clip;
            _over.volume = 0f;
            _over.Play();
        }

        /// <summary>큰 순간에 배경음을 잠깐 줄인다.</summary>
        public void Duck(float level) => _duck = Mathf.Min(_duck, level);

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var v in _voices)
            {
                if (v.end <= 0f || !v.source.isPlaying) continue;
                float past = v.source.time - v.end;
                if (past >= CutFade) v.source.Stop();
                else if (past > 0f) v.source.volume = v.volume * (1f - past / CutFade);
            }

            _duck = Mathf.MoveTowards(_duck, 1f, dt * 0.9f);
            float target = BgmVolume * _duck * (Time.timeScale == 0f ? 0.4f : 1f);
            bool covered = _overClip != null;
            _musicA.volume = Mathf.MoveTowards(_musicA.volume, _musicA.clip != null && !covered ? target : 0f, dt * 1.4f);
            _musicB.volume = Mathf.MoveTowards(_musicB.volume, 0f, dt * 1.4f);
            _over.volume = Mathf.MoveTowards(_over.volume, covered ? target : 0f, dt * 1.4f);
            if (_musicB.volume <= 0f && _musicB.clip != null) { _musicB.Stop(); _musicB.clip = null; }
            if (!covered && _over.volume <= 0f && _over.isPlaying) _over.Stop();
            if (!covered) _musicA.UnPause();
            else if (_musicA.volume <= 0f) _musicA.Pause();
            if (_loopEnd > 0f && _musicA.time >= _loopEnd) _musicA.time = 0f;
        }
    }
}
