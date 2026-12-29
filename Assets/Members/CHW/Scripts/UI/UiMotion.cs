using DG.Tweening;
using UnityEngine;

namespace CellGame
{
    /// <summary>글자가 있는 UI를 튀게 할 때 쓴다. 늘리거나 기울이면 도트가 깨지므로 위아래로만 움직인다.</summary>
    public static class UiMotion
    {
        public static void Hop(this Component target, float dots = 5f)
        {
            var t = (RectTransform)target.transform;
            t.DOKill(true);
            t.DOPunchAnchorPos(new Vector2(0f, dots), 0.3f, 7).SetUpdate(true);
        }

        /// <summary>안 되는 일을 했을 때 좌우로 짧게 흔든다.</summary>
        public static void Refuse(this Component target)
        {
            var t = (RectTransform)target.transform;
            t.DOKill(true);
            t.DOPunchAnchorPos(new Vector2(4f, 0f), 0.25f, 14).SetUpdate(true);
        }
    }
}
