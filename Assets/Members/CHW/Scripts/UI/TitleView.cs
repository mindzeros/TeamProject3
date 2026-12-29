using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>메인 화면. 제목이 곧 갈라지려는 내 세포다. 연구와 도감도 여기서 연다.</summary>
    public class TitleView : UiScreen
    {
        [SerializeField] DividingCell title;
        [SerializeField] FleshButton startButton;
        [SerializeField] Button metaButton;
        [SerializeField] Button codexButton;
        [SerializeField] Button quitButton;
        [SerializeField] GameObject menuGroup;
        [SerializeField] MetaView metaView;

        bool _over;

        protected override void Awake()
        {
            base.Awake();
            startButton.GetComponent<Button>().onClick.AddListener(() => { title.Split(); GameFlow.Instance.StartRun(); });
            metaButton.onClick.AddListener(() => OpenMeta(true));
            codexButton.onClick.AddListener(() => GameFlow.Instance.OpenCodex());
            quitButton.onClick.AddListener(() => GameFlow.Instance.QuitGame());
            metaView.Closed += Back;
        }

        protected override void OnShow() => OpenMeta(false);

        void Update()
        {
            if (startButton.Inside == _over) return;
            _over = startButton.Inside;
            title.Pull(_over);
        }

        /// <summary>연구 화면이 열려 있으면 닫는다.</summary>
        public void Back()
        {
            if (metaView.Visible) OpenMeta(false);
        }

        void OpenMeta(bool open)
        {
            menuGroup.SetActive(!open);
            if (open) metaView.Show();
            else metaView.Hide();
        }
    }
}
