using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CellGame
{
    /// <summary>마우스가 올라왔는지만 알려 준다. 올려 둔 채로 사라져도 나갔다고 알린다.</summary>
    public class HoverArea : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action Entered, Left;
        /// <summary>지금 마우스가 올라와 있는지.</summary>
        public bool Inside { get; private set; }

        public void OnPointerEnter(PointerEventData e)
        {
            Inside = true;
            Entered?.Invoke();
        }

        public void OnPointerExit(PointerEventData e) => Leave();
        void OnDisable() => Leave();

        void Leave()
        {
            if (!Inside) return;
            Inside = false;
            Left?.Invoke();
        }
    }
}
