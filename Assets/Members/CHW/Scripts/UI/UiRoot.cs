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

        Vector2 _size;

        /// <summary>
        /// 모니터에 따라 도트 수가 홀수나 소수로 떨어지면 가운데에 놓인 글자가 반 칸씩 어긋나 깨진다.
        /// 화면들을 짝수 도트로 잘라 둔다. 남는 한 줄은 조직이 덮는다.
        /// </summary>
        void LateUpdate()
        {
            Vector2 size = ((RectTransform)transform).rect.size;
            if (size == _size) return;
            _size = size;
            Vector2 even = new Vector2(Mathf.Floor(size.x * 0.5f + 0.001f) * 2f, Mathf.Floor(size.y * 0.5f + 0.001f) * 2f);
            foreach (Transform child in transform)
                if (child is RectTransform r && r.anchorMin == Vector2.zero && r.anchorMax == Vector2.one)
                {
                    r.offsetMin = new Vector2(0f, size.y - even.y);
                    r.offsetMax = new Vector2(even.x - size.x, 0f);
                }
        }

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
