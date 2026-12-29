using UnityEngine;

namespace CellGame
{
    /// <summary>화면 목록. 한 번에 하나만 보여 준다. 뽑기, 설정창, 도감, 배너는 그 위에 겹친다.</summary>
    public class UiRoot : MonoBehaviour
    {
        [SerializeField] TitleView title;
        [SerializeField] MapView map;
        [SerializeField] HudView hud;
        [SerializeField] MaintenanceView maintenance;
        [SerializeField] ResultView result;
        [SerializeField] GachaView gacha;
        [SerializeField] PauseView pause;
        [SerializeField] CodexView codex;
        [SerializeField] BannerView banner;
        [SerializeField] ScreenFader fader;

        public TitleView Title => title;
        public MapView Map => map;
        public HudView Hud => hud;
        public MaintenanceView Maintenance => maintenance;
        public ResultView Result => result;
        public GachaView Gacha => gacha;
        public PauseView Pause => pause;
        public CodexView Codex => codex;
        public BannerView Banner => banner;
        public ScreenFader Fader => fader;

        public void ShowOnly(UiScreen screen)
        {
            foreach (var s in new UiScreen[] { title, map, hud, maintenance, result })
            {
                if (s == screen) s.Show();
                else s.Hide();
            }
        }
    }
}
