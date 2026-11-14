using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>Enter target: the player moves into a shrinking target. Prefab: EnterTargetStage.prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class EnterTargetStageLayout : MinigameStageLayout
    {
        [Header("들어가기")]
        [Tooltip("들어가기 목표.")]
        public StageSprite Target;
        [Tooltip("들어가기 플레이어 상태 그림(평소, 실패, 성공).")]
        public Sprite[] PlayerSprites = System.Array.Empty<Sprite>();
        [Tooltip("들어가기 목표 카운트다운 그림(남은 초가 많은 것부터).")]
        public Sprite[] TargetSprites = System.Array.Empty<Sprite>();
        [Tooltip("목표 위에 뜨는 남은 초 글자 색. 밝은 조명 위에서는 어두운 색을 쓴다.")]
        public Color CountdownTextColor = Color.white;

        [Header("스포트라이트 무대 연출 (비워 두면 해당 연출만 건너뛴다)")]
        [Tooltip("무대 바닥(널빤지). 슬롯 크기에 맞춰 늘어난다. 이 그림이 있어야 무대 연출(커튼·조명·꺼짐)이 켜진다.")]
        public Sprite FloorSprite;
        [Tooltip("무대 양옆 커튼. 안쪽 가장자리가 오른쪽인 그림을 쓰고 오른쪽 커튼은 뒤집어 놓는다.")]
        public Sprite CurtainSprite;
        [Tooltip("무대 앞쪽 발광 조명 줄.")]
        public Sprite FootlightSprite;
        [Tooltip("색종이 한 조각. 성공하면 색을 입혀 흩뿌린다.")]
        public Sprite ConfettiSprite;
        [Tooltip("반짝임. 조명이 켜질 때와 성공했을 때 반짝인다.")]
        public Sprite SparkleSprite;
    }
}
