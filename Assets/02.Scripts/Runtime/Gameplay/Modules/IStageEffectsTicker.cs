namespace Multitask.Gameplay
{
    /// <summary>
    /// A module whose stage has picture-only upkeep that is not part of its rules: ripples and confetti fading, the
    /// floor and walls following the slot size. A run calls it from <c>Update</c> right after <c>TickGame</c>; the
    /// catalog video recorder, which drives <c>TickGame</c> directly, calls it the same way so a recording looks like play.
    /// </summary>
    public interface IStageEffectsTicker
    {
        void TickEffects(float deltaTime);
    }
}
