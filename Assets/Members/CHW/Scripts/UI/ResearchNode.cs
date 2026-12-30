using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 연구 하나. 조직을 이루는 세포 하나가 통째로 노드다. 겉모습이 곧 상태다: 호박색은 연구한 것, 크림색 막은 지금 살 수 있는 것, 뼈 색 막은 열렸지만 연구 데이터가 모자란 것.
    /// 열린 노드의 바로 다음 노드는 그림이 어둡게 비치고, 그 너머는 점 하나만 보인다. 이름, 효과, 값은 화면 위의 정해진 자리에 나온다.
    /// </summary>
    [RequireComponent(typeof(DotPicture))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class ResearchNode : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, ICanvasRaycastFilter
    {
        enum State { Unknown, Locked, Waiting, Ready, Done }

        /// <summary>_shape에 적는 값. 막의 모서리는 굵은 막에만 칠한다. Inside부터는 막에서 들어온 깊이(1/8 도트)다.</summary>
        const byte Outside = 0, Line = 1, Corner = 2, Inside = 3;
        /// <summary>막 안쪽이 물드는 깊이 (도트).</summary>
        const float Glow = 10f;

        static readonly DotCanvas Scene = new DotCanvas(72, 72);
        /// <summary>잠긴 노드의 그림을 밝기 네 단계로만 남길 때의 색.</summary>
        static readonly int[] Dark = { 0, 1, 2, 3 }, Cold = { 24, 25, 26, 27 };

        [Tooltip("그림의 반지름 (도트)")] [SerializeField] float radius = 12f;
        [Tooltip("새 시작 세포를 여는 노드에 든 세포의 반지름 (도트)")] [SerializeField] float cellRadius = 10f;
        [Tooltip("뿌리와 새 시작 세포의 노드가 이웃을 밀어내고 크게 자라는 정도")] [SerializeField] float big = 60f;
        [Tooltip("그림 이름표가 없는 노드일 때만 보이는 아이콘")] [SerializeField] Image fallback;

        DotPicture _picture;
        Action<ResearchNode> _click, _look;
        CellTissue _tissue;
        CellLook _cell;
        byte[] _shape;
        int _index, _wide, _high;
        State _state;
        bool _hot, _dirty;
        float _time, _wait;

        public MetaUpgradeData Data { get; private set; }
        /// <summary>무엇인지 아직 알 수 없는 노드.</summary>
        public bool Unknown => _state == State.Unknown;
        RectTransform Rect => (RectTransform)transform;
        DotPicture Picture => _picture != null ? _picture : _picture = GetComponent<DotPicture>();

        /// <param name="look">마우스를 올리면 이 노드로, 내리면 null로 부른다</param>
        public void Set(MetaUpgradeData data, Action<ResearchNode> click, Action<ResearchNode> look)
        {
            Data = data;
            _click = click;
            _look = look;
            var tech = data.unlocks != TechType.None ? GameFlow.Instance.Database.Tech(data.unlocks) : null;
            _cell = tech != null ? tech.look : null;
            fallback.sprite = data.icon;
        }

        /// <param name="root">화면 한가운데에서 잰 뿌리의 자리</param>
        public CellTissue.Seed SeedAt(Vector2 root) => new CellTissue.Seed { place = root + Data.place, weight = _cell != null || Data.requires.Count == 0 ? big : 0f };

        /// <summary>조직에서 다 자란 제 세포의 모양을 받는다.</summary>
        public void Take(CellTissue tissue, int index, Vector2 root)
        {
            _tissue = tissue;
            _index = index;
            var cell = tissue[index];
            Rect.anchoredPosition = new Vector2(cell.center.x - root.x, root.y - cell.center.y);
            Rect.sizeDelta = cell.half * 2;
            _wide = cell.half.x * 2;
            _high = cell.half.y * 2;
            _shape = new byte[_wide * _high];
            for (int at = 0; at < _shape.Length; at++)
            {
                int x = cell.center.x + at % _wide - cell.half.x, y = cell.center.y + at / _wide - cell.half.y;
                bool In(int i, int j) => tissue.IsFlesh(x + i, y + j, index);
                if (!In(0, 0)) continue;
                _shape[at] = !(In(-1, 0) && In(1, 0) && In(0, -1) && In(0, 1)) ? Line
                    : !(In(-1, -1) && In(1, -1) && In(-1, 1) && In(1, 1)) ? Corner
                    : (byte)Mathf.Min(255, Inside + Mathf.FloorToInt(tissue.DepthAt(x, y) * 8f));
            }
            _dirty = true;
        }

        public void Refresh(SaveData save)
        {
            var state = save.Has(Data) ? State.Done : save.IsOpen(Data) ? save.currency >= Data.cost ? State.Ready : State.Waiting : save.IsSeen(Data) ? State.Locked : State.Unknown;
            if (state != _state) { _state = state; _dirty = true; }
            if (_dirty) Paint();
        }

        // ───────────────────────── 그리기 ─────────────────────────

        void Update()
        {
            _wait -= Time.unscaledDeltaTime;
            if (_hot && _state != State.Unknown) { _time += Time.unscaledDeltaTime; _dirty |= _wait <= 0f; }
            if (_dirty) Paint();
        }

        void Paint()
        {
            _dirty = false;
            _wait = 1f / 30f;
            var c = Picture.Begin();
            int line = _hot ? 7 : _state == State.Done ? 18 : _state == State.Ready ? 6 : _state == State.Waiting ? 4 : _state == State.Locked ? 2 : 1;
            bool thick = _hot || _state >= State.Waiting;
            for (int at = 0; at < _shape.Length; at++)
            {
                byte part = _shape[at];
                if (part == Outside) continue;
                int x = at % _wide - _wide / 2, y = at / _wide - _high / 2;
                float near = part <= Corner ? 1f : 1f - (part - Inside) / (8f * Glow);
                c.Px(x, y, part == Line || part == Corner && thick ? line : FleshAt(near, DotCanvas.Gate(x, y)));
            }
            if (_state == State.Unknown)
            {
                c.Disc(0.5f, 0.5f, 2.6f, _hot ? 26 : 2);
                c.Px(-1, -1, _hot ? 27 : 3);
                fallback.gameObject.SetActive(false);
            }
            else DrawScene(c);
            Picture.End();
        }

        /// <summary>막 안쪽의 살색. 막에 가까울수록(near가 1에 가까울수록) 막의 색으로 물든다.</summary>
        int FleshAt(float near, float gate)
        {
            switch (_state)
            {
                case State.Done: return near > 0.8f ? gate > 0.5f ? 17 : 16 : near * 1.25f > gate + 0.35f ? 16 : near * 1.1f > gate ? 15 : _hot ? 14 : 13;
                case State.Ready: return near * 1.5f - 0.7f > gate ? 3 : near > gate || _hot ? 2 : 1;
                case State.Waiting: return near * 0.75f > gate ? _hot ? 3 : 2 : _hot ? 2 : 1;
                default: return !_hot ? 0 : near * 0.6f > gate ? 25 : 24;
            }
        }

        void DrawScene(DotCanvas c)
        {
            var db = GameFlow.Instance.Database;
            bool scene = _cell == null && AbilityScene.Has(Data.scene);
            fallback.gameObject.SetActive(_cell == null && !scene && Data.icon != null);
            fallback.color = Palette.Dots[_state == State.Locked ? 3 : 7];
            Scene.Clear();
            if (_cell != null) CellSprite.Draw(Scene, _cell, 0f, 0f, cellRadius, new CellSprite.Pose { time = 0.6f + _time });
            else if (scene) AbilityScene.Draw(Scene, Data.scene, db.sceneCast, null, TechType.Zombie, 0, 0f, 0f, radius, _time, _hot);
            for (int at = 0; at < Scene.Dots.Length; at++)
            {
                int color = Scene.Dots[at];
                if (color == DotCanvas.None) continue;
                int x = at % Scene.Width - Scene.Width / 2, y = at / Scene.Width - Scene.Height / 2, i = x + _wide / 2, j = y + _high / 2;
                if (i < 0 || j < 0 || i >= _wide || j >= _high || _shape[j * _wide + i] < Inside) continue;
                c.Px(x, y, _state == State.Locked ? (_hot ? Cold : Dark)[DotCanvas.LightOf(color)] : color);
            }
        }

        // ───────────────────────── 마우스 ─────────────────────────

        /// <summary>네모 칸이 아니라 제 땅 위에서만 눌린다. 이웃과의 틈도 반씩 나눠 가져서 세포 사이를 지날 때 설명이 깜빡이지 않는다.</summary>
        public bool IsRaycastLocationValid(Vector2 screen, Camera eye)
        {
            if (_tissue == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, screen, eye, out var at)) return false;
            var center = _tissue[_index].center;
            return _tissue.OwnerAt(center.x + Mathf.FloorToInt(at.x), center.y + Mathf.FloorToInt(-at.y)) == _index;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            Heat(true);
            Feel.Instance.Ui(FeelEvent.UiHover);
            _look?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData e)
        {
            Heat(false);
            _look?.Invoke(null);
        }

        void Heat(bool on)
        {
            if (_hot == on) return;
            _hot = on;
            _dirty = true;
        }

        void OnDisable() => Heat(false);
        public void OnPointerClick(PointerEventData e) => _click?.Invoke(this);
    }
}
