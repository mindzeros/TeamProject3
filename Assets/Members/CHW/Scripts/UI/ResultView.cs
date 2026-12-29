using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>판이 끝난 뒤의 기록. 왼쪽에는 삼킨 것이 그대로 든 내 세포가, 오른쪽에는 기록과 받은 연구 데이터가 있다.</summary>
    public class ResultView : UiScreen
    {
        [SerializeField] TissueGraphic tissue;
        [SerializeField] MyCell me;
        [SerializeField] Text titleText;
        [Tooltip("몇 번째 맵까지 갔는지")] [SerializeField] DotPicture steps;
        [SerializeField] Text nameColumn;
        [SerializeField] Text valueColumn;
        [SerializeField] DotPicture rewardSign;
        [SerializeField] Text rewardText;
        [SerializeField] Button titleButton;

        int _reward, _size, _passed;
        bool _cleared;
        StageData _stage;

        protected override void Awake()
        {
            base.Awake();
            titleButton.onClick.AddListener(() => GameFlow.Instance.GoToTitle());
        }

        public void Prepare(RunState run, StageData stage, bool cleared, int reward)
        {
            _reward = reward;
            _cleared = cleared;
            _stage = stage;
            _size = Mathf.RoundToInt(run.biggestSize);
            _passed = run.cleared.Count;
            int seconds = Mathf.FloorToInt(run.playTime);
            nameColumn.text = "도착한 곳\n먹은 세포\n거대 세포\n시간";
            valueColumn.text = $"{(stage != null ? stage.displayName : "-")}\n{run.kills}\n{run.giants}\n{seconds / 60}:{seconds % 60:00}";
        }

        protected override void OnShow()
        {
            var db = GameFlow.Instance.Database;
            tissue.Show(_stage != null ? _stage : db.stages[0]);
            me.Remember(_size, _cleared);
            titleText.text = _cleared ? "정복" : "사망";
            titleText.color = Palette.Dots[_cleared ? 22 : 11];

            var c = steps.Begin();
            FleshSigns.Steps(c, 0f, 0f, db.config.stagesPerRun, _passed);
            steps.End();
            c = rewardSign.Begin();
            FleshSigns.Research(c, 0f, 0f, 1.6f);
            rewardSign.End();

            rewardText.text = "0";
            DOVirtual.Int(0, _reward, 0.9f, v => rewardText.text = v.ToString()).SetDelay(0.5f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => { Feel.Instance.Ui(FeelEvent.DnaAttach, 0.7f); rewardText.Hop(6f); });
        }
    }
}
