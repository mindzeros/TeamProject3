using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 세포 위로 톡 튀어 오르는 숫자.
    /// 글자를 늘리면 도트 크기가 달라지므로, 크기 대신 글꼴을 두 단계로 나누고 튀는 높이로 세기를 보여 준다.
    /// </summary>
    public class FloatingTexts : MonoBehaviour
    {
        class Item
        {
            public Text text;
            public Vector2 world;
            public Color color;
            public float age, life, height, speed;
        }

        [SerializeField] Text smallPrefab;
        [SerializeField] Text bigPrefab;
        [Tooltip("세기가 이 값 이상이면 큰 글자를 쓴다")] [SerializeField] float bigFrom = 1.05f;
        [SerializeField] int maxItems = 40;

        readonly List<Item> _items = new List<Item>();
        readonly Stack<Text> _smallPool = new Stack<Text>(), _bigPool = new Stack<Text>();
        Camera _camera;
        RectTransform _rect;

        void Awake()
        {
            _camera = Camera.main;
            _rect = (RectTransform)transform;
        }

        public void Show(Vector2 world, string message, Color color, float scale, float life = 0.75f)
        {
            if (_items.Count >= maxItems) return;
            bool big = scale >= bigFrom;
            var pool = big ? _bigPool : _smallPool;
            var text = pool.Count > 0 ? pool.Pop() : Instantiate(big ? bigPrefab : smallPrefab, transform);
            text.gameObject.SetActive(true);
            text.text = message;

            // 방금 나온 글자와 겹치면 한 줄 위로 쌓는다
            float stack = 0f;
            float line = CameraRig.Instance.DotSize * 14f;
            for (int tries = 0; tries < 5 && Overlaps(world + Vector2.up * stack, line); tries++) stack += line;
            world.y += stack;

            _items.Add(new Item
            {
                text = text, color = color, life = life,
                world = world,
                speed = 110f + 50f * scale,
            });
        }

        bool Overlaps(Vector2 at, float line)
        {
            foreach (var other in _items)
                if (other.age < 0.4f && Mathf.Abs(other.world.x - at.x) < line * 2.2f && Mathf.Abs(other.world.y - at.y) < line * 0.95f) return true;
            return false;
        }

        public void Clear()
        {
            for (int i = _items.Count - 1; i >= 0; i--) Remove(i);
        }

        void Remove(int index)
        {
            var text = _items[index].text;
            text.gameObject.SetActive(false);
            (text.fontSize == bigPrefab.fontSize ? _bigPool : _smallPool).Push(text);
            _items.RemoveAt(index);
        }

        void LateUpdate()
        {
            float dt = Time.timeScale == 0f ? 0f : Time.unscaledDeltaTime;
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var item = _items[i];
                item.age += dt;
                if (item.age >= item.life) { Remove(i); continue; }

                // 위로 튀었다가 한 번 통 튕긴다
                item.speed -= 620f * dt;
                item.height += item.speed * dt;
                if (item.height < 8f && item.speed < 0f) { item.height = 8f; item.speed *= -0.35f; }

                RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, _camera.WorldToScreenPoint(item.world), _camera, out Vector2 local);
                item.text.rectTransform.anchoredPosition = new Vector2(Mathf.Round(local.x), Mathf.Round(local.y + item.height));
                item.text.color = item.age < 0.06f ? Color.white : item.color;
                // 흐려지는 대신 깜빡이다 사라진다
                item.text.enabled = item.life - item.age > 0.16f || Mathf.Repeat(item.age * 25f, 1f) < 0.5f;
            }
        }
    }
}
