using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 이펙트 하나. 같은 크기의 칸을 왼쪽 위부터 늘어놓은 그림 한 장을 순서대로 넘겨 보여 준다.
    /// 그림은 흰색과 회색으로 그려 두면 적이나 내 세포의 색으로 물든다.
    /// </summary>
    [CreateAssetMenu(menuName = "세포게임/이펙트 그림", fileName = "Vfx_New")]
    public class VfxClip : GameDataAsset
    {
        [Tooltip("칸을 늘어놓은 그림. 가져오기 설정에서 Filter Mode를 Point로 한다")] public Texture2D sheet;
        [Tooltip("한 칸의 가로세로 도트 수")] [Min(1)] public int cell = 64;
        [Tooltip("쓰는 칸 수")] [Min(1)] public int frames = 9;
        [Tooltip("칸 가운데에서 그림이 가장 멀리 닿는 곳까지의 도트 수. 크기를 맞출 때 쓴다")] [Min(1)] public int reach = 28;
        [Tooltip("처음부터 끝까지 걸리는 시간(초)")] [Min(0.02f)] public float seconds = 0.4f;
        [Tooltip("거꾸로 넘긴다")] public bool reverse;
        [Tooltip("물들이지 않고 그림의 색을 그대로 쓴다")] public bool ownColor;
        [Tooltip("돌리거나 뒤집지 않는다")] public bool upright;
        [Tooltip("커다랗게 나올 때도 여러 개로 나누지 않고 하나를 키운다. 가운데에서 뻗어 나가는 그림에 쓴다")] public bool single;
        [Tooltip("이 그림 대신 섞여 나올 그림들")] public VfxClip[] others;

        [System.NonSerialized] Sprite[] _sprites;

        /// <summary>한 칸의 크기가 1인 그림. t는 0에서 1까지.</summary>
        public Sprite At(float t)
        {
            int i = Mathf.Clamp((int)(t * frames), 0, frames - 1);
            return Frame(reverse ? frames - 1 - i : i);
        }

        public Sprite Any() => Frame(Random.Range(0, frames));

        public VfxClip Pick()
        {
            if (others == null || others.Length == 0) return this;
            int i = Random.Range(0, others.Length + 1);
            return i == others.Length || others[i] == null ? this : others[i];
        }

        Sprite Frame(int i)
        {
            if (_sprites == null || _sprites.Length != frames) _sprites = new Sprite[frames];
            if (_sprites[i] != null) return _sprites[i];
            int columns = Mathf.Max(1, sheet.width / cell);
            var rect = new Rect(i % columns * cell, sheet.height - (i / columns + 1) * cell, cell, cell);
            return _sprites[i] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0.5f), cell, 0, SpriteMeshType.FullRect);
        }
    }
}
