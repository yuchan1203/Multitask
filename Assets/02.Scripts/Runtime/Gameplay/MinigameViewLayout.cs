using Multitask.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Root of a minigame view prefab (Assets/03.Prefabs/Minigames/*View.prefab). Holds the objects the module drives.
    /// Each family uses only the roles it needs (see the tooltips); unused roles stay empty.
    /// Positions, sizes and sprites are free to edit in the prefab; movement rules, keys and the vertical/horizontal
    /// orientation of a variant stay in code.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MinigameViewLayout : MonoBehaviour
    {
        [SerializeField] private MinigameModuleKind kind;

        [Header("공용")]
        [Tooltip("플레이어(받기는 바구니, 들어가기·칸피하기XY 포함).")]
        public Image Player;
        [Tooltip("계속 생성되는 오브젝트의 원본(비활성). 피하기 탄, 칸피하기 장애물, 날기·점프 장애물, 받기 음식, 쏘기 운석, 클릭 색종이.")]
        public Image SpawnTemplate;
        [Tooltip("배경(칸피하기 보드, 칸피하기XY 격자).")]
        public Image Background;

        [Header("가족별")]
        [Tooltip("칸피하기XY 테두리.")]
        public Image Border;
        [Tooltip("점프 바닥선.")]
        public Image Ground;
        [Tooltip("쏘기 빔 원본(비활성).")]
        public Image ShotTemplate;
        [Tooltip("양궁 표적, 들어가기 목표.")]
        public Image Target;
        [Tooltip("양궁 활.")]
        public Image Bow;
        [Tooltip("양궁 화살.")]
        public Image Arrow;
        [Tooltip("균형 막대.")]
        public Image Bar;
        [Tooltip("균형 공.")]
        public Image Ball;
        [Tooltip("클릭 버튼.")]
        public Image Button;
        [Tooltip("클릭 게이지 마스크(가로 막대).")]
        public RectTransform GaugeMask;
        [Tooltip("클릭 게이지 채움.")]
        public Image GaugeFill;
        [Tooltip("클릭 게이지 퍼센트, 들어가기 남은 시간.")]
        public TMP_Text Label;

        [Header("세로 변형 (칸피하기 W/S·↑↓)")]
        [Tooltip("세로 변형일 때 보드 크기. 보드는 90도 돌아간다.")]
        public Vector2 VerticalBackgroundSize = new(380f, 95f);
        [Tooltip("세로 변형일 때 플레이어 크기.")]
        public Vector2 VerticalPlayerSize = new(28f, 68f);

        public MinigameModuleKind Kind
        {
            get => kind;
            set => kind = value;
        }
    }
}
