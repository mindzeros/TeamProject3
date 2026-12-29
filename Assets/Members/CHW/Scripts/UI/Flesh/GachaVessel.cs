using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 뽑기 가운데의 큰 먹이. 안에서 DNA가 돌고, 등급이 오를 때마다 막에서 섬모, 혹, 뿔이 차례로 돋는다.
    /// 다 자라면 가닥이 갈라지며 그 안에서 능력 장면이 나온다.
    /// </summary>
    [RequireComponent(typeof(DotPicture))]
    public class GachaVessel : MonoBehaviour
    {
        DotPicture _picture;
        float _angle, _time, _wait;
        bool _dirty = true;

        Grade _look;
        float _radius = 44f, _split;
        bool _dark;

        /// <summary>막의 겉모습.</summary>
        public Grade Look { get => _look; set { _look = value; _dirty = true; } }
        public float Radius { get => _radius; set { _radius = value; _dirty = true; } }
        /// <summary>두 가닥이 벌어진 정도. 1이면 막 밖으로 나가 보이지 않는다.</summary>
        public float Split { get => _split; set { _split = value; _dirty = true; } }
        /// <summary>핏기가 빠지고 멎은 상태.</summary>
        public bool Dark { get => _dark; set { _dark = value; _dirty = true; } }
        /// <summary>도는 빠르기 (초당 라디안). 0이면 멈춰 있다.</summary>
        public float Speed { get; set; }
        /// <summary>떨리는 정도 (도트).</summary>
        public float Shake { get; set; }

        void OnEnable() => _dirty = true;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Speed > 0f) { _angle += Speed * dt; _time += dt; _dirty = true; }
            _wait -= dt;
            if (!_dirty || _wait > 0f) return;
            _dirty = false;
            _wait = 1f / 30f;
            Paint();
        }

        void Paint()
        {
            if (_picture == null) _picture = GetComponent<DotPicture>();
            var c = _picture.Begin();
            float x = Shake > 0f ? Random.Range(-Shake, Shake) : 0f, y = Shake > 0f ? Random.Range(-Shake, Shake) : 0f, inner;
            if (_dark)
            {
                float thick = Mathf.Max(1.5f, _radius * 0.08f);
                Flesh.Body(c, x, y, _radius, _look, Flesh.Dead(thick, _radius * 0.3f), 0.3f, (int)_look * 2);
                inner = _radius - thick - 1f;
            }
            else inner = Flesh.PreyBody(c, x, y, _look, _radius, 0f, _time);
            if (_split < 1f)
            {
                c.Clip(x, y, inner);
                FleshSigns.Helix(c, x, y, inner * 0.86f, inner * 0.44f, _angle, _split, _dark);
                c.Unclip();
            }
            _picture.End();
        }
    }
}
