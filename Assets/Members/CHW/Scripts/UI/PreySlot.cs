using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>누를 수 있는 작은 먹이 하나. 뽑은 DNA 다시 보기, 도감의 시작 노드와 등급 고르기, 뽑기권 사기에 쓴다.</summary>
    [RequireComponent(typeof(PreyPicture))]
    public class PreySlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] Text label;

        PreyPicture _picture;
        Action _click;

        public PreyPicture Picture => _picture != null ? _picture : _picture = GetComponent<PreyPicture>();
        public Text Label => label;

        /// <summary>여러 개 중 지금 고른 것.</summary>
        public bool Chosen
        {
            set
            {
                Picture.Lit = value;
                if (label != null) label.color = value ? Palette.Figure : (Color)Palette.Dots[6];
            }
        }

        public void OnClick(Action click) => _click = click;

        public void OnPointerEnter(PointerEventData e)
        {
            Picture.Hot = true;
            Feel.Instance.Ui(FeelEvent.UiHover);
        }

        public void OnPointerExit(PointerEventData e) => Picture.Hot = false;
        void OnDisable() => Picture.Hot = false;
        public void OnPointerClick(PointerEventData e) => _click?.Invoke();
    }
}
