using UnityEngine;

namespace Multitask.Gameplay
{
    public sealed class ClickGaugeModel
    {
        private readonly float maximum;
        private readonly float decayPerSecond;
        private readonly float gainPerPress;

        public ClickGaugeModel(float maximum = 100f, float decayPerSecond = 24f, float gainPerPress = 10f)
        {
            this.maximum = Mathf.Max(1f, maximum);
            this.decayPerSecond = Mathf.Max(0f, decayPerSecond);
            this.gainPerPress = Mathf.Max(0f, gainPerPress);
            Current = this.maximum;
        }

        public float Current { get; private set; }
        public float Normalized => Current / maximum;

        public bool Step(float deltaTime, bool pressed)
        {
            if (pressed)
            {
                Current = Mathf.Min(maximum, Current + gainPerPress);
            }
            if (deltaTime > 0f)
            {
                Current -= decayPerSecond * deltaTime;
            }
            if (Current > 0f)
            {
                return false;
            }

            Current = maximum;
            return true;
        }

        public void Reset()
        {
            Current = maximum;
        }
    }
}
