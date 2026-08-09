using System;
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
        [SerializeField] private AudioClip avoidObjectSpawnClip;
        [SerializeField] private AudioClip avoidObjectHitClip;
        [SerializeField] private AudioClip targetObjectSpawnClip;
        [SerializeField] private AudioClip targetObjectHitClip;
        [SerializeField] private AudioClip targetObjectPlayerHitClip;
        [SerializeField] private AudioClip missionSuccessClip;
        [SerializeField] private AudioClip stageClearClip;
        [SerializeField] private AudioClip stageFailClip;

        [Header("Interface Effects")]
        [SerializeField] private AudioClip catalogPageClip;
        [SerializeField] private AudioClip screenTransitionClip;
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip playerActionClip;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.32f;
        [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.65f;

        private readonly List<IDisposable> subscriptions = new();
        private AudioSource effectsSource;
        private AudioSource musicSource;
        private MultitaskBootstrap bootstrap;

        public AudioClip MainMusic => mainMusic;
        public AudioClip VeryEasyMusic => veryEasyMusic;
        public AudioClip EasyMusic => easyMusic;
        public AudioClip NormalMusic => normalMusic;
        public AudioClip HardMusic => hardMusic;
        public AudioClip VeryHardMusic => veryHardMusic;
        public AudioClip HiddenMusic => hiddenMusic;
        public AudioClip AvoidObjectSpawnClip => avoidObjectSpawnClip;
        public AudioClip AvoidObjectHitClip => avoidObjectHitClip;
        public AudioClip TargetObjectSpawnClip => targetObjectSpawnClip;
        public AudioClip TargetObjectHitClip => targetObjectHitClip;
        public AudioClip TargetObjectPlayerHitClip => targetObjectPlayerHitClip;
        public AudioClip MissionSuccessClip => missionSuccessClip;
        public AudioClip StageClearClip => stageClearClip;
        public AudioClip StageFailClip => stageFailClip;
        public AudioClip CatalogPageClip => catalogPageClip;
        public AudioClip ScreenTransitionClip => screenTransitionClip;
        public AudioClip ButtonClickClip => buttonClickClip;
        public AudioClip PlayerActionClip => playerActionClip;
        public AudioClip CurrentMusic => musicSource != null ? musicSource.clip : null;
        public bool IsMusicPlaying => musicSource != null && musicSource.isPlaying;
        public int AssignedMusicCount => CountAssigned(
            mainMusic, veryEasyMusic, easyMusic, normalMusic, hardMusic, veryHardMusic, hiddenMusic);
        public int AssignedEffectCount => CountAssigned(
            avoidObjectSpawnClip, avoidObjectHitClip, targetObjectSpawnClip, targetObjectHitClip,
            targetObjectPlayerHitClip, missionSuccessClip, stageClearClip, stageFailClip,
            catalogPageClip, screenTransitionClip, buttonClickClip, playerActionClip);

        private void Awake()
        {
            AudioSource[] sources = GetComponents<AudioSource>();
            effectsSource = sources.Length > 0 ? sources[0] : gameObject.AddComponent<AudioSource>();
            musicSource = sources.Length > 1 ? sources[1] : gameObject.AddComponent<AudioSource>();
            ConfigureSource(effectsSource, false, effectsVolume);
            ConfigureSource(musicSource, true, musicVolume);
        }

        private void OnDestroy()
        {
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
            if (difficulty.Hidden)
            {
                return hiddenMusic;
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

        public void PlayAvoidObjectSpawn() => PlayEffect(avoidObjectSpawnClip, 0.34f);
        public void PlayAvoidObjectHit() => PlayEffect(avoidObjectHitClip, 0.48f);
        public void PlayTargetObjectSpawn() => PlayEffect(targetObjectSpawnClip, 0.42f);
        public void PlayTargetObjectHit() => PlayEffect(targetObjectHitClip, 0.75f);
        public void PlayTargetObjectPlayerHit() => PlayEffect(targetObjectPlayerHitClip, 0.42f);
        public void PlayMissionSuccess() => PlayEffect(missionSuccessClip, 0.72f);
        public void PlayStageClear() => PlayEffect(stageClearClip, 0.92f);
        public void PlayStageFail() => PlayEffect(stageFailClip, 0.72f);
        public void PlayCatalogPage() => PlayEffect(catalogPageClip, 0.72f);
        public void PlayScreenTransition() => PlayEffect(screenTransitionClip, 0.34f);
        public void PlayButtonClick() => PlayEffect(buttonClickClip, 0.72f);
        public void PlayPlayerAction() => PlayEffect(playerActionClip, 0.34f);
        public void PlayPlayerMove() => PlayEffect(buttonClickClip, 0.14f, 0.82f);

        public void PlayClick(float normalizedGauge)
        {
            PlayEffect(playerActionClip, 0.24f, Mathf.Lerp(0.8f, 1.35f, Mathf.Clamp01(normalizedGauge)));
        }

        private void HandleStateChanged(AppFlowState previous, AppFlowState current)
        {
            if (previous != AppFlowState.Boot)
            {
                PlayScreenTransition();
            }
            ApplyMusicForState(current);
        }

        private void ApplyMusicForState(AppFlowState state)
        {
            switch (state)
            {
                case AppFlowState.Boot:
                case AppFlowState.Intro:
                case AppFlowState.MainMenu:
                case AppFlowState.DifficultySelect:
                case AppFlowState.Catalog:
                case AppFlowState.Settings:
                    PlayMusic(mainMusic);
                    break;
                case AppFlowState.SessionSetup:
                case AppFlowState.StageIntroduction:
                case AppFlowState.StageRunning:
                    PlayMusic(MusicForDifficulty(bootstrap?.Session?.Difficulty));
                    break;
                default:
                    StopMusic();
                    break;
            }
        }

        private void PlayMusic(AudioClip clip)
        {
            EnsureSources();
            if (clip == null)
            {
                StopMusic();
                return;
            }
            if (musicSource.clip == clip && musicSource.isPlaying)
            {
                return;
            }

            musicSource.Stop();
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        private void StopMusic()
        {
            EnsureSources();
            musicSource.Stop();
            musicSource.clip = null;
        }

        private void PlayEffect(AudioClip clip, float volumeScale, float pitch = 1f)
        {
            if (clip == null)
            {
                return;
            }

            EnsureSources();
            effectsSource.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            effectsSource.PlayOneShot(clip, effectsVolume * Mathf.Clamp01(volumeScale));
            effectsSource.pitch = 1f;
        }

        private void EnsureSources()
        {
            if (effectsSource == null || musicSource == null)
            {
                Awake();
            }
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
