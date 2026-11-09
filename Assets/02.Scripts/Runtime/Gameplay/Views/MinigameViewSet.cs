using System;
using Multitask.Data;
using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Which world stage prefab each minigame family uses. Every family is shown on a world stage rendered into its
    /// slot; a family without a prefab is built from code.
    /// </summary>
    [CreateAssetMenu(fileName = "MinigameViews", menuName = "Multitask/Minigame View Set")]
    public sealed class MinigameViewSet : ScriptableObject
    {
        [Serializable]
        public sealed class StageEntry
        {
            public MinigameModuleKind Kind;
            public MinigameStageLayout Prefab;
        }

        [Tooltip("피하기·칸피하기·칸피하기XY·점프·들어가기·클릭은 월드 무대(Stage/*Stage.prefab)를 슬롯에 비춰 보여 준다. 비어 있으면 코드 기본 무대.")]
        [SerializeField] private StageEntry[] stages = Array.Empty<StageEntry>();
        [Tooltip("날기는 월드 무대(FlightStage.prefab)를 슬롯에 비춰 보여 준다. 비우면 코드 기본 무대(새와 비행기만).")]
        [SerializeField] private FlightStageView flightStage;
        [Tooltip("받기도 월드 무대(CatchStage.prefab)를 슬롯에 비춰 보여 준다. 비우면 코드 기본 무대(바구니와 빈 과일 원본).")]
        [SerializeField] private CatchStageView catchStage;
        [Tooltip("양궁도 월드 무대(ArcheryStage.prefab)를 슬롯에 비춰 보여 준다. 비우면 코드 기본 무대(활, 화살, 과녁 하나).")]
        [SerializeField] private ArcheryStageView archeryStage;
        [Tooltip("균형도 월드 무대(BalanceStage.prefab)를 슬롯에 비춰 보여 준다. 비우면 코드 기본 무대(막대와 공).")]
        [SerializeField] private BalanceStageView balanceStage;
        [Tooltip("쏘기도 월드 무대(ShootStage.prefab)를 슬롯에 비춰 보여 준다. 비우면 코드 기본 무대(포탑, 운석, 땅 띠).")]
        [SerializeField] private ShootStageView shootStage;

        public ShootStageView ShootStage => shootStage;
        public FlightStageView FlightStage => flightStage;
        public CatchStageView CatchStage => catchStage;
        public ArcheryStageView ArcheryStage => archeryStage;
        public BalanceStageView BalanceStage => balanceStage;
        public int StageCount => stages?.Length ?? 0;

        public void SetShootStage(ShootStageView value)
        {
            shootStage = value;
        }

        public void SetBalanceStage(BalanceStageView value)
        {
            balanceStage = value;
        }

        public void SetArcheryStage(ArcheryStageView value)
        {
            archeryStage = value;
        }

        public void SetCatchStage(CatchStageView value)
        {
            catchStage = value;
        }

        public void SetFlightStage(FlightStageView value)
        {
            flightStage = value;
        }

        /// <summary>The stage prefab of one of the simple families, or null when it has none.</summary>
        public MinigameStageLayout StageFor(MinigameModuleKind kind)
        {
            if (stages == null)
            {
                return null;
            }

            foreach (StageEntry entry in stages)
            {
                if (entry != null && entry.Kind == kind && entry.Prefab != null)
                {
                    return entry.Prefab;
                }
            }

            return null;
        }

        /// <summary>Drops a family from the shared-layout list, once it has a stage view of its own.</summary>
        public void RemoveStage(MinigameModuleKind kind)
        {
            if (stages == null)
            {
                return;
            }

            var kept = new System.Collections.Generic.List<StageEntry>();
            foreach (StageEntry entry in stages)
            {
                if (entry != null && entry.Kind != kind)
                {
                    kept.Add(entry);
                }
            }

            stages = kept.ToArray();
        }

        public void SetStages(StageEntry[] value)
        {
            stages = value ?? Array.Empty<StageEntry>();
        }
    }
}
