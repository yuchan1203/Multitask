using System;
using UnityEngine;

namespace Multitask.Data
{
    [CreateAssetMenu(fileName = "Catalog", menuName = "Multitask/Catalog Definition")]
    public sealed class CatalogDefinition : ScriptableObject
    {
        public const int RequiredPageCount = 11;

        [Serializable]
        public sealed class Page
        {
            [SerializeField] private string familyName = string.Empty;
            [SerializeField, Tooltip("연습 모드가 이 페이지에서 고를 미니게임 가족 ID (Variants의 familyId).")]
            private string familyId = string.Empty;
            [SerializeField, TextArea(8, 18), Tooltip("{ACTION_KEYS}는 설정에서 고른 동작 A/B 키 이름으로 바뀝니다.")]
            private string description = string.Empty;

            public string FamilyName => familyName;
            public string FamilyId => familyId ?? string.Empty;
            public string Description => description ?? string.Empty;
        }

        [SerializeField] private Page[] pages = Array.Empty<Page>();

        public int PageCount => pages?.Length ?? 0;

        public string GetDescription(int index)
        {
            if (pages == null || (uint)index >= (uint)pages.Length || pages[index] == null)
            {
                return string.Empty;
            }

            return pages[index].Description;
        }

        public string GetFamilyId(int index)
        {
            if (pages == null || (uint)index >= (uint)pages.Length || pages[index] == null)
            {
                return string.Empty;
            }

            return pages[index].FamilyId;
        }

        public string GetFamilyName(int index)
        {
            if (pages == null || (uint)index >= (uint)pages.Length || pages[index] == null)
            {
                return string.Empty;
            }

            return pages[index].FamilyName;
        }
    }
}
