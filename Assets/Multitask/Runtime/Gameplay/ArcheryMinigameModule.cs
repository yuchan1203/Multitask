using Multitask.Audio;
using Multitask.Minigames;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    public sealed class ArcheryMinigameModule : MinigameModuleBase
    {
        private const float ChargeInterval = 0.2f;
        private const int MaximumCharge = 4;
        private const float ArrowSpeed = 420f;
        private const float TargetFallSpeed = 30f;
        private const float TargetRespawnSeconds = 10f;

        private Image bow;
        private RectTransform playArea;
        private RectTransform target;
        private RectTransform arrow;
        private Image targetImage;
        private TMP_Text status;
        private GameAudioService audioService;
        private Key actionKey;
        private float cooldown;
        private float chargeElapsed;
        private int chargeLevel;
        private int hits;
        private bool actionWasHeld;
        private bool arrowFlying;
        private float targetRespawnRemaining;
        private Sprite[] bowSprites = System.Array.Empty<Sprite>();

        public int ChargeLevel => chargeLevel;
        public int HitCount => hits;
        public bool ArrowFlying => arrowFlying;

        public void ConfigureView(Image bowGraphic, RectTransform area, RectTransform targetRect, RectTransform arrowRect,
            Image targetGraphic, TMP_Text statusText, Key key, GameAudioService audio, Sprite[] chargeSprites = null)
        {
            bow = bowGraphic;
            playArea = area;
            target = targetRect;
            arrow = arrowRect;
            targetImage = targetGraphic;
            status = statusText;
            actionKey = key;
            audioService = audio;
            bowSprites = chargeSprites == null ? System.Array.Empty<Sprite>() : (Sprite[])chargeSprites.Clone();
        }

        private void Update()
        {
            if (!IsRunning)
            {
                return;
            }

            bool held = Context.Input.IsKeyHeld(actionKey);
            TickGame(Time.deltaTime, held, Context.Input.WasKeyReleasedThisFrame(actionKey));
        }

        public void TickGame(float deltaTime, bool held, bool released)
        {
            if (!IsRunning || playArea == null)
            {
                return;
            }

            cooldown = Mathf.Max(0f, cooldown - deltaTime);
            UpdateTarget(deltaTime);
            UpdateArrow(deltaTime);

            if (!arrowFlying && cooldown <= 0f)
            {
                if (held)
                {
                    chargeElapsed += deltaTime;
                    while (chargeElapsed >= ChargeInterval && chargeLevel < MaximumCharge)
                    {
                        chargeElapsed -= ChargeInterval;
                        chargeLevel++;
                    }

                    if (chargeLevel >= MaximumCharge)
                    {
                        FireArrow();
                    }
                }
                else if ((released || actionWasHeld) && chargeLevel > 0)
                {
                    FireArrow();
                }
            }

            actionWasHeld = held;
            RefreshView();
        }

        protected override void OnGameStarted() => ResetView();
        protected override void OnGameStopped()
        {
            actionWasHeld = false;
            cooldown = 0f;
            chargeLevel = 0;
            arrowFlying = false;
            if (arrow != null) arrow.gameObject.SetActive(false);
            if (target != null) target.gameObject.SetActive(false);
        }
        protected override void OnGameReset() => ResetView();

        private void UpdateTarget(float deltaTime)
        {
            if (target == null)
            {
                return;
            }

            if (!target.gameObject.activeSelf)
            {
                targetRespawnRemaining -= deltaTime;
                if (targetRespawnRemaining <= 0f)
                {
                    SpawnTarget();
                }
                return;
            }

            target.anchoredPosition += Vector2.down * (TargetFallSpeed * deltaTime);
            if (target.anchoredPosition.y < playArea.rect.yMin - target.rect.height)
            {
                Context.ApplyDamage(Random.Range(9, 12));
                audioService?.PlayTargetObjectPlayerHit();
                HideTarget();
            }
        }

        private void UpdateArrow(float deltaTime)
        {
            if (!arrowFlying || arrow == null)
            {
                return;
            }

            arrow.anchoredPosition += Vector2.right * (ArrowSpeed * deltaTime);
            if (target != null && target.gameObject.activeSelf && UiCollision.Overlaps(arrow, target, 0.72f))
            {
                hits++;
                audioService?.PlayTargetObjectHit();
                HideTarget();
                HideArrow();
                return;
            }

            if (arrow.anchoredPosition.x > playArea.rect.xMax + arrow.rect.width)
            {
                Context.ApplyDamage(Random.Range(4, 7));
                audioService?.PlayTargetObjectPlayerHit();
                HideArrow();
            }
        }

        private void FireArrow()
        {
            if (arrow == null || bow == null)
            {
                return;
            }

            arrow.anchoredPosition = bow.rectTransform.anchoredPosition + new Vector2(bow.rectTransform.rect.width * 0.45f, 0f);
            arrow.localRotation = Quaternion.identity;
            arrow.gameObject.SetActive(true);
            arrowFlying = true;
            cooldown = 1f;
            chargeLevel = 0;
            chargeElapsed = 0f;
            audioService?.PlayPlayerAction();
        }

        private void SpawnTarget()
        {
            if (target == null || playArea == null)
            {
                return;
            }

            target.anchoredPosition = new Vector2(playArea.rect.xMax - target.rect.width, playArea.rect.yMax + target.rect.height * 0.5f);
            target.localScale = Vector3.one;
            target.gameObject.SetActive(true);
            targetRespawnRemaining = 0f;
            audioService?.PlayTargetObjectSpawn();
        }

        private void HideTarget()
        {
            if (target != null)
            {
                target.gameObject.SetActive(false);
            }
            targetRespawnRemaining = TargetRespawnSeconds;
        }

        private void HideArrow()
        {
            arrowFlying = false;
            if (arrow != null)
            {
                arrow.gameObject.SetActive(false);
            }
        }

        private void ResetView()
        {
            cooldown = 0f;
            chargeElapsed = 0f;
            chargeLevel = 0;
            hits = 0;
            actionWasHeld = false;
            targetRespawnRemaining = 0f;
            HideArrow();
            if (target != null)
            {
                target.gameObject.SetActive(false);
            }
            SpawnTarget();
            RefreshView();
        }

        private void RefreshView()
        {
            if (bow != null)
            {
                int spriteIndex = Mathf.Clamp(chargeLevel, 0, Mathf.Max(0, bowSprites.Length - 1));
                if (bowSprites.Length > 0 && bowSprites[spriteIndex] != null)
                {
                    bow.sprite = bowSprites[spriteIndex];
                    bow.color = Color.white;
                    bow.preserveAspect = true;
                }
                bow.rectTransform.localScale = Vector3.one;
            }
            if (status != null)
            {
                status.text = arrowFlying ? "화살 비행" : chargeLevel > 0 ? $"활 충전 {chargeLevel}/4" : $"명중 {hits}";
            }
            if (targetImage != null)
            {
                targetImage.color = Color.white;
            }
        }
    }
}
