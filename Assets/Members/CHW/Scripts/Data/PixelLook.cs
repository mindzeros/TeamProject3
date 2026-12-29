using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 화면 전체의 도트 크기와 색 목록. 배경, 세포, 글자, UI가 모두 이 규칙을 지난다.
    /// 여기에 없는 색은 화면에 나올 수 없으므로, 새 그림을 넣어도 분위기가 어긋나지 않는다.
    /// </summary>
    [CreateAssetMenu(menuName = "세포게임/도트 화면", fileName = "PixelLook")]
    public class PixelLook : ScriptableObject
    {
        [Tooltip("화면 세로에 들어가는 도트 수. UI도 이 크기에 맞춰 배치되어 있다")] public int dotsHigh = 360;
        [Tooltip("색이 바뀌는 경계를 점무늬로 섞는 정도. 0이면 깔끔하게 끊긴다")] [Range(0f, 0.2f)] public float dither = 0f;
        [Tooltip("세포의 그늘과 배경의 그림자를 점무늬로 흩뜨린다. 끄면 색이 단계로 딱 끊긴다")] public bool dotShading = true;
        [Tooltip("현미경 렌즈처럼 화면 가장자리의 배경이 어두워지는 정도. 0이면 꺼진다. 적과 탄, UI는 어두워지지 않는다")] [Range(0f, 1f)] public float lens = 1f;
        [Tooltip("화면에 나올 수 있는 색 전부")] public List<Color> colors = new List<Color>();
    }
}
