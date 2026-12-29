using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>판이 끝난 뒤의 기록. 왼쪽 이름과 오른쪽 값이 줄마다 짝을 이룬다.</summary>
    public class ResultView : UiScreen
    {
        [SerializeField] CellPortrait portrait;
        [SerializeField] Text nameColumn;
        [SerializeField] Text valueColumn;
        [SerializeField] Text rewardText;
        [SerializeField] RectTransform stamp;
        [SerializeField] Image stampRing;
        [SerializeField] Text stampText;
        [SerializeField] Button titleButton;

        int _reward;
        bool _cleared;
        Vector2 _stampHome;

        protected override void Awake()
        {
            base.Awake();
            _stampHome = stamp.anchoredPosition;
            titleButton.onClick.AddListener(() => GameFlow.Instance.GoToTitle());
        }

        public void Prepare(RunState run, StageData stage, bool cleared, int reward)
        {
            _reward = reward;
            _cleared = cleared;
            portrait.Show(CellWorld.Instance.Player.Look);
            int seconds = Mathf.FloorToInt(run.playTime);
            nameColumn.text = "도착한 곳\n최대 크기\n먹은 세포\n거대 세포\n시간";
            valueColumn.text = $"{(stage != null ? stage.displayName : "-")}\n{Mathf.RoundToInt(run.biggestSize)}\n{run.kills}\n{run.giants}\n{seconds / 60}:{seconds % 60:00}";
        }

        protected override void OnShow()
        {
            stampText.text = _cleared ? "정복" : "사망";
            stampText.color = stampRing.color = _cleared ? UiPalette.Wine : UiPalette.Blood;

            rewardText.text = "0";
            DOVirtual.Int(0, _reward, 0.9f, v => rewardText.text = v.ToString()).SetDelay(0.5f).SetEase(Ease.OutCubic).SetUpdate(true);

            // 도장이 위에서 떨어져 쾅 찍힌다
            stamp.gameObject.SetActive(false);
            DOVirtual.DelayedCall(1.25f, () =>
            {
                stamp.gameObject.SetActive(true);
                stamp.anchoredPosition = _stampHome + new Vector2(0f, 60f);
                stamp.DOAnchorPos(_stampHome, 0.12f).SetEase(Ease.InCubic).SetUpdate(true).OnComplete(() =>
                {
                    Feel.Instance.Ui(FeelEvent.DnaAttach, 0.7f);
                    this.Hop(-6f);
                });
            }).SetLink(gameObject);
        }
    }
}
