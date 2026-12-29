using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>정비 화면의 "DNA" 쪽. 지금까지 뽑은 DNA가 등급 순으로 놓인다. 뽑은 것은 전부 늘 적용되므로 고를 것이 없다.</summary>
    public class DnaPage : MonoBehaviour
    {
        [SerializeField] ScrollRect scroll;
        [SerializeField] DnaPrey rowPrefab;
        [SerializeField] FleshButton rollButton;

        readonly List<DnaPrey> _rows = new List<DnaPrey>();
        readonly List<DnaData> _sorted = new List<DnaData>();

        RunState Run => GameFlow.Instance.Run;

        void Awake() => rollButton.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (Run.tickets > 0) { GameFlow.Instance.OpenGacha(); return; }
            Feel.Instance.Ui(FeelEvent.Denied);
            rollButton.Refuse();
        });

        public void Open()
        {
            Refresh();
            scroll.verticalNormalizedPosition = 1f;
        }

        const int SumColumns = 3;
        Text _sumTitle;
        readonly Text[] _sums = new Text[SumColumns];

        /// <summary>목록 맨 위에 가진 DNA의 숫자를 전부 더해서 적고, 차지한 높이를 돌려준다.</summary>
        float ShowSum()
        {
            var sum = Run.SumOfDna();
            if (_sumTitle == null)
            {
                _sumTitle = Line(0f, 0f);
                for (int i = 0; i < SumColumns; i++) _sums[i] = Line(i * 200f, 19f);
            }
            bool any = sum.Count > 0;
            _sumTitle.text = any ? "DNA 합계" : "";
            _sumTitle.color = Palette.Dots[7];
            int rows = Mathf.CeilToInt(sum.Count / (float)SumColumns);
            for (int i = 0; i < SumColumns; i++)
            {
                int from = i * rows;
                _sums[i].text = any && from < sum.Count ? StatText.Describe("", sum.GetRange(from, Mathf.Min(rows, sum.Count - from))) : "";
            }
            return any ? 19f + rows * 15f + 14f : 0f;
        }

        Text Line(float x, float y)
        {
            var text = Instantiate(rowPrefab.EffectText, scroll.content);
            var r = text.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x + 4f, -y);
            r.sizeDelta = new Vector2(150f, 15f);
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        public void Refresh()
        {
            _sorted.Clear();
            _sorted.AddRange(Run.dna);
            _sorted.Sort((a, b) => a.grade != b.grade ? b.grade.CompareTo(a.grade) : string.CompareOrdinal(a.name, b.name));
            while (_rows.Count < _sorted.Count) _rows.Add(Instantiate(rowPrefab, scroll.content));
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].gameObject.SetActive(i < _sorted.Count);
                if (i < _sorted.Count && _rows[i].Data != _sorted[i]) _rows[i].Bind(_sorted[i]);
            }
            DnaPrey.LayOut(_rows, _sorted.Count, scroll, 2, false, ShowSum());
            rollButton.Dead = Run.tickets <= 0;
        }
    }
}
