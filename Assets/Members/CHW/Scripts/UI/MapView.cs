using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CellGame
{
    /// <summary>
    /// 다음 맵 고르기. 왼쪽에는 갈 수 있는 맵이 막 하나씩으로 놓이고, 오른쪽에는 올려 둔 맵이 크게 펼쳐진다:
    /// 보스 이름과 모습, 맵 특징이 벌어지는 장면, 나오는 적. 고르면 그 조직이 화면을 덮는다.
    /// </summary>
    public class MapView : UiScreen
    {
        [Tooltip("오른쪽에 펼쳐지는 조직")] [SerializeField] TissueGraphic tissue;
        [Tooltip("보스 둘레만 남기고 조직을 어둠으로 녹이는 그늘")] [SerializeField] DotPicture shade;
        [SerializeField] StageRegion[] regions;
        [Tooltip("몇 번째 맵인지")] [SerializeField] DotPicture steps;

        [Header("보고 있는 맵")]
        [SerializeField] Text bossName;
        [SerializeField] CellPortrait boss;
        [Tooltip("맵 특징이 벌어지는 장면. 이름은 적지 않는다")] [SerializeField] DotPicture scene;
        [Tooltip("장면이 없는 특징일 때만 보인다")] [SerializeField] Image traitIcon;
        [SerializeField] DotPicture foes;

        [Header("자리")]
        [Tooltip("막 사이의 거리 (도트)")] [SerializeField] float gap = 98f;
        [Tooltip("막들의 가운데 높이 (도트)")] [SerializeField] float middle = 186f;

        [Tooltip("조직이 보이는 둥근 자리. 화면 가운데에서 잰 중심과, 다 어두워지는 반지름 (도트)")] [SerializeField] Rect glow = new Rect(140f, -26f, 196f, 158f);

        readonly List<EnemyData> _kinds = new List<EnemyData>();
        StageRegion _shown;
        int _count;
        bool _taken;
        float _grow, _time, _wait;

        List<StageData> Choices => GameFlow.Instance.Run.stageChoices;

        protected override void OnShow()
        {
            _taken = false;
            _grow = 0f;
            _shown = null;
            _count = Mathf.Min(regions.Length, Choices.Count);
            for (int i = 0; i < regions.Length; i++)
            {
                regions[i].gameObject.SetActive(i < _count);
                if (i < _count) regions[i].Bind(Choices[i], middle + (i - (_count - 1) * 0.5f) * gap, Look, Take);
            }

            int total = GameFlow.Instance.Database.config.stagesPerRun;
            var c = steps.Begin();
            FleshSigns.Steps(c, c.Left + 8f + (total - 1) * 7.5f, 0f, total, GameFlow.Instance.Run.cleared.Count);
            steps.End();
            steps.gameObject.SetActive(true);
            Darken(0f);
            if (_count > 0) Turn(regions[0]);
        }

        void Look(StageRegion region)
        {
            if (_taken || region == _shown) return;
            Feel.Instance.Ui(FeelEvent.UiHover, 0.9f + System.Array.IndexOf(regions, region) * 0.1f);
            Turn(region);
        }

        /// <summary>오른쪽을 이 맵으로 바꾼다.</summary>
        void Turn(StageRegion region)
        {
            _shown = region;
            foreach (var r in regions) r.Chosen = r == region;
            var stage = region.Stage;
            tissue.Show(stage);
            bossName.text = stage.boss != null ? stage.boss.displayName : "";
            boss.Show(stage.boss != null ? stage.boss.look : null);
            boss.Alive = true;
            boss.rectTransform.DOKill(true);
            boss.rectTransform.DOPunchScale(Vector3.one * 0.08f, 0.3f, 4).SetUpdate(true).SetLink(boss.gameObject);

            // 거대한 적일수록 앞에 둔다
            _kinds.Clear();
            foreach (var round in stage.rounds)
                foreach (var s in round.spawns)
                    if (s.enemy != null && !_kinds.Contains(s.enemy)) _kinds.Add(s.enemy);
            _kinds.Sort((a, b) => b.playerSizeRatio.y.CompareTo(a.playerSizeRatio.y));
            _time = _wait = 0f;
            Paint();
        }

        void Paint()
        {
            var stage = _shown.Stage;
            var c = foes.Begin();
            int n = Mathf.Min(4, _kinds.Count);
            for (int i = 0; i < n; i++)
                CellSprite.Draw(c, _kinds[i].look, (i - (n - 1) * 0.5f) * 32f, 0f, _kinds[i].giant ? 13f : 10f, new CellSprite.Pose { time = 0.6f + i + _time, phase = i });
            foes.End();

            c = scene.Begin();
            bool drawn = stage.trait != null && TraitScene.Draw(c, stage.trait, GameFlow.Instance.Database.sceneCast, _time, true);
            scene.End();
            traitIcon.enabled = !drawn && stage.trait != null && stage.trait.icon != null;
            if (traitIcon.enabled) traitIcon.sprite = stage.trait.icon;
        }

        void Update()
        {
            if (_shown == null) return;
            float dt = Time.unscaledDeltaTime;
            tissue.Stir(0, dt, 0f);
            _time += dt;
            _wait -= dt;
            if (_wait > 0f) return;
            _wait = 1f / 30f;
            Paint();
            if (!_taken || _grow >= 1f) return;
            _grow = Mathf.Min(1f, _grow + 1f / 30f / 0.4f);
            Darken(_grow);
        }

        /// <param name="open">1이면 그늘이 다 걷혀 조직이 화면을 덮는다</param>
        void Darken(float open)
        {
            var c = shade.Begin();
            float away = DotCanvas.Smooth(open) * 6f;
            for (int j = c.Top; j <= c.Bottom; j++)
            {
                float v = (j + 0.5f - glow.y) / glow.height;
                for (int i = c.Left; i <= c.Right; i++)
                {
                    float u = (i + 0.5f - glow.x) / glow.width, level = (Mathf.Sqrt(u * u + v * v) - 0.5f) * 2f;
                    if (level - away > DotCanvas.Gate(i, j)) c.Px(i, j, 0);
                }
            }
            shade.End();
        }

        void Take(StageRegion region)
        {
            if (_taken) return;
            if (region != _shown) Turn(region);
            _taken = true;
            steps.gameObject.SetActive(false);
            foreach (var r in regions) if (r != region) r.gameObject.SetActive(false);
            Feel.Instance.Ui(FeelEvent.NodeBuy, 0.8f);
            GameFlow.Instance.EnterStage(region.Stage);
        }
    }
}
