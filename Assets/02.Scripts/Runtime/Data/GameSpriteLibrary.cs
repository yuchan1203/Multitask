using UnityEngine;

namespace Multitask.Data
{
    [CreateAssetMenu(fileName = "SpriteLibrary", menuName = "Multitask/Sprite Library")]
    public sealed class GameSpriteLibrary : ScriptableObject
    {
        [SerializeField] private Sprite shootPlayer;
        [SerializeField] private Sprite shootProjectile;
        [SerializeField] private Sprite shootTarget;
        [SerializeField] private Sprite catchPlayer;
        [SerializeField] private Sprite archeryBow;
        [SerializeField] private Sprite archeryArrow;
        [SerializeField] private Sprite archeryTarget;
        [SerializeField] private Sprite balanceBall;
        [SerializeField] private Sprite balanceBar;
        [SerializeField] private Sprite enterPlayer;
        [SerializeField] private Sprite enterTarget;

        [Header("Preserved state sprites")]
        [SerializeField] private Sprite[] archeryBows = System.Array.Empty<Sprite>();
        [SerializeField] private Sprite[] enterPlayers = System.Array.Empty<Sprite>();
        [SerializeField] private Sprite[] enterTargets = System.Array.Empty<Sprite>();
        [SerializeField] private Sprite shootPlayerHit;
        [SerializeField] private Sprite shootWarning;
        [SerializeField] private Sprite flightWarning;
        [SerializeField] private Sprite jumpPlayerHit;
        [SerializeField] private Sprite laneBackground;
        [SerializeField] private Sprite lanePlayer;
        [SerializeField] private Sprite lanePlayerHit;
        [SerializeField] private Sprite gridBackground;
        [SerializeField] private Sprite dodgeWarning;

        public Sprite ShootPlayer => shootPlayer;
        public Sprite ShootProjectile => shootProjectile;
        public Sprite ShootTarget => shootTarget;
        public Sprite CatchPlayer => catchPlayer;
        public Sprite ArcheryBow => archeryBow;
        public Sprite ArcheryArrow => archeryArrow;
        public Sprite ArcheryTarget => archeryTarget;
        public Sprite BalanceBall => balanceBall;
        public Sprite BalanceBar => balanceBar;
        public Sprite EnterPlayer => enterPlayer;
        public Sprite EnterTarget => enterTarget;
        public Sprite[] ArcheryBows => archeryBows;
        public Sprite[] EnterPlayers => enterPlayers;
        public Sprite[] EnterTargets => enterTargets;
        public Sprite ShootPlayerHit => shootPlayerHit;
        public Sprite ShootWarning => shootWarning;
        public Sprite FlightWarning => flightWarning;
        public Sprite JumpPlayerHit => jumpPlayerHit;
        public Sprite LaneBackground => laneBackground;
        public Sprite LanePlayer => lanePlayer;
        public Sprite LanePlayerHit => lanePlayerHit;
        public Sprite GridBackground => gridBackground;
        public Sprite DodgeWarning => dodgeWarning;

        public int AssignedSpriteCount
        {
            get
            {
                int count = 0;
                foreach (Sprite sprite in new[] { shootPlayer, shootProjectile, shootTarget, catchPlayer,
                             archeryBow, archeryArrow, archeryTarget, balanceBall, balanceBar, enterPlayer, enterTarget })
                {
                    if (sprite != null) count++;
                }
                return count;
            }
        }

        public int AssignedStateSpriteCount => CountAssigned(archeryBows) + CountAssigned(enterPlayers) +
            CountAssigned(enterTargets) + CountAssigned(shootPlayerHit, shootWarning, flightWarning,
                jumpPlayerHit, laneBackground, lanePlayer, lanePlayerHit, gridBackground, dodgeWarning);

        public void Configure(Sprite shootPlayerSprite, Sprite shootProjectileSprite, Sprite shootTargetSprite,
            Sprite catchPlayerSprite, Sprite bowSprite, Sprite arrowSprite, Sprite archeryTargetSprite,
            Sprite ballSprite, Sprite barSprite, Sprite enterPlayerSprite, Sprite enterTargetSprite)
        {
            shootPlayer = shootPlayerSprite;
            shootProjectile = shootProjectileSprite;
            shootTarget = shootTargetSprite;
            catchPlayer = catchPlayerSprite;
            archeryBow = bowSprite;
            archeryArrow = arrowSprite;
            archeryTarget = archeryTargetSprite;
            balanceBall = ballSprite;
            balanceBar = barSprite;
            enterPlayer = enterPlayerSprite;
            enterTarget = enterTargetSprite;
        }

        public void ConfigureStateSprites(
            Sprite[] bowSprites,
            Sprite[] enterPlayerSprites,
            Sprite[] enterTargetSprites,
            Sprite shootHitSprite,
            Sprite shootWarningSprite,
            Sprite flightWarningSprite,
            Sprite jumpHitSprite,
            Sprite laneBackgroundSprite,
            Sprite lanePlayerSprite,
            Sprite lanePlayerHitSprite,
            Sprite gridBackgroundSprite,
            Sprite dodgeWarningSprite)
        {
            archeryBows = Copy(bowSprites);
            enterPlayers = Copy(enterPlayerSprites);
            enterTargets = Copy(enterTargetSprites);
            shootPlayerHit = shootHitSprite;
            shootWarning = shootWarningSprite;
            flightWarning = flightWarningSprite;
            jumpPlayerHit = jumpHitSprite;
            laneBackground = laneBackgroundSprite;
            lanePlayer = lanePlayerSprite;
            lanePlayerHit = lanePlayerHitSprite;
            gridBackground = gridBackgroundSprite;
            dodgeWarning = dodgeWarningSprite;
        }

        private static Sprite[] Copy(Sprite[] sprites) => sprites == null ? System.Array.Empty<Sprite>() : (Sprite[])sprites.Clone();

        private static int CountAssigned(params Sprite[] sprites)
        {
            if (sprites == null) return 0;
            int count = 0;
            foreach (Sprite sprite in sprites)
            {
                if (sprite != null) count++;
            }
            return count;
        }
    }
}
