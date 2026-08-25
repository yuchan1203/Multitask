using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>
    /// Slow diagonal UV scroll for the menu zigzag tile. Session/in-game screens do not use this.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuZigzagMotion : MonoBehaviour
    {
        private const float UvSpan = 7f;
        private const float ScrollSpeed = 0.045f;

        private RawImage image;
        private float offset;

        public void Bind(RawImage target)
        {
            image = target;
            Apply(0f);
        }

        private void Update()
        {
            if (image == null)
            {
                return;
            }

            offset += ScrollSpeed * Time.unscaledDeltaTime;
            Apply(offset);
        }

        private void Apply(float value)
        {
            if (image == null)
            {
                return;
            }

            image.uvRect = new Rect(value, value * 0.55f, UvSpan, UvSpan);
        }
    }
}
