using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>설정창. 가운데에 메뉴와 소리 크기, 흔들림과 반짝임 스위치가, 왼쪽에 지금 내 세포의 능력치가 작게 보인다.</summary>
    public class PauseView : UiScreen
    {
        [SerializeField] TissueGraphic tissue;
        [SerializeField] Button resumeButton;
        [SerializeField] Button codexButton;
        [SerializeField] Button titleButton;
        [Tooltip("배경음과 효과음을 한꺼번에 줄인다")] [SerializeField] Slider masterSlider;
        [SerializeField] Slider bgmSlider;
        [SerializeField] Slider sfxSlider;
        [Tooltip("카메라 흔들림 켜기와 끄기")] [SerializeField] FleshButton shakeSwitch;
        [Tooltip("빛 반짝임 켜기와 끄기")] [SerializeField] FleshButton flashSwitch;
        [SerializeField] StatsPanel stats;

        protected override void Awake()
        {
            base.Awake();
            resumeButton.onClick.AddListener(() => GameFlow.Instance.TogglePause());
            codexButton.onClick.AddListener(() => GameFlow.Instance.OpenCodex());
            titleButton.onClick.AddListener(() => GameFlow.Instance.GoToTitle());
            masterSlider.onValueChanged.AddListener(v => { GameFlow.Instance.Save.masterVolume = v; GameFlow.Instance.ApplyVolumes(); });
            bgmSlider.onValueChanged.AddListener(v => { GameFlow.Instance.Save.bgmVolume = v; GameFlow.Instance.ApplyVolumes(); });
            sfxSlider.onValueChanged.AddListener(v => { GameFlow.Instance.Save.sfxVolume = v; GameFlow.Instance.ApplyVolumes(); });
            shakeSwitch.GetComponent<Button>().onClick.AddListener(() => { GameFlow.Instance.Save.shake = !GameFlow.Instance.Save.shake; ShowSwitches(); });
            flashSwitch.GetComponent<Button>().onClick.AddListener(() => { GameFlow.Instance.Save.flash = !GameFlow.Instance.Save.flash; ShowSwitches(); });
        }

        void ShowSwitches()
        {
            Turn(shakeSwitch, GameFlow.Instance.Save.shake);
            Turn(flashSwitch, GameFlow.Instance.Save.flash);
        }

        static void Turn(FleshButton button, bool on)
        {
            button.Chosen = on;
            button.Label.text = on ? "ON" : "OFF";
        }

        protected override void OnShow()
        {
            tissue.Show(GameFlow.Instance.Stage != null ? GameFlow.Instance.Stage : GameFlow.Instance.Database.stages[0]);
            masterSlider.SetValueWithoutNotify(GameFlow.Instance.Save.masterVolume);
            bgmSlider.SetValueWithoutNotify(GameFlow.Instance.Save.bgmVolume);
            sfxSlider.SetValueWithoutNotify(GameFlow.Instance.Save.sfxVolume);
            ShowSwitches();
            stats.Refresh();
        }

        protected override void OnHide() => GameFlow.Instance.Save.Save();
    }
}
