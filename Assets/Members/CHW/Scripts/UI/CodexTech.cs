using System;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>성장 도감 위쪽의 시작 노드 고르기 버튼.</summary>
    public class CodexTech : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image paper;
        [SerializeField] CellPortrait portrait;
        [Tooltip("세포 모습이 없는 공용 변이에 쓰는 그림")] [SerializeField] Image icon;
        [SerializeField] Text nameText;

        public TechTreeData Tech { get; private set; }

        public void Bind(TechTreeData tech, Action<TechTreeData> onClick)
        {
            Tech = tech;
            nameText.text = tech.displayName;
            portrait.gameObject.SetActive(tech.look != null);
            icon.gameObject.SetActive(tech.look == null);
            if (tech.look != null) portrait.Show(tech.look);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick(tech));
        }

        public void SetSelected(bool on) => paper.color = on ? Palette.Amber : Palette.Paper;
    }
}
