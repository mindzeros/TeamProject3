using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>다음 맵 고르기. 갈 수 있는 맵만 보여 준다. 왼쪽 인체 그림에는 그 위치와 지나온 곳만 찍힌다.</summary>
    public class MapView : UiScreen
    {
        [Header("인체 그림")]
        [SerializeField] RectTransform bodyArea;
        [SerializeField] RectTransform nodeRoot;
        [SerializeField] MapNode nodePrefab;
        [Tooltip("엔딩까지 거치는 맵 수만큼 생긴다")] [SerializeField] RectTransform stepRoot;
        [SerializeField] Image stepPrefab;

        [Header("맵 카드")]
        [SerializeField] RectTransform cardRoot;
        [SerializeField] StageCard cardPrefab;
        [SerializeField] float cardStep = 136f;

        readonly List<MapNode> _nodes = new List<MapNode>();
        readonly List<Image> _steps = new List<Image>();
        readonly List<StageCard> _cards = new List<StageCard>();
        bool _taken;

        protected override void OnShow()
        {
            _taken = false;
            var run = GameFlow.Instance.Run;
            var choices = run.stageChoices;

            while (_cards.Count < choices.Count) _cards.Add(Instantiate(cardPrefab, cardRoot));
            for (int i = 0; i < _cards.Count; i++)
            {
                _cards[i].gameObject.SetActive(i < choices.Count);
                if (i >= choices.Count) continue;
                ((RectTransform)_cards[i].transform).anchoredPosition = new Vector2(Mathf.Round((i - (choices.Count - 1) * 0.5f) * cardStep), 0f);
                _cards[i].Bind(choices[i], Take, Hover);
                _cards[i].Deal(0.12f + i * 0.09f);
            }

            var shown = new List<StageData>(run.cleared);
            shown.AddRange(choices);
            while (_nodes.Count < shown.Count) _nodes.Add(Instantiate(nodePrefab, nodeRoot));
            for (int i = 0; i < _nodes.Count; i++)
            {
                _nodes[i].gameObject.SetActive(i < shown.Count);
                if (i >= shown.Count) continue;
                bool cleared = i < run.cleared.Count;
                _nodes[i].Bind(shown[i], cleared, !cleared, stage => Take(_cards.Find(c => c.Stage == stage)));
                _nodes[i].SetSelected(false);
                _nodes[i].Rect.anchorMin = _nodes[i].Rect.anchorMax = Vector2.zero;
                Vector2 p = Vector2.Scale(shown[i].mapPosition, bodyArea.rect.size);
                _nodes[i].Rect.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
            }

            int total = GameFlow.Instance.Database.config.stagesPerRun;
            while (_steps.Count < total) _steps.Add(Instantiate(stepPrefab, stepRoot));
            for (int i = 0; i < _steps.Count; i++)
            {
                _steps[i].gameObject.SetActive(i < total);
                _steps[i].color = i < run.cleared.Count ? UiPalette.Ink : i == run.cleared.Count ? UiPalette.Blood : UiPalette.PaperShade;
            }
        }

        void Hover(StageCard card, bool on)
        {
            foreach (var n in _nodes) n.SetSelected(on && n.Stage == card.Stage);
        }

        void Take(StageCard card)
        {
            if (_taken || card == null) return;
            _taken = true;
            card.Take();
            for (int i = 0; i < _cards.Count; i++) if (_cards[i] != card && _cards[i].gameObject.activeSelf) _cards[i].Fold(0.05f * i);
            Feel.Instance.Ui(FeelEvent.NodeBuy, 0.8f);
            GameFlow.Instance.EnterStage(card.Stage);
        }
    }
}
