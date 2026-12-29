using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>설정창. 가운데에 메뉴와 소리 크기가, 왼쪽에 지금 내 세포의 능력치가 작게 보인다.</summary>
    public class PauseView : UiScreen
    {
        [SerializeField] TissueGraphic tissue;
        [SerializeField] Button resumeButton;
        [SerializeField] Button codexButton;
        [SerializeField] Button titleButton;
        [Tooltip("배경음과 효과음을 한꺼번에 줄인다")] [SerializeField] Slider masterSlider;
        [SerializeField] Slider bgmSlider;
        [SerializeField] Slider sfxSlider;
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
        }

        protected override void OnShow()
        {
            tissue.Show(GameFlow.Instance.Stage != null ? GameFlow.Instance.Stage : GameFlow.Instance.Database.stages[0]);
            masterSlider.SetValueWithoutNotify(GameFlow.Instance.Save.masterVolume);
            bgmSlider.SetValueWithoutNotify(GameFlow.Instance.Save.bgmVolume);
            sfxSlider.SetValueWithoutNotify(GameFlow.Instance.Save.sfxVolume);
            stats.Refresh();
        }

        protected override void OnHide() => GameFlow.Instance.Save.Save();
    }
}
