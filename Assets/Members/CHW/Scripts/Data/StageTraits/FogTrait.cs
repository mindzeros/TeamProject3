using System.Collections;
using UnityEngine;

namespace CellGame
{
    /// <summary>폐: 안개가 껴서 가까운 곳만 보인다. 숨을 쉴 때마다 시야가 넓어졌다 좁아진다.</summary>
    [CreateAssetMenu(menuName = "세포게임/맵 특징/안개", fileName = "Field_Fog")]
    public class FogTrait : StageTrait
    {
        [Tooltip("보이는 반지름: 화면 세로 절반의 배수. 숨을 내쉴 때와 들이쉴 때")] public Vector2 view = new Vector2(0.62f, 1.15f);
        [Tooltip("한 번 숨 쉬는 시간")] public float breath = 7f;
        [Tooltip("들이쉬는 동안 모두를 끌어당기는 속도")] public float wind = 1.2f;
        public Color color = new Color(0.12f, 0.2f, 0.25f, 0.8f);

        public override IEnumerator Run(CellWorld world)
        {
            float clock = 0f;
            while (true)
            {
                clock += world.Dt;
                float t = 0.5f + 0.5f * Mathf.Sin(clock / breath * Mathf.PI * 2f);
                float radius = CameraRig.Instance.HalfHeight * Mathf.Lerp(view.x, view.y, t);
                // 카메라 가운데를 비운다. 평소에는 내 세포가, 보스가 등장할 때는 보스가 보인다
                WorldDraw.Instance.Fog(CameraRig.Instance.Position, radius, color);
                world.Flow = new Vector2(0f, Mathf.Cos(clock / breath * Mathf.PI * 2f) * wind);
                yield return null;
            }
        }
    }
}
