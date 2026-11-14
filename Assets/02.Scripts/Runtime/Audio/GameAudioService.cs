using System;
using System.Collections;
using System.Collections.Generic;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Data;
using Multitask.Events;
using UnityEngine;

namespace Multitask.Audio
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class GameAudioService : MonoBehaviour
    {
        [Header("Background Music")]
        [SerializeField] private AudioClip mainMusic;
        [SerializeField] private AudioClip veryEasyMusic;
        [SerializeField] private AudioClip easyMusic;
        [SerializeField] private AudioClip normalMusic;
        [SerializeField] private AudioClip hardMusic;
        [SerializeField] private AudioClip veryHardMusic;
        [SerializeField] private AudioClip hiddenMusic;

        [Header("Gameplay Effects")]
        [SerializeField] private AudioClip missionSuccessClip;
        [SerializeField] private AudioClip stageClearClip;
        [SerializeField] private AudioClip stageFailClip;

        [Header("Interface Effects")]
        [SerializeField] private AudioClip catalogPageClip;
        [SerializeField] private AudioClip screenTransitionClip;
        [SerializeField] private AudioClip timerWarningClip;
        [SerializeField] private AudioClip bindFailClip;
        [SerializeField] private AudioClip flightFlapClip;
        [SerializeField] private AudioClip flightPlaneClip;
        [SerializeField] private AudioClip flightHitClip;
        [SerializeField] private AudioClip fruitSpawnClip;
        [SerializeField] private AudioClip fruitCatchClip;
        [SerializeField] private AudioClip catchMissClip;
        [SerializeField] private AudioClip archeryChargeClip;
        [SerializeField] private AudioClip archeryReleaseClip;
        [SerializeField] private AudioClip archeryHitClip;
        [SerializeField] private AudioClip archeryBullseyeClip;
        [SerializeField] private AudioClip archeryRespawnClip;
        [SerializeField] private AudioClip archeryMissClip;
        [SerializeField] private AudioClip balanceRollClip;
        [SerializeField] private AudioClip balanceFallClip;
        [SerializeField] private AudioClip balanceRespawnClip;
        [SerializeField] private AudioClip balanceStableClip;

        [Header("Shoot Effects")]
        [SerializeField] private AudioClip shootCannonClip;
        [SerializeField] private AudioClip shootWarningClip;
        [Tooltip("Break sounds of one meteor; one is picked at random each time so the sound does not repeat.")]
        [SerializeField] private AudioClip[] shootMeteorBreakClips = Array.Empty<AudioClip>();
        [SerializeField] private AudioClip shootTurretHitClip;
        [SerializeField] private AudioClip shootGroundImpactClip;
        [SerializeField] private AudioClip shootTurretDeployClip;
        [SerializeField] private AudioClip shootMeteorWhooshClip;

        [Header("Jump Effects")]
        [SerializeField] private AudioClip jumpTakeoffClip;
        [SerializeField] private AudioClip jumpLandClip;
        [SerializeField] private AudioClip jumpHurdleHitClip;
        [SerializeField] private AudioClip jumpCoinClip;

        [Header("Click (Campfire) Effects")]
        [Tooltip("A short puff of the bellows on every press.")]
        [SerializeField] private AudioClip clickBellowsClip;
        [Tooltip("Campfire crackle loop; louder and higher while the fire is big.")]
        [SerializeField] private AudioClip clickFireLoopClip;
        [Tooltip("Sputtering embers loop, only while the fire is about to go out.")]
        [SerializeField] private AudioClip clickDyingLoopClip;
        [SerializeField] private AudioClip clickExtinguishClip;
        [SerializeField] private AudioClip clickRelightClip;
        [Tooltip("The fire flaring up when it climbs back into a blaze.")]
        [SerializeField] private AudioClip clickRoarClip;

        [Header("Grid Dodge (Pool) Effects")]
        [Tooltip("Hopping to the next cell.")]
        [SerializeField] private AudioClip gridMoveClip;
        [Tooltip("A fin starts swimming in from the pool edge; plays while it is still out of sight.")]
        [SerializeField] private AudioClip gridFinWarningClip;
        [Tooltip("A fin slips past the player's neighbouring row or column.")]
        [SerializeField] private AudioClip gridNearMissClip;
        [Tooltip("The swim ring is bitten.")]
        [SerializeField] private AudioClip gridHitClip;

        [Header("Lane Dodge (Castle) Effects")]
        [Tooltip("An armored step to the next lane.")]
        [SerializeField] private AudioClip laneMoveClip;
        [Tooltip("A crossbow being cranked while the loophole blinks red.")]
        [SerializeField] private AudioClip laneArrowWarningClip;
        [Tooltip("An arrow whizzes past the neighbouring lane.")]
        [SerializeField] private AudioClip laneNearMissClip;
        [Tooltip("An arrow thunks into the shield.")]
        [SerializeField] private AudioClip laneHitClip;
        [Tooltip("An arrow sticks in the far wall.")]
        [SerializeField] private AudioClip laneArrowStickClip;

        [Header("Enter Target (Spotlight Stage) Effects")]
        [Tooltip("The spotlight switching on where the zone appears.")]
        [SerializeField] private AudioClip enterSpotlightOnClip;
        [Tooltip("Applause when the actor steps into the light.")]
        [SerializeField] private AudioClip enterApplauseClip;
        [Tooltip("The lights going out when the time runs out.")]
        [SerializeField] private AudioClip enterLightsOutClip;
        [Tooltip("The bulb flickering in the last moments.")]
        [SerializeField] private AudioClip enterFlickerClip;

        [Header("Dodge (Road) Effects")]
        [Tooltip("A car honks as its headlights flash.")]
        [SerializeField] private AudioClip dodgeCarHornClip;
        [Tooltip("A truck honks as its headlights flash.")]
        [SerializeField] private AudioClip dodgeTruckHornClip;
        [Tooltip("A vehicle whooshes past close to the chicken.")]
        [SerializeField] private AudioClip dodgeNearMissClip;
        [Tooltip("The chicken is run into.")]
        [SerializeField] private AudioClip dodgeHitClip;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.32f;
        [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.65f;
        [SerializeField, Min(0f)] private float musicFadeOutSeconds = 0.35f;
        [SerializeField, Min(0f)] private float musicFadeInSeconds = 0.45f;

        [Header("Intro Tail")]
        [Tooltip("Where the intro video ends in the symbol music. The first main menu carries on from here.")]
        [SerializeField, Min(0f)] private float introTailStartSeconds = 8.6f;
        [Tooltip("When the symbol music runs out on the first main menu: fade in the main theme (on) or stay silent (off).")]
        [SerializeField] private bool mainMusicAfterIntroTail = true;

        private readonly List<IDisposable> subscriptions = new();
        private AudioSource effectsSource;
        private AudioSource musicSource;
        private AudioSource outcomeSource;
        private AudioSource chargeSource;
        private AudioSource rollSource;
        private AudioSource fireSource;
        private AudioSource dyingSource;
        private MultitaskBootstrap bootstrap;
        private Coroutine musicFadeRoutine;
        private GameSettingsService settings;
        private bool settingsHooked;
        private bool musicPaused;
        private bool timerWarningPlayed;
        private bool introTailActive;
        private bool introTailHeard;
        private bool destroyed;

        public AudioClip MainMusic => mainMusic;
        public AudioClip VeryEasyMusic => veryEasyMusic;
        public AudioClip EasyMusic => easyMusic;
        public AudioClip NormalMusic => normalMusic;
        public AudioClip HardMusic => hardMusic;
        public AudioClip VeryHardMusic => veryHardMusic;
        public AudioClip HiddenMusic => hiddenMusic;
        public AudioClip MissionSuccessClip => missionSuccessClip;
        public AudioClip StageClearClip => stageClearClip;
        public AudioClip StageFailClip => stageFailClip;
        public AudioClip CatalogPageClip => catalogPageClip;
        public AudioClip ScreenTransitionClip => screenTransitionClip;
        public AudioClip TimerWarningClip => timerWarningClip;
        public AudioClip BindFailClip => bindFailClip;
        public AudioClip FlightFlapClip => flightFlapClip;
        public AudioClip FlightPlaneClip => flightPlaneClip;
        public AudioClip FlightHitClip => flightHitClip;
        public AudioClip FruitSpawnClip => fruitSpawnClip;
        public AudioClip FruitCatchClip => fruitCatchClip;
        public AudioClip CatchMissClip => catchMissClip;
        public AudioClip ArcheryChargeClip => archeryChargeClip;
        public AudioClip ArcheryReleaseClip => archeryReleaseClip;
        public AudioClip ArcheryHitClip => archeryHitClip;
        public AudioClip ArcheryBullseyeClip => archeryBullseyeClip;
        public AudioClip ArcheryRespawnClip => archeryRespawnClip;
        public AudioClip ArcheryMissClip => archeryMissClip;
        public AudioClip BalanceRollClip => balanceRollClip;
        public AudioClip BalanceFallClip => balanceFallClip;
        public AudioClip BalanceRespawnClip => balanceRespawnClip;
        public AudioClip BalanceStableClip => balanceStableClip;
        public AudioClip ShootCannonClip => shootCannonClip;
        public AudioClip ShootWarningClip => shootWarningClip;
        public IReadOnlyList<AudioClip> ShootMeteorBreakClips => shootMeteorBreakClips;
        public AudioClip ShootTurretHitClip => shootTurretHitClip;
        public AudioClip ShootGroundImpactClip => shootGroundImpactClip;
        public AudioClip ShootTurretDeployClip => shootTurretDeployClip;
        public AudioClip ShootMeteorWhooshClip => shootMeteorWhooshClip;
        public AudioClip JumpTakeoffClip => jumpTakeoffClip;
        public AudioClip JumpLandClip => jumpLandClip;
        public AudioClip JumpHurdleHitClip => jumpHurdleHitClip;
        public AudioClip JumpCoinClip => jumpCoinClip;
        public AudioClip ClickBellowsClip => clickBellowsClip;
        public AudioClip ClickFireLoopClip => clickFireLoopClip;
        public AudioClip ClickDyingLoopClip => clickDyingLoopClip;
        public AudioClip ClickExtinguishClip => clickExtinguishClip;
        public AudioClip ClickRelightClip => clickRelightClip;
        public AudioClip ClickRoarClip => clickRoarClip;
        public AudioClip GridMoveClip => gridMoveClip;
        public AudioClip GridFinWarningClip => gridFinWarningClip;
        public AudioClip GridNearMissClip => gridNearMissClip;
        public AudioClip GridHitClip => gridHitClip;
        public AudioClip LaneMoveClip => laneMoveClip;
        public AudioClip LaneArrowWarningClip => laneArrowWarningClip;
        public AudioClip LaneNearMissClip => laneNearMissClip;
        public AudioClip LaneHitClip => laneHitClip;
        public AudioClip LaneArrowStickClip => laneArrowStickClip;
        public AudioClip EnterSpotlightOnClip => enterSpotlightOnClip;
        public AudioClip EnterApplauseClip => enterApplauseClip;
        public AudioClip EnterLightsOutClip => enterLightsOutClip;
        public AudioClip EnterFlickerClip => enterFlickerClip;
        public AudioClip DodgeCarHornClip => dodgeCarHornClip;
        public AudioClip DodgeTruckHornClip => dodgeTruckHornClip;
        public AudioClip DodgeNearMissClip => dodgeNearMissClip;
        public AudioClip DodgeHitClip => dodgeHitClip;
        public AudioClip CurrentMusic => musicSource != null ? musicSource.clip : null;
        public bool IsMusicPlaying => musicSource != null && musicSource.isPlaying;
        public bool IsMusicPaused => musicPaused;
        public bool IsOutcomePlaying => outcomeSource != null && outcomeSource.isPlaying;
        public float MusicPlaybackTime => musicSource != null ? musicSource.time : 0f;
        public float CurrentMusicVolume => musicSource != null ? musicSource.volume : 0f;
        public float TargetMusicVolume => MusicLevel;
        public float MusicFadeOutSeconds => musicFadeOutSeconds;
        public float MusicFadeInSeconds => musicFadeInSeconds;
        public float IntroTailStartSeconds => introTailStartSeconds;
        /// <summary>True while the first main menu plays the rest of the symbol music (once per launch).</summary>
        public bool IsIntroTailActive => introTailActive;
        public bool IsMusicLooping => musicSource != null && musicSource.loop;
        public int AssignedMusicCount => CountAssigned(
            mainMusic, veryEasyMusic, easyMusic, normalMusic, hardMusic, veryHardMusic, hiddenMusic);
        /// <summary>The effects shared by every game: session result, menu and warning sounds.</summary>
        public int AssignedSharedEffectCount => CountAssigned(
            missionSuccessClip, stageClearClip, stageFailClip, catalogPageClip, screenTransitionClip, timerWarningClip, bindFailClip);

        private void Awake()
        {
            AudioSource[] sources = GetComponents<AudioSource>();
            effectsSource = sources.Length > 0 ? sources[0] : gameObject.AddComponent<AudioSource>();
            musicSource = sources.Length > 1 ? sources[1] : gameObject.AddComponent<AudioSource>();
            outcomeSource = sources.Length > 2 ? sources[2] : gameObject.AddComponent<AudioSource>();
            ConfigureSource(effectsSource, false, EffectsLevel);
            ConfigureSource(musicSource, true, MusicLevel);
            ConfigureSource(outcomeSource, false, EffectsLevel);
            if (Settings != null && !settingsHooked)
            {
                Settings.Changed += RefreshMusicLevel;
                settingsHooked = true;
            }
        }

        private void OnDestroy()
        {
            destroyed = true;
            if (settingsHooked && Settings != null) Settings.Changed -= RefreshMusicLevel;
            Unbind();
        }

        public void Bind(MultitaskBootstrap owner)
        {
            if (bootstrap == owner)
            {
                return;
            }

            Unbind();
            bootstrap = owner;
            if (bootstrap == null)
            {
                return;
            }

            bootstrap.AppFlow.StateChanged += HandleStateChanged;
            subscriptions.Add(bootstrap.Events.Subscribe(GameEventType.SessionSucceeded, _ => PlayStageClear()));
            subscriptions.Add(bootstrap.Events.Subscribe(GameEventType.SessionFailed, _ => PlayStageFail()));
            ApplyMusicForState(bootstrap.AppFlow.CurrentState);
        }

        public void Unbind()
        {
            if (bootstrap?.AppFlow != null)
            {
                bootstrap.AppFlow.StateChanged -= HandleStateChanged;
            }

            foreach (IDisposable subscription in subscriptions)
            {
                subscription.Dispose();
            }
            subscriptions.Clear();
            bootstrap = null;
        }

        public AudioClip MusicForDifficulty(DifficultyDefinition difficulty)
        {
            if (difficulty == null)
            {
                return null;
            }
            return difficulty.SourceId switch
            {
                1 => veryEasyMusic,
                2 => easyMusic,
                3 => normalMusic,
                4 => hardMusic,
                5 => veryHardMusic,
                6 => hiddenMusic,
                _ => normalMusic
            };
        }

        public void PlayMissionSuccess() => PlayEffect(missionSuccessClip, 0.72f);
        public void PlayStageClear() => PlayOutcome(stageClearClip, 0.92f);
        public void PlayStageFail() => PlayOutcome(stageFailClip, 0.72f);
        public void PlayCatalogPage() => PlayEffect(catalogPageClip, 0.72f);
        public void PlayScreenTransition() => PlayEffect(screenTransitionClip, 0.34f);
        public void PlayTimerWarning() => PlayEffect(timerWarningClip, 0.62f);
        public void PlayBindFail() => PlayEffect(bindFailClip, 0.78f);
        public void PlayFlightFlap() => PlayEffect(flightFlapClip, 0.5f);
        public void PlayFlightPlane() => PlayEffect(flightPlaneClip, 0.5f);
        /// <summary>Plays a rising draw-the-bow loop while charging; call every frame with the charge 0..1.</summary>
        public void SetArcheryCharge(float charge01)
        {
            if (archeryChargeClip == null)
            {
                return;
            }

            if (!EnsureSources()) return;
            if (chargeSource == null)
            {
                chargeSource = gameObject.AddComponent<AudioSource>();
                ConfigureSource(chargeSource, true, 0f);
                chargeSource.clip = archeryChargeClip;
            }

            if (charge01 <= 0f)
            {
                if (chargeSource.isPlaying) chargeSource.Stop();
                return;
            }

            if (!chargeSource.isPlaying) chargeSource.Play();
            chargeSource.pitch = Mathf.Lerp(0.8f, 1.7f, Mathf.Clamp01(charge01));
            chargeSource.volume = EffectsLevel * 0.45f;
        }

        /// <summary>A rolling rumble loop whose volume and pitch follow the ball's speed 0..1; 0 stops it.</summary>
        public void SetBalanceRoll(float speed01)
        {
            if (balanceRollClip == null)
            {
                return;
            }

            if (!EnsureSources()) return;
            if (rollSource == null)
            {
                rollSource = gameObject.AddComponent<AudioSource>();
                ConfigureSource(rollSource, true, 0f);
                rollSource.clip = balanceRollClip;
            }

            if (speed01 <= 0.02f)
            {
                if (rollSource.isPlaying) rollSource.Stop();
                return;
            }

            if (!rollSource.isPlaying) rollSource.Play();
            rollSource.pitch = Mathf.Lerp(0.85f, 1.5f, Mathf.Clamp01(speed01));
            rollSource.volume = EffectsLevel * Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(speed01));
        }

        public void PlayBalanceFall() => PlayEffect(balanceFallClip, 0.7f);
        public void PlayBalanceRespawn() => PlayEffect(balanceRespawnClip, 0.9f);
        public void PlayBalanceStable() => PlayEffect(balanceStableClip, 1f);
        public void PlayArcheryRelease(float power01) => PlayEffect(archeryReleaseClip, 0.6f, Mathf.Lerp(0.9f, 1.3f, Mathf.Clamp01(power01)));
        public void PlayArcheryHit(int points)
        {
            if (points >= 10)
            {
                PlayEffect(archeryBullseyeClip, 0.85f);
                return;
            }

            PlayEffect(archeryHitClip, 0.7f, Mathf.Lerp(0.85f, 1.2f, points / 10f));
        }

        public void PlayArcheryRespawn() => PlayEffect(archeryRespawnClip, 0.4f);
        public void PlayArcheryMiss() => PlayEffect(archeryMissClip, 0.42f);
        public void PlayFruitCatch() => PlayEffect(fruitCatchClip, 0.6f);
        public void PlayFruitSpawn() => PlayEffect(fruitSpawnClip, 0.5f);
        public void PlayCatchMiss() => PlayEffect(catchMissClip, 0.42f);
        public void PlayFlightHit() => PlayEffect(flightHitClip, 0.6f);

        public void PlayShootCannon() => PlayEffect(shootCannonClip, 0.35f);
        public void PlayShootWarning() => PlayEffect(shootWarningClip, 0.5f);
        public void PlayShootTurretHit() => PlayEffect(shootTurretHitClip, 0.7f);
        public void PlayShootGroundImpact() => PlayEffect(shootGroundImpactClip, 0.8f);
        public void PlayShootDeploy() => PlayEffect(shootTurretDeployClip, 0.45f);
        /// <summary>The meteor starts to fall.</summary>
        public void PlayShootMeteorWhoosh() => PlayEffect(shootMeteorWhooshClip, 0.4f);
        public void PlayJumpTakeoff() => PlayEffect(jumpTakeoffClip, 0.5f);
        public void PlayJumpLand() => PlayEffect(jumpLandClip, 0.45f);
        public void PlayJumpHurdleHit() => PlayEffect(jumpHurdleHitClip, 0.6f);
        public void PlayJumpCoin() => PlayEffect(jumpCoinClip, 0.6f);

        /// <summary>The duck ring hops one cell; never twice exactly alike.</summary>
        public void PlayGridMove() => PlayEffect(gridMoveClip, 0.5f, UnityEngine.Random.Range(0.94f, 1.08f));

        public void PlayGridFinWarning() => PlayEffect(gridFinWarningClip, 0.34f);
        public void PlayGridNearMiss() => PlayEffect(gridNearMissClip, 0.4f, UnityEngine.Random.Range(0.94f, 1.1f));
        public void PlayGridHit() => PlayEffect(gridHitClip, 0.55f);

        /// <summary>The soldier steps one lane over; never twice exactly alike.</summary>
        public void PlayLaneMove() => PlayEffect(laneMoveClip, 0.5f, UnityEngine.Random.Range(0.94f, 1.08f));

        public void PlayLaneArrowWarning() => PlayEffect(laneArrowWarningClip, 0.34f);
        public void PlayLaneNearMiss() => PlayEffect(laneNearMissClip, 0.4f, UnityEngine.Random.Range(0.94f, 1.1f));
        public void PlayLaneHit() => PlayEffect(laneHitClip, 0.55f);
        public void PlayLaneArrowStick() => PlayEffect(laneArrowStickClip, 0.3f, UnityEngine.Random.Range(0.94f, 1.08f));

        public void PlayEnterSpotlightOn() => PlayEffect(enterSpotlightOnClip, 0.42f);
        public void PlayEnterApplause() => PlayEffect(enterApplauseClip, 0.75f);
        public void PlayEnterLightsOut() => PlayEffect(enterLightsOutClip, 0.55f);
        public void PlayEnterFlicker() => PlayEffect(enterFlickerClip, 0.4f);

        public void PlayDodgeCarHorn() => PlayEffect(dodgeCarHornClip, 0.34f, UnityEngine.Random.Range(0.94f, 1.08f));
        public void PlayDodgeTruckHorn() => PlayEffect(dodgeTruckHornClip, 0.4f);
        public void PlayDodgeNearMiss() => PlayEffect(dodgeNearMissClip, 0.4f, UnityEngine.Random.Range(0.94f, 1.1f));
        public void PlayDodgeHit() => PlayEffect(dodgeHitClip, 0.55f);

        /// <summary>A meteor breaks. Each break in a row is a little higher, up to 40%; the combo resets when the base is hit.</summary>
        public void PlayShootMeteorBreak(int combo)
        {
            AudioClip clip = PickShootBreakClip();
            float pitch = 1f + Mathf.Clamp(combo - 1, 0, 10) * 0.04f;
            PlayEffect(clip, 0.75f, pitch);
        }

        private AudioClip PickShootBreakClip()
        {
            if (shootMeteorBreakClips == null || shootMeteorBreakClips.Length == 0)
            {
                return null;
            }

            return shootMeteorBreakClips[UnityEngine.Random.Range(0, shootMeteorBreakClips.Length)];
        }

        public void TickTimerWarning(float remainingTime)
        {
            if (!TimerWarningCue.ShouldPlay(remainingTime))
            {
                timerWarningPlayed = false;
                return;
            }

            if (!timerWarningPlayed)
            {
                PlayTimerWarning();
                timerWarningPlayed = true;
            }
        }

        public void StopOutcome()
        {
            if (!EnsureSources()) return;
            outcomeSource.Stop();
            outcomeSource.clip = null;
        }

        /// <summary>One press of the bellows; slightly higher while the fire is big, never twice exactly alike.</summary>
        public void PlayClickBellows(float fire01)
        {
            PlayEffect(clickBellowsClip, 0.5f, Mathf.Lerp(0.92f, 1.12f, Mathf.Clamp01(fire01)) * UnityEngine.Random.Range(0.96f, 1.04f));
        }

        /// <summary>
        /// The campfire loops: the crackle follows how big the fire is (0 stops it), the sputter how close it is to going
        /// out (0 stops it). Call with zeros when the game stops.
        /// </summary>
        public void SetClickFire(float fire01, float danger01)
        {
            fireSource = UpdateLoop(fireSource, clickFireLoopClip, fire01 > 0.02f,
                Mathf.Lerp(0.25f, 0.7f, Mathf.Clamp01(fire01)), Mathf.Lerp(0.85f, 1.1f, Mathf.Clamp01(fire01)));
            dyingSource = UpdateLoop(dyingSource, clickDyingLoopClip, danger01 > 0.02f,
                Mathf.Lerp(0.2f, 0.65f, Mathf.Clamp01(danger01)), 1f);
        }

        public void PlayClickExtinguish() => PlayEffect(clickExtinguishClip, 0.75f);
        public void PlayClickRelight() => PlayEffect(clickRelightClip, 0.6f);
        public void PlayClickRoar() => PlayEffect(clickRoarClip, 0.5f);

        private AudioSource UpdateLoop(AudioSource source, AudioClip clip, bool on, float volume, float pitch)
        {
            if (clip == null || (!on && source == null))
            {
                return source;
            }

            if (!EnsureSources()) return source;
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                ConfigureSource(source, true, 0f);
                source.clip = clip;
            }

            if (!on)
            {
                if (source.isPlaying) source.Stop();
                return source;
            }

            if (!source.isPlaying) source.Play();
            source.pitch = pitch;
            source.volume = EffectsLevel * volume;
            return source;
        }

        private void HandleStateChanged(AppFlowState previous, AppFlowState current)
        {
            if (previous == AppFlowState.Success || previous == AppFlowState.Failure)
            {
                StopOutcome();
            }

            bool introHandoff = previous == AppFlowState.Intro && current == AppFlowState.MainMenu;
            // The intro flows straight into the menu (same picture, same song), so no transition sound there.
            if (previous != AppFlowState.Boot && !introHandoff)
            {
                PlayScreenTransition();
            }

            if (introHandoff)
            {
                BeginIntroTail();
                return;
            }

            introTailActive = false;
            ApplyMusicForState(current);
        }

        /// <summary>
        /// First main menu: the symbol music keeps going from where the intro video ended (jumping there when the
        /// intro was skipped) and plays once to the end. Leaving the menu or reaching the end retires it for good.
        /// </summary>
        private void BeginIntroTail()
        {
            if (!EnsureSources()) return;
            CancelMusicFade();
            if (hiddenMusic == null || introTailStartSeconds >= hiddenMusic.length)
            {
                FinishIntroTail();
                return;
            }

            if (musicSource.clip != hiddenMusic)
            {
                musicSource.Stop();
                musicSource.clip = hiddenMusic;
            }

            musicSource.loop = false;
            musicSource.volume = MusicLevel;
            musicPaused = false;
            if (!musicSource.isPlaying) musicSource.Play();
            if (musicSource.time < introTailStartSeconds) musicSource.time = introTailStartSeconds;
            introTailActive = true;
            introTailHeard = false;
        }

        private void FinishIntroTail()
        {
            introTailActive = false;
            if (bootstrap?.AppFlow?.CurrentState != AppFlowState.MainMenu)
            {
                return;
            }

            if (mainMusicAfterIntroTail)
            {
                ResumeMusicWithFade(mainMusic);
            }
            else
            {
                StopMusic();
            }
        }

        private void Update()
        {
            if (!introTailActive || musicSource == null)
            {
                return;
            }

            // Streamed and web audio can report "not playing" for a moment after Play(); only an end after it was heard counts.
            if (musicSource.isPlaying)
            {
                introTailHeard = true;
            }
            else if (introTailHeard && !musicPaused && !AudioListener.pause)
            {
                FinishIntroTail();
            }
        }

        private void ApplyMusicForState(AppFlowState state)
        {
            switch (state)
            {
                case AppFlowState.Boot:
                case AppFlowState.Intro:
                    // Started by PlayIntroMusic when the intro video's first frame shows, so picture and beat line up.
                    StopMusic();
                    break;
                case AppFlowState.MainMenu:
                case AppFlowState.DifficultySelect:
                case AppFlowState.Catalog:
                case AppFlowState.Settings:
                case AppFlowState.Practice:
                    PlayMusic(mainMusic);
                    break;
                case AppFlowState.SessionSetup:
                    PlayMusic(MusicForDifficulty(bootstrap?.Session?.Difficulty));
                    break;
                case AppFlowState.StageIntroduction:
                    FadeOutAndPauseMusic(MusicForDifficulty(bootstrap?.Session?.Difficulty));
                    break;
                case AppFlowState.StageRunning:
                    ResumeMusicWithFade(MusicForDifficulty(bootstrap?.Session?.Difficulty));
                    break;
                default:
                    StopMusic();
                    break;
            }
        }

        /// <summary>
        /// Loads the symbol music ahead of the intro so it starts at once with the video's first frame (it is imported
        /// compressed in memory with preload on; a streamed clip started late by a varying amount).
        /// </summary>
        public void PreloadIntroMusic()
        {
            if (hiddenMusic != null && hiddenMusic.loadState == AudioDataLoadState.Unloaded) hiddenMusic.LoadAudioData();
        }

        /// <summary>The symbol music is in memory (or missing / failed, so the intro goes on without it).</summary>
        public bool IsIntroMusicReady => hiddenMusic == null ||
                                         hiddenMusic.loadState is AudioDataLoadState.Loaded or AudioDataLoadState.Failed;

        /// <summary>Holds the intro music while the window is out of focus; the intro video pauses with it.</summary>
        public void SetIntroMusicPaused(bool paused)
        {
            if (musicSource == null || hiddenMusic == null || musicSource.clip != hiddenMusic)
            {
                return;
            }

            if (paused && musicSource.isPlaying)
            {
                musicSource.Pause();
                musicPaused = true;
            }
            else if (!paused && musicPaused)
            {
                musicSource.UnPause();
                musicPaused = false;
            }
        }

        /// <summary>Position of the intro music in seconds, or -1 while it is not the playing clip (the intro video's clock).</summary>
        public double IntroMusicTime()
        {
            if (musicSource == null || hiddenMusic == null || musicSource.clip != hiddenMusic || !musicSource.isPlaying)
            {
                return -1d;
            }

            return (double)musicSource.timeSamples / hiddenMusic.frequency;
        }

        /// <summary>Starts the intro (symbol) music from the top, in step with the intro video. It does not loop.</summary>
        public void PlayIntroMusic()
        {
            if (!EnsureSources()) return;
            CancelMusicFade();
            musicSource.Stop();
            musicSource.clip = null;
            PlayMusic(hiddenMusic);
            musicSource.loop = false;
        }

        private void PlayMusic(AudioClip clip)
        {
            if (!EnsureSources()) return;
            CancelMusicFade();
            if (clip == null)
            {
                StopMusic();
                return;
            }

            if (musicSource.clip != clip)
            {
                musicSource.Stop();
                musicSource.clip = clip;
                musicSource.loop = true;
                musicPaused = false;
                musicSource.Play();
            }
            else if (musicPaused)
            {
                musicSource.UnPause();
                musicPaused = false;
            }
            else if (!musicSource.isPlaying)
            {
                musicSource.Play();
            }

            musicSource.volume = MusicLevel;
        }

        private void FadeOutAndPauseMusic(AudioClip clip)
        {
            if (!EnsureSources()) return;
            CancelMusicFade();
            if (clip == null)
            {
                StopMusic();
                return;
            }

            if (musicSource.clip != clip)
            {
                musicSource.Stop();
                musicSource.clip = clip;
                musicSource.loop = true;
                musicSource.volume = MusicLevel;
                musicSource.Play();
                musicPaused = false;
            }
            else if (musicPaused)
            {
                musicSource.UnPause();
                musicPaused = false;
            }
            else if (!musicSource.isPlaying)
            {
                musicSource.Play();
            }

            musicFadeRoutine = StartCoroutine(FadeMusic(musicSource.volume, 0f, musicFadeOutSeconds, true));
        }

        private void ResumeMusicWithFade(AudioClip clip)
        {
            if (!EnsureSources()) return;
            CancelMusicFade();
            if (clip == null)
            {
                StopMusic();
                return;
            }

            if (musicSource.clip != clip)
            {
                musicSource.Stop();
                musicSource.clip = clip;
                musicSource.loop = true;
                musicSource.volume = 0f;
                musicSource.Play();
                musicPaused = false;
            }
            else if (musicPaused)
            {
                musicSource.UnPause();
                musicPaused = false;
            }
            else if (!musicSource.isPlaying)
            {
                musicSource.Play();
            }

            musicFadeRoutine = StartCoroutine(FadeMusic(musicSource.volume, MusicLevel, musicFadeInSeconds, false));
        }

        private IEnumerator FadeMusic(float from, float to, float duration, bool pauseAtEnd)
        {
            if (duration <= 0f)
            {
                musicSource.volume = to;
            }
            else
            {
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    musicSource.volume = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                    yield return null;
                }
                musicSource.volume = to;
            }

            if (pauseAtEnd && musicSource.clip != null)
            {
                musicSource.Pause();
                musicPaused = true;
            }
            musicFadeRoutine = null;
        }

        private void StopMusic()
        {
            if (!EnsureSources()) return;
            CancelMusicFade();
            musicSource.Stop();
            musicSource.clip = null;
            musicSource.volume = MusicLevel;
            musicPaused = false;
        }

        private void CancelMusicFade()
        {
            if (musicFadeRoutine == null)
            {
                return;
            }

            StopCoroutine(musicFadeRoutine);
            musicFadeRoutine = null;
        }

        private void PlayEffect(AudioClip clip, float volumeScale, float pitch = 1f)
        {
            if (clip == null)
            {
                return;
            }

            if (!EnsureSources()) return;
            effectsSource.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            effectsSource.PlayOneShot(clip, EffectsLevel * Mathf.Clamp01(volumeScale));
            effectsSource.pitch = 1f;
        }

        private void PlayOutcome(AudioClip clip, float volumeScale)
        {
            if (clip == null)
            {
                return;
            }

            if (!EnsureSources()) return;
            outcomeSource.Stop();
            outcomeSource.clip = clip;
            outcomeSource.pitch = 1f;
            outcomeSource.volume = EffectsLevel * Mathf.Clamp01(volumeScale);
            outcomeSource.Play();
        }

        /// <summary>Music loudness: the mix level in the Inspector times the player's music volume.</summary>
        private float MusicLevel => musicVolume * (Settings != null ? Settings.MusicVolume : 1f);

        /// <summary>Effects loudness: the mix level in the Inspector times the player's effects volume (0 while effects are off).</summary>
        private float EffectsLevel => effectsVolume * (Settings != null ? (Settings.EffectsEnabled ? Settings.EffectsVolume : 0f) : 1f);

        private GameSettingsService Settings
        {
            get
            {
                if (settings == null) settings = GetComponent<GameSettingsService>();
                return settings;
            }
        }

        /// <summary>A settings change moves the music that is playing right away; a fade in progress ends at the new level on its own.</summary>
        private void RefreshMusicLevel()
        {
            if (musicSource != null && musicSource.isPlaying && musicFadeRoutine == null)
            {
                musicSource.volume = MusicLevel;
            }
        }

        /// <summary>False once this component was destroyed: late callers (finished modules, event handlers) must not touch it.</summary>
        private bool EnsureSources()
        {
            if (destroyed)
            {
                return false;
            }

            if (effectsSource == null || musicSource == null || outcomeSource == null)
            {
                Awake();
            }

            return true;
        }

        private static void ConfigureSource(AudioSource source, bool loop, float volume)
        {
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = volume;
        }

        private static int CountAssigned(params AudioClip[] clips)
        {
            int count = 0;
            foreach (AudioClip clip in clips)
            {
                if (clip != null)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
