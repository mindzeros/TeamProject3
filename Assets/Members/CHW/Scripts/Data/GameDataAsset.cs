using UnityEngine;

namespace CellGame
{
    /// <summary>
    /// 모든 데이터 파일의 부모.
    /// 임시값 체크가 켜져 있으면 Inspector 위쪽에 경고가 뜬다. 값을 직접 정한 뒤 체크를 끄면 된다.
    /// </summary>
    public abstract class GameDataAsset : ScriptableObject
    {
        [Tooltip("실행 확인용으로 넣어 둔 값이면 켜져 있다. 팀에서 값을 정했으면 끈다.")]
        public bool isPlaceholder;
    }
}
