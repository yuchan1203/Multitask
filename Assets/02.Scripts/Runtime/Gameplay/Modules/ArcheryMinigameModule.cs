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
        private const float ArrowSpeed = 630f;
        private const float TargetFallSpeed = 36f;
        private const float TargetRespawnSeconds = 10f / 1.5f;
        private const float TargetInsetFromLeft = 16f;
        private const float TargetColumnTMid = 0.45f;
        private const float TargetColumnTNear = 0.85f;
        /// <summary>Scratch bow/arrow costumes point up; +90° Z aims them left.</summary>
        private const float LeftFacingZDegrees = 90f;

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
        private bool targetDescending = true;
        private float targetRespawnRemaining;
        private Sprite[] bowSprites = System.Array.Empty<Sprite>();

        public int ChargeLevel => chargeLevel;
        public int HitCount => hits;
        public bool ArrowFlying => arrowFlying;
        public bool ArrowRestingOnBow => arrow != null && arrow.gameObject.activeSelf && !arrowFlying;
        public Vector2 BowPosition => bow != null ? bow.rectTransform.anchoredPosition : Vector2.zero;
        public Vector2 TargetPosition => target != null ? target.anchoredPosition : Vector2.zero;

        public void SetTargetDescendingForTest(bool descending)
        {
            targetDescending = descending;
            if (target != null)
            {
                target.localScale = new Vector3(1f, descending ? 1f : -1f, 1f);
            }
        }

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
            ApplyStaticLayout();
        }

        private void Update()
        {
            if (!HasGameplayInput)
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
            if (!arrowFlying)
            {
                PlaceArrowOnBow();
            }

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

        private void ApplyStaticLayout()
        {
            if (playArea == null || bow == null)
            {
                return;
            }

            Rect area = playArea.rect;
            bow.rectTransform.anchoredPosition = new Vector2(area.xMax - BowHalfExtent(), 0f);
            FaceLeft(bow.rectTransform);
            if (arrow != null)
            {
                FaceLeft(arrow);
                arrow.SetAsLastSibling();
            }
            if (target != null)
            {
                target.SetAsFirstSibling();
            }
        }

        private static void FaceLeft(RectTransform rect)
        {
            if (rect == null)
            {
                return;
            }

            rect.localRotation = Quaternion.Euler(0f, 0f, LeftFacingZDegrees);
            rect.localScale = Vector3.one;
        }

        private float BowHalfExtent()
        {
            if (bow == null)
            {
                return 68f;
            }

            Rect bowRect = bow.rectTransform.rect;
            return Mathf.Max(bowRect.width, bowRect.height) * 0.5f + 4f;
        }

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

            Vector2 targetVelocity = targetDescending ? Vector2.down : Vector2.up;
            target.anchoredPosition += targetVelocity * (TargetFallSpeed * ObjectSpeedScale * deltaTime);
            if (targetDescending && target.anchoredPosition.y < playArea.rect.yMin - target.rect.height)
            {
                Context.ApplyDamage(Random.Range(14, 17));
                audioService?.PlayTargetObjectPlayerHit();
                HideTarget();
            }
            else if (!targetDescending && target.anchoredPosition.y > playArea.rect.yMax + target.rect.height)
            {
                Context.ApplyDamage(Random.Range(14, 17));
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

            float travel = ArrowSpeed * deltaTime;
            const int substeps = 4;
            float step = travel / substeps;
            for (int index = 0; index < substeps; index++)
            {
                arrow.anchoredPosition += Vector2.left * step;
                if (target != null && target.gameObject.activeSelf && ArrowTipHitsTarget())
                {
                    hits++;
                    audioService?.PlayTargetObjectHit();
                    HideTarget();
                    RestArrowOnBow();
                    return;
                }
            }

            if (arrow.anchoredPosition.x < playArea.rect.xMin - ArrowTravelExtent(arrow))
            {
                Context.ApplyDamage(Random.Range(4, 7));
                audioService?.PlayTargetObjectPlayerHit();
                RestArrowOnBow();
            }
        }

        private bool ArrowTipHitsTarget()
        {
            if (arrow == null || target == null)
            {
                return false;
            }

            float halfLength = ArrowTravelExtent(arrow) * 0.5f;
            Vector2 tip = arrow.anchoredPosition + Vector2.left * halfLength;
            Vector2 delta = tip - target.anchoredPosition;
            Vector2 targetHalf = Vector2.Scale(
                target.rect.size,
                new Vector2(Mathf.Abs(target.localScale.x), Mathf.Abs(target.localScale.y))) * 0.5f * 0.85f;
            return Mathf.Abs(delta.x) < targetHalf.x && Mathf.Abs(delta.y) < targetHalf.y;
        }

        private static float ArrowTravelExtent(RectTransform arrowRect)
        {
            // Costumes are vertical; after 90° the long axis is the visual flight length.
            return Mathf.Max(arrowRect.rect.width, arrowRect.rect.height);
        }

        private void FireArrow()
        {
            if (arrow == null || bow == null)
            {
                return;
            }

            PlaceArrowOnBow();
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

            Rect area = playArea.rect;
            float left = area.xMin + TargetInsetFromLeft;
            float right = area.xMax - BowHalfExtent() - 80f;
            float t = Random.Range(0, 3) switch
            {
                1 => TargetColumnTMid,
                2 => TargetColumnTNear,
                _ => 0.08f
            };
            float x = Mathf.Lerp(left, Mathf.Max(left, right), t);
            targetDescending = Random.value < 0.5f;
            float y = targetDescending
                ? area.yMax + target.rect.height * 0.45f
                : area.yMin - target.rect.height * 0.45f;
            target.anchoredPosition = new Vector2(x, y);
            target.localScale = new Vector3(1f, targetDescending ? 1f : -1f, 1f);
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
            targetRespawnRemaining = TargetRespawnSeconds * SpawnIntervalScale;
        }

        private void RestArrowOnBow()
        {
            arrowFlying = false;
            PlaceArrowOnBow();
            if (arrow != null)
            {
                arrow.gameObject.SetActive(true);
            }
        }

        private void PlaceArrowOnBow()
        {
            if (arrow == null || bow == null)
            {
                return;
            }

            FaceLeft(arrow);
            float bowReach = Mathf.Max(bow.rectTransform.rect.width, bow.rectTransform.rect.height) * 0.2f;
            arrow.anchoredPosition = bow.rectTransform.anchoredPosition + new Vector2(-bowReach, 0f);
        }

        private void ResetView()
        {
            cooldown = 0f;
            chargeElapsed = 0f;
            chargeLevel = 0;
            hits = 0;
            actionWasHeld = false;
            targetRespawnRemaining = 0f;
            ApplyStaticLayout();
            RestArrowOnBow();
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
                FaceLeft(bow.rectTransform);
            }
            if (targetImage != null)
            {
                targetImage.sprite = null;
                targetImage.color = new Color(0.28f, 0.92f, 0.42f, 1f);
                targetImage.preserveAspect = false;
            }
        }
    }
}
