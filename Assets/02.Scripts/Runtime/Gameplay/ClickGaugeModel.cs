using UnityEngine;

namespace Multitask.Gameplay
{
    public sealed class ClickGaugeModel
    {
        private readonly float maximum;
        private readonly float decayPerSecond;
        private readonly float gainPerPress;
        private bool hasDecayed;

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
                // The Scratch script only permits a 98 ceiling after the first drain tick.
                Current = Mathf.Min(hasDecayed ? maximum - 2f : maximum, Current + gainPerPress);
            }
            if (deltaTime > 0f)
            {
                Current -= decayPerSecond * deltaTime;
                hasDecayed = true;
            }
            if (Current > 0f)
            {
                return false;
            }

            Current = maximum;
            hasDecayed = false;
            return true;
        }

        public void Reset()
        {
            Current = maximum;
            hasDecayed = false;
        }
    }
}
