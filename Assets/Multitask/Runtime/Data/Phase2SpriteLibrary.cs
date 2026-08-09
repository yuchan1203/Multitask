using UnityEngine;

namespace Multitask.Data
{
    [CreateAssetMenu(fileName = "SpriteLibrary", menuName = "Multitask/Sprite Library")]
    public sealed class Phase2SpriteLibrary : ScriptableObject
    {
        [SerializeField] private Sprite shootPlayer;
        [SerializeField] private Sprite shootProjectile;
        [SerializeField] private Sprite shootTarget;
        [SerializeField] private Sprite catchPlayer;
        [SerializeField] private Sprite catchItem;
        [SerializeField] private Sprite archeryBow;
        [SerializeField] private Sprite archeryArrow;
        [SerializeField] private Sprite archeryTarget;
        [SerializeField] private Sprite balanceBall;
        [SerializeField] private Sprite balanceBar;
        [SerializeField] private Sprite enterPlayer;
        [SerializeField] private Sprite enterTarget;

        public Sprite ShootPlayer => shootPlayer;
        public Sprite ShootProjectile => shootProjectile;
        public Sprite ShootTarget => shootTarget;
        public Sprite CatchPlayer => catchPlayer;
        public Sprite CatchItem => catchItem;
        public Sprite ArcheryBow => archeryBow;
        public Sprite ArcheryArrow => archeryArrow;
        public Sprite ArcheryTarget => archeryTarget;
        public Sprite BalanceBall => balanceBall;
        public Sprite BalanceBar => balanceBar;
        public Sprite EnterPlayer => enterPlayer;
        public Sprite EnterTarget => enterTarget;

        public int AssignedSpriteCount
        {
            get
            {
                int count = 0;
                foreach (Sprite sprite in new[] { shootPlayer, shootProjectile, shootTarget, catchPlayer, catchItem,
                             archeryBow, archeryArrow, archeryTarget, balanceBall, balanceBar, enterPlayer, enterTarget })
                {
                    if (sprite != null) count++;
                }
                return count;
            }
        }

        public void Configure(Sprite shootPlayerSprite, Sprite shootProjectileSprite, Sprite shootTargetSprite,
            Sprite catchPlayerSprite, Sprite catchItemSprite, Sprite bowSprite, Sprite arrowSprite, Sprite archeryTargetSprite,
            Sprite ballSprite, Sprite barSprite, Sprite enterPlayerSprite, Sprite enterTargetSprite)
        {
            shootPlayer = shootPlayerSprite;
            shootProjectile = shootProjectileSprite;
            shootTarget = shootTargetSprite;
            catchPlayer = catchPlayerSprite;
            catchItem = catchItemSprite;
            archeryBow = bowSprite;
            archeryArrow = arrowSprite;
            archeryTarget = archeryTargetSprite;
            balanceBall = ballSprite;
            balanceBar = barSprite;
            enterPlayer = enterPlayerSprite;
            enterTarget = enterTargetSprite;
        }
    }
}
