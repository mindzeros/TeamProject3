using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>설정창. 왼쪽에는 지금 내 세포의 능력치가 보인다.</summary>
    public class PauseView : UiScreen
    {
        [SerializeField] TissueGraphic tissue;
        [SerializeField] Button resumeButton;
        [SerializeField] Button codexButton;
        [SerializeField] Button titleButton;
        [SerializeField] Slider bgmSlider;
        [SerializeField] Slider sfxSlider;
        [SerializeField] StatsPanel stats;

        protected override void Awake()
        {
            base.Awake();
            resumeButton.onClick.AddListener(() => GameFlow.Instance.TogglePause());
            codexButton.onClick.AddListener(() => GameFlow.Instance.OpenCodex());
            titleButton.onClick.AddListener(() => GameFlow.Instance.GoToTitle());
            bgmSlider.onValueChanged.AddListener(v => { GameFlow.Instance.Save.bgmVolume = v; GameFlow.Instance.ApplyVolumes(); });
            sfxSlider.onValueChanged.AddListener(v => { GameFlow.Instance.Save.sfxVolume = v; GameFlow.Instance.ApplyVolumes(); });
        }

        protected override void OnShow()
        {
            tissue.Show(GameFlow.Instance.Stage != null ? GameFlow.Instance.Stage : GameFlow.Instance.Database.stages[0]);
            bgmSlider.SetValueWithoutNotify(GameFlow.Instance.Save.bgmVolume);
            sfxSlider.SetValueWithoutNotify(GameFlow.Instance.Save.sfxVolume);
            stats.Refresh();
        }

        protected override void OnHide() => GameFlow.Instance.Save.Save();
    }
}
