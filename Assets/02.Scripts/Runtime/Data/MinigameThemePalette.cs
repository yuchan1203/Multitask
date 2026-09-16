using UnityEngine;

namespace Multitask.Data
{
    [CreateAssetMenu(fileName = "MinigameThemePalette", menuName = "Multitask/Minigame Theme Palette")]
    public sealed class MinigameThemePalette : ScriptableObject
    {
        [Header("피하기")]
        [Tooltip("슬롯 배경. 색 칸을 눌러 HEX를 입력할 수 있습니다. 기본 #1C4D9C")]
        [SerializeField, ColorUsage(false)] private Color dodge = Hex(0x1C4D9CFF);

        [Header("클릭")]
        [Tooltip("기본 #156B8C")]
        [SerializeField, ColorUsage(false)] private Color click = Hex(0x156B8CFF);

        [Header("칸피하기")]
        [Tooltip("기본 #8C2766")]
        [SerializeField, ColorUsage(false)] private Color laneDodge = Hex(0x8C2766FF);

        [Header("칸피하기XY")]
        [Tooltip("기본 #6B2B87")]
        [SerializeField, ColorUsage(false)] private Color gridDodge = Hex(0x6B2B87FF);

        [Header("날기")]
        [Tooltip("기본 #352987")]
        [SerializeField, ColorUsage(false)] private Color flight = Hex(0x352987FF);

        [Header("점프")]
        [Tooltip("기본 #636642")]
        [SerializeField, ColorUsage(false)] private Color jump = Hex(0x636642FF);

        [Header("쏘기")]
        [Tooltip("기본 #8F7A1C")]
        [SerializeField, ColorUsage(false)] private Color shoot = Hex(0x8F7A1CFF);

        [Header("받기")]
        [Tooltip("기본 #197A38")]
        [SerializeField, ColorUsage(false)] private Color catchGame = Hex(0x197A38FF);

        [Header("양궁")]
        [Tooltip("기본 #B8631C")]
        [SerializeField, ColorUsage(false)] private Color archery = Hex(0xB8631CFF);

        [Header("균형")]
        [Tooltip("기본 #216B59")]
        [SerializeField, ColorUsage(false)] private Color balance = Hex(0x216B59FF);

        [Header("들어가기")]
        [Tooltip("기본 #457A22")]
        [SerializeField, ColorUsage(false)] private Color enterTarget = Hex(0x457A22FF);

        public Color ColorFor(MinigameModuleKind kind)
        {
            return kind switch
            {
                MinigameModuleKind.Dodge => dodge,
                MinigameModuleKind.ClickGauge => click,
                MinigameModuleKind.LaneDodge => laneDodge,
                MinigameModuleKind.GridDodge => gridDodge,
                MinigameModuleKind.Flight => flight,
                MinigameModuleKind.Jump => jump,
                MinigameModuleKind.Shoot => shoot,
                MinigameModuleKind.Catch => catchGame,
                MinigameModuleKind.Archery => archery,
                MinigameModuleKind.Balance => balance,
                MinigameModuleKind.EnterTarget => enterTarget,
                _ => Hex(0x17243CFF)
            };
        }

        private static Color Hex(uint rgba)
        {
            return new Color32((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);
        }
    }
}
