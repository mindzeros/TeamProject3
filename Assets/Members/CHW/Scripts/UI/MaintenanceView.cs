using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 라운드 사이와 맵 사이의 정비. 가운데에 삼킬 먹이(성장)나 가진 DNA가 크게 놓인다.
    /// 왼쪽 위의 두 막으로 쪽을 넘기고, 거기서 쓸 것이 몇 개 남았는지도 막에 적혀 있다.
    /// </summary>
    public class MaintenanceView : UiScreen
    {
        [SerializeField] TissueGraphic tissue;
        [SerializeField] MyCell me;

        [Header("쪽")]
        [SerializeField] TechPage techPage;
        [SerializeField] DnaPage dnaPage;
        [SerializeField] FleshButton growthTab;
        [Tooltip("성장 포인트")] [SerializeField] Text pointText;
        [SerializeField] FleshButton dnaTab;
        [Tooltip("뽑기권")] [SerializeField] Text ticketText;
        [SerializeField] FleshButton fightButton;

        bool _growth = true;

        RunState Run => GameFlow.Instance.Run;

        protected override void Awake()
        {
            base.Awake();
            growthTab.GetComponent<Button>().onClick.AddListener(() => { if (!_growth) OpenTab(true); });
            dnaTab.GetComponent<Button>().onClick.AddListener(() => { if (_growth) OpenTab(false); });
            fightButton.GetComponent<Button>().onClick.AddListener(BackToFight);
        }

        protected override void OnShow()
        {
            var flow = GameFlow.Instance;
            tissue.Show(flow.Stage != null ? flow.Stage : Run.stageChoices.Count > 0 ? Run.stageChoices[0] : flow.Database.stages[0]);
            me.Refresh();
            techPage.Forget();
            // 막 뽑은 DNA를 보고 시작 노드를 고르게, 할 일이 있는 쪽을 먼저 연다
            OpenTab(Run.nodePoints > 0 || Run.Tickets == 0);
        }

        public void RefusePoints() => pointText.Refuse();

        /// <summary>뽑기를 하고 돌아왔을 때.</summary>
        public void Reopen()
        {
            me.Refresh();
            OpenTab(Run.tech == null || _growth);
        }

        void BackToFight()
        {
            if (Run.tech != null) { GameFlow.Instance.EndMaintenance(); return; }
            // 시작 노드 없이 나갈 수는 없다
            Feel.Instance.Ui(FeelEvent.Denied);
            if (!_growth) OpenTab(true);
            techPage.CallPreys();
        }

        void OpenTab(bool growth)
        {
            _growth = growth;
            InfoTip.Instance.Clear();
            techPage.gameObject.SetActive(growth);
            dnaPage.gameObject.SetActive(!growth);
            me.ShowFood = growth;
            RefreshHeader();
            if (growth) techPage.Open(this);
            else dnaPage.Open(this);
        }

        public void RefreshAll()
        {
            me.Refresh();
            RefreshHeader();
            if (techPage.gameObject.activeSelf) techPage.Refresh();
            if (dnaPage.gameObject.activeSelf) dnaPage.Refresh();
        }

        public void RefreshHeader()
        {
            growthTab.Chosen = _growth;
            growthTab.Quiet = !_growth;
            dnaTab.Chosen = !_growth;
            dnaTab.Quiet = _growth;
            // DNA 쪽을 열고 나면 그 안의 뽑기 버튼이 이어서 알린다
            dnaTab.Alert = _growth && Run.Tickets > 0;
            Count(pointText, Run.nodePoints, _growth);
            Count(ticketText, Run.Tickets, !_growth);

            fightButton.Label.text = GameFlow.Instance.State == GameState.Preparing ? "맵 고르기" : "전투";
            fightButton.Dead = Run.tech == null;
            // 아직 고를 것이 남아 있으면 나가는 버튼이 먼저 눈에 띄지 않게 한다
            fightButton.Quiet = _growth ? Run.nodePoints > 0 : Run.Tickets > 0;
        }

        /// <param name="full">밝게 찬 버튼 위라서 글자가 어두워야 한다</param>
        static void Count(Text text, int value, bool full)
        {
            text.color = Palette.Dots[full ? value > 0 ? 0 : 4 : value > 0 ? 18 : 4];
            if (text.text == value.ToString()) return;
            text.text = value.ToString();
            text.Hop();
        }
    }
}
