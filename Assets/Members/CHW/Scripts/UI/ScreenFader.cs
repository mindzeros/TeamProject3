using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>현미경 조리개처럼 동그랗게 닫혔다 열리는 화면 전환.</summary>
    [RequireComponent(typeof(Image))]
    public class ScreenFader : MonoBehaviour
    {
        static readonly int OpenId = Shader.PropertyToID("_Open");

        [SerializeField] float closeTime = 0.28f;
        [SerializeField] float openTime = 0.42f;

        Image _image;
        Material _material;
        float _open = 1f;
        Sequence _sequence;
        Action _pending;

        void Awake()
        {
            _image = GetComponent<Image>();
            _material = Instantiate(_image.material);
            _image.material = _material;
            Apply(1f);
        }

        void OnDestroy()
        {
            _sequence?.Kill();
            if (_material != null) Destroy(_material);
        }

        /// <summary>화면이 닫히는 중이라 아직 바뀌지 않았는지.</summary>
        public bool Closing => _pending != null;

        /// <summary>닫힌 순간에 middle을 실행하고 다시 연다.</summary>
        public void Cover(Action middle)
        {
            // 닫히는 도중에 또 불리면 앞의 것을 건너뛰지 않고 먼저 실행한다
            if (_pending != null) { var p = _pending; _pending = null; p(); }
            _sequence?.Kill();
            _pending = middle;
            _image.raycastTarget = true;
            _sequence = DOTween.Sequence().SetUpdate(true);
            _sequence.Append(DOTween.To(() => _open, Apply, 0f, closeTime).SetEase(Ease.InCubic));
            _sequence.AppendCallback(() => { var p = _pending; _pending = null; p?.Invoke(); });
            _sequence.AppendInterval(0.06f);
            _sequence.AppendCallback(() => _image.raycastTarget = false);
            _sequence.Append(DOTween.To(() => _open, Apply, 1f, openTime).SetEase(Ease.OutCubic));
        }

        void Apply(float open)
        {
            _open = open;
            _material.SetFloat(OpenId, open);
            _image.enabled = open < 0.999f;
        }
    }
}
