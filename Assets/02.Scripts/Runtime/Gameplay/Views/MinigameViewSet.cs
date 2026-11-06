using System;
using Multitask.Data;
using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>Which view prefab each minigame family uses. A family without a prefab is built from code.</summary>
    [CreateAssetMenu(fileName = "MinigameViews", menuName = "Multitask/Minigame View Set")]
    public sealed class MinigameViewSet : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public MinigameModuleKind Kind;
            public MinigameViewLayout Prefab;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        [Tooltip("날기는 UI가 아니라 월드 무대(FlightStage.prefab)를 슬롯에 비춰 보여 준다. 비우면 코드 기본 무대(새와 비행기만).")]
        [SerializeField] private FlightStageView flightStage;
        [Tooltip("받기도 월드 무대(CatchStage.prefab)를 슬롯에 비춰 보여 준다. 비우면 코드 기본 무대(바구니와 빈 과일 원본).")]
        [SerializeField] private CatchStageView catchStage;
        [Tooltip("양궁도 월드 무대(ArcheryStage.prefab)를 슬롯에 비춰 보여 준다. 비우면 코드 기본 무대(활, 화살, 과녁 하나).")]
        [SerializeField] private ArcheryStageView archeryStage;
        [Tooltip("균형도 월드 무대(BalanceStage.prefab)를 슬롯에 비춰 보여 준다. 비우면 코드 기본 무대(막대와 공).")]
        [SerializeField] private BalanceStageView balanceStage;

        public FlightStageView FlightStage => flightStage;
        public CatchStageView CatchStage => catchStage;
        public ArcheryStageView ArcheryStage => archeryStage;
        public BalanceStageView BalanceStage => balanceStage;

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

        public int Count => entries?.Length ?? 0;

        public MinigameViewLayout PrefabFor(MinigameModuleKind kind)
        {
            if (entries == null)
            {
                return null;
            }

            foreach (Entry entry in entries)
            {
                if (entry != null && entry.Kind == kind && entry.Prefab != null)
                {
                    return entry.Prefab;
                }
            }

            return null;
        }

        public void SetEntries(Entry[] value)
        {
            entries = value ?? Array.Empty<Entry>();
        }
    }
}
