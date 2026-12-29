using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>정비 화면 왼쪽의 배양 접시 하나 = 내 세포 하나.</summary>
    public class CellCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image paper;
        [SerializeField] CellPortrait portrait;
        [SerializeField] Text sizeText;
        [SerializeField] RectTransform pipRoot;
        [SerializeField] Image pipPrefab;

        readonly List<Image> _pips = new List<Image>();
        Action<PlayerCell> _onClick;

        public PlayerCell Cell { get; private set; }

        void Awake() => button.onClick.AddListener(() => _onClick?.Invoke(Cell));

        public void Bind(PlayerCell cell, CellLook look, float biggest, bool selected, Action<PlayerCell> onClick)
        {
            Cell = cell;
            _onClick = onClick;
            portrait.Show(look);
            // 세포 그림은 화면 도트에 맞춰 새로 그려지므로 크기를 바꿔도 도트가 깨지지 않는다
            portrait.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1f, Mathf.Sqrt(cell.Size / Mathf.Max(1f, biggest)));
            sizeText.text = Mathf.RoundToInt(cell.Size).ToString();
            paper.color = selected ? UiPalette.Wine : UiPalette.Paper;
            sizeText.color = selected ? UiPalette.Paper : UiPalette.Ink;

            while (_pips.Count < cell.DnaCapacity) _pips.Add(Instantiate(pipPrefab, pipRoot));
            for (int i = 0; i < _pips.Count; i++)
            {
                _pips[i].gameObject.SetActive(i < cell.DnaCapacity);
                var color = UiPalette.PaperDark;
                if (i < cell.Dna.Count)
                {
                    var grade = cell.Dna[i].grade;
                    color = UiPalette.Grade(grade);
                    if (selected && grade >= DnaGrade.A) color = UiPalette.Paper;
                    if (!selected && grade == DnaGrade.C) color = UiPalette.InkSoft;
                }
                _pips[i].color = color;
            }
        }

        public void Pop()
        {
            portrait.transform.DOKill(true);
            portrait.transform.DOPunchScale(Vector3.one * 0.25f, 0.4f, 7).SetUpdate(true);
        }
    }
}
