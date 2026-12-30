using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>도트 한 칸씩만 움직이는 목록. 반 칸에 걸쳐 멈추면 글자의 획이 빠지기 때문이다.</summary>
    public class DotScroll : ScrollRect
    {
        protected override void SetContentAnchoredPosition(Vector2 position) => base.SetContentAnchoredPosition(Vector2Int.RoundToInt(position));

        protected override void SetNormalizedPosition(float value, int axis)
        {
            base.SetNormalizedPosition(value, axis);
            content.anchoredPosition = Vector2Int.RoundToInt(content.anchoredPosition);
        }
    }
}
