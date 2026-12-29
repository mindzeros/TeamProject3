using System;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    public class MapNode : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] CellPortrait portrait;
        [SerializeField] Image ring;
        [SerializeField] GameObject clearedMark;
        [SerializeField] RectTransform labelPlate;
        [SerializeField] Text label;

        Action<StageData> _onClick;
        bool _open, _selected;

        public StageData Stage { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        void Awake() => button.onClick.AddListener(() => _onClick?.Invoke(Stage));

        public void Bind(StageData stage, bool cleared, bool open, Action<StageData> onClick)
        {
            Stage = stage;
            _onClick = onClick;
            _open = open;
            label.text = stage.displayName;
            label.color = open || cleared ? UiPalette.Ink : UiPalette.InkSoft;
            clearedMark.SetActive(cleared);
            // 해부도처럼 왼쪽 기관은 이름을 왼쪽에, 나머지는 오른쪽에 단다
            float side = stage.mapPosition.x < 0.5f ? 0f : 1f;
            labelPlate.anchorMin = labelPlate.anchorMax = new Vector2(side, 0.5f);
            labelPlate.pivot = new Vector2(1f - side, 0.5f);
            portrait.Show(stage.boss != null ? stage.boss.look : null);
            portrait.color = open ? Color.white : UiPalette.InkSoft;
        }

        public void SetSelected(bool on) => _selected = on;

        void Update()
        {
            bool blink = Mathf.Repeat(Time.unscaledTime * 2f, 1f) < 0.55f;
            ring.color = _selected ? UiPalette.Blood : _open && blink ? UiPalette.Gold : UiPalette.Ink;
        }
    }
}
