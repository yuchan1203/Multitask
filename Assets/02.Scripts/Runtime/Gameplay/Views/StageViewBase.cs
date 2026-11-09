using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>
    /// What every world stage prefab root has in common: the camera that is shown in the slot and the sprite material.
    /// The simple families derive through <see cref="MinigameStageLayout"/>; flight, catch, archery, balance and shoot
    /// derive directly and add their own pictures, effects and tuning.
    /// </summary>
    [DisallowMultipleComponent]
    public abstract class StageViewBase : MonoBehaviour
    {
        [Header("무대")]
        [Tooltip("이 무대를 비추는 카메라. 호스트가 RenderTexture에 연결한다.")]
        public Camera StageCamera;
        [Tooltip("스프라이트 머티리얼(없으면 기본).")]
        public Material SpriteMaterial;
    }
}
