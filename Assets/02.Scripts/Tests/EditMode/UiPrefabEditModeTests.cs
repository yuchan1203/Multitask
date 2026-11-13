using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Multitask.Data;
using Multitask.Gameplay;
using Multitask.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Multitask.Tests.EditMode
{
    public sealed class UiPrefabEditModeTests
    {
        private const string UiPrefabFolder = "Assets/03.Prefabs/UI";
        private const string MinigamePrefabFolder = "Assets/03.Prefabs/Minigames";
        private const string MinigameViewSetPath = "Assets/07.Datas/Visuals/MinigameViews.asset";

        private static readonly UiHalf[] Halves = { UiHalf.Title, UiHalf.Guide, UiHalf.Setting, UiHalf.Game };

        [Test]
        public void ScenesSplitTheUiWithoutGapsOrOverlaps()
        {
            var owner = new GameObject("UiHalfTestOwner");
            try
            {
                var seen = new Dictionary<string, UiHalf>();
                foreach (UiHalf half in Halves)
                {
                    UiLayout layout = UiLayout.BuildForPrefab(owner.transform, half);
                    foreach (string field in SetReferences(layout.View).Where(name => name != nameof(UiView.Root)))
                    {
                        Assert.That(seen.ContainsKey(field), Is.False, $"{field} is built by more than one scene ({half})");
                        seen[field] = half;
                    }
                }

                IEnumerable<string> allFields = typeof(UiView).GetFields(BindingFlags.Public | BindingFlags.Instance)
                    .Where(field => !field.IsNotSerialized && field.Name != nameof(UiView.Root) && field.Name != nameof(UiView.NewCombinationButton))
                    .Select(field => field.Name);
                Assert.That(allFields.Where(name => !seen.ContainsKey(name)), Is.Empty, "Every UI reference belongs to one scene.");
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void UiPrefabs_MatchTheCodeLayoutAndUseTheBundledFont()
        {
            var owner = new GameObject("UiPrefabTestOwner");
            try
            {
                foreach (UiHalf half in Halves)
                {
                    string path = $"{UiPrefabFolder}/{UiLayout.CanvasName(half)}.prefab";
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Assert.That(prefab, Is.Not.Null, $"{path} is missing. Run Multitask > UI > Rebuild UI Prefabs From Code.");
                    UiLayout layout = prefab.GetComponent<UiLayout>();
                    Assert.That(layout, Is.Not.Null, path);
                    Assert.That(layout.Half, Is.EqualTo(half), path);

                    List<string> expected = SetReferences(UiLayout.BuildForPrefab(owner.transform, half).View).ToList();
                    Assert.That(expected.Except(SetReferences(layout.View)), Is.Empty, $"{path} lost references the game code needs.");

                    TMPro.TMP_Text[] texts = prefab.GetComponentsInChildren<TMPro.TMP_Text>(true);
                    Assert.That(texts, Is.Not.Empty, path);
                    Assert.That(texts.Where(text => text.font != RuntimeFontProvider.Font).Select(text => text.name), Is.Empty, path);
                    Assert.That(prefab.GetComponentsInChildren<Nobi.UiRoundedCorners.ImageWithRoundedCorners>(true), Is.Not.Empty, path);
                }
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void ContentScenesHoldTheirUiPrefabAndAGuard()
        {
            foreach (UiHalf half in Halves)
            {
                string scenePath = GameController.ScenePathFor(half);
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                try
                {
                    GameObject[] roots = scene.GetRootGameObjects();
                    UiLayout layout = roots.Select(root => root.GetComponent<UiLayout>()).Single(value => value != null);
                    Assert.That(layout.Half, Is.EqualTo(half), scenePath);
                    Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(layout.gameObject),
                        Is.EqualTo($"{UiPrefabFolder}/{UiLayout.CanvasName(half)}.prefab"), scenePath);
                    Assert.That(roots.Count(root => root.GetComponent<ContentSceneGuard>() != null), Is.EqualTo(1), scenePath);
                    Assert.That(roots.Any(root => root.GetComponentInChildren<Camera>(true) != null), Is.False,
                        $"{scenePath} must not add a second camera; BootScene owns it.");
                    Assert.That(roots.Any(root => root.GetComponentInChildren<GameController>(true) != null), Is.False, scenePath);
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, removeScene: true);
                }
            }
        }

        [Test]
        public void BootSceneUsesTheMinigameViewSet()
        {
            MinigameViewSet viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(MinigameViewSetPath);
            Assert.That(viewSet, Is.Not.Null);
            Scene scene = EditorSceneManager.OpenScene(GameController.BootScenePath, OpenSceneMode.Additive);
            try
            {
                GameController controller = scene.GetRootGameObjects()
                    .Select(root => root.GetComponentInChildren<GameController>(true))
                    .Single(value => value != null);
                Assert.That(new SerializedObject(controller).FindProperty("minigameViews").objectReferenceValue, Is.EqualTo(viewSet));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void ArcadeStagePrefabs_CoverTheSixFamiliesWithTheRolesTheModuleNeeds()
        {
            MinigameViewSet viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(MinigameViewSetPath);
            Assert.That(viewSet, Is.Not.Null);
            Assert.That(viewSet.StageCount, Is.EqualTo(6), "Six families share the arcade stage layout.");
            foreach (MinigameModuleKind kind in Enum.GetValues(typeof(MinigameModuleKind)))
            {
                if (kind == MinigameModuleKind.Unknown || kind == MinigameModuleKind.Flight || kind == MinigameModuleKind.Catch || kind == MinigameModuleKind.Archery || kind == MinigameModuleKind.Balance || kind == MinigameModuleKind.Shoot) continue;
                MinigameStageLayout stage = viewSet.StageFor(kind);
                Assert.That(stage, Is.Not.Null, $"{kind} has no stage prefab");
                Assert.That(AssetDatabase.GetAssetPath(stage), Is.EqualTo($"{MinigamePrefabFolder}/Stage/{kind}Stage.prefab"));
                Assert.That(stage.Kind, Is.EqualTo(kind));
                Assert.That(stage.GetType(), Is.EqualTo(MinigameModuleFactory.StageTypeFor(kind)), $"{kind} stage prefab must carry its own layout script");
                Assert.That(stage.StageCamera, Is.Not.Null, $"{kind} stage has no camera");
                Assert.That(stage.Backdrop.sprite, Is.Not.Null, $"{kind} backdrop has no sprite");
                Assert.That(RequiredRoles(kind).Where(role => RoleValue(stage, role) == null), Is.Empty, $"{kind} stage is missing roles");
                foreach (StageSprite sprite in stage.GetComponentsInChildren<StageSprite>(true))
                {
                    Assert.That(sprite.Renderer.sprite, Is.Not.Null, $"{kind}/{sprite.name} has no sprite");
                    Assert.That(AssetDatabase.Contains(sprite.Renderer.sprite), Is.True, $"{kind}/{sprite.name} uses a sprite that is not an asset");
                }
            }
        }

        [Test]
        public void FlightStagePrefab_HasTheBirdThePlaneTemplateCloudsAndParticles()
        {
            MinigameViewSet viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(MinigameViewSetPath);
            FlightStageView stage = viewSet.FlightStage;
            Assert.That(stage, Is.Not.Null, "Flight uses a world stage prefab.");
            Assert.That(AssetDatabase.GetAssetPath(stage), Is.EqualTo($"{MinigamePrefabFolder}/Stage/FlightStage.prefab"));
            Assert.That(stage.StageCamera, Is.Not.Null);
            Assert.That(stage.Bird.sprite, Is.Not.Null);
            Assert.That(stage.BirdShape, Is.Not.Null);
            Assert.That(stage.PlaneTemplate.sprite, Is.Not.Null);
            Assert.That(stage.PlaneTemplate.GetComponent<Collider2D>(), Is.Not.Null);
            Assert.That(stage.PlaneTemplate.GetComponentInChildren<ParticleSystem>(true), Is.Not.Null, "The plane carries its contrail.");
            Assert.That(stage.Clouds.Length, Is.EqualTo(4));
            Assert.That(stage.FlapPuffs, Is.Not.Null);
            Assert.That(stage.FeatherBurst, Is.Not.Null);
        }

        [Test]
        public void CatchStagePrefab_HasTheBowlFortyFruitsAndCircleColliders()
        {
            MinigameViewSet viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(MinigameViewSetPath);
            CatchStageView stage = viewSet.CatchStage;
            Assert.That(stage, Is.Not.Null, "Catch uses a world stage prefab.");
            Assert.That(AssetDatabase.GetAssetPath(stage), Is.EqualTo($"{MinigamePrefabFolder}/Stage/CatchStage.prefab"));
            Assert.That(stage.StageCamera, Is.Not.Null);
            Assert.That(stage.Fruits.Length, Is.EqualTo(40), "The fruit sheet holds forty fruits.");
            Assert.That(stage.Fruits.All(sprite => sprite != null), Is.True);
            Assert.That(stage.Catcher.sprite, Is.Not.Null);
            Assert.That(stage.CatcherShape, Is.InstanceOf<CircleCollider2D>());
            Assert.That(stage.FruitTemplate.GetComponent<Collider2D>(), Is.InstanceOf<CircleCollider2D>());
            Assert.That(stage.CatchSparkle, Is.Not.Null);
            Assert.That(stage.MissSplat, Is.Not.Null);
        }

        [Test]
        public void ArcheryStagePrefab_HasTheBowFourDrawPicturesTheRoundTargetAndParticles()
        {
            MinigameViewSet viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(MinigameViewSetPath);
            ArcheryStageView stage = viewSet.ArcheryStage;
            Assert.That(stage, Is.Not.Null, "Archery uses a world stage prefab.");
            Assert.That(AssetDatabase.GetAssetPath(stage), Is.EqualTo($"{MinigamePrefabFolder}/Stage/ArcheryStage.prefab"));
            Assert.That(stage.StageCamera, Is.Not.Null);
            Assert.That(stage.Bow.sprite, Is.Not.Null);
            Assert.That(stage.BowSprites.Length, Is.EqualTo(4), "The bow has four draw pictures.");
            Assert.That(stage.Arrow.sprite, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(stage.TargetTemplate.sprite), Is.EqualTo("Assets/04.Sprites/Archery/archery-target-rings.svg"), "The target is the vector redraw.");
            Assert.That(stage.TargetTemplate.GetComponent<Collider2D>(), Is.InstanceOf<CircleCollider2D>());
            Assert.That(stage.ArrowTrail, Is.Not.Null);
            Assert.That(stage.HitBurst, Is.Not.Null);
            Assert.That(stage.BullseyeBurst, Is.Not.Null);
            Assert.That(stage.RespawnPuff, Is.Not.Null);
            Assert.That(stage.ChargeSparkle, Is.Not.Null);
        }

        [Test]
        public void EveryWorldStageRootSharesTheStageViewBase()
        {
            Assert.That(typeof(MinigameStageLayout).IsAbstract, Is.True, "The shared layout only holds what every simple family has.");
            foreach (System.Type type in new[]
                     {
                         typeof(MinigameStageLayout), typeof(FlightStageView), typeof(CatchStageView), typeof(ArcheryStageView),
                         typeof(BalanceStageView), typeof(ShootStageView)
                     })
            {
                Assert.That(typeof(StageViewBase).IsAssignableFrom(type), Is.True, $"{type.Name} derives from StageViewBase");
            }

            foreach (MinigameModuleKind kind in new[]
                     {
                         MinigameModuleKind.Dodge, MinigameModuleKind.LaneDodge, MinigameModuleKind.GridDodge,
                         MinigameModuleKind.Jump, MinigameModuleKind.EnterTarget, MinigameModuleKind.ClickGauge
                     })
            {
                System.Type layoutType = MinigameModuleFactory.StageTypeFor(kind);
                Assert.That(layoutType, Is.Not.EqualTo(typeof(MinigameStageLayout)));
                Assert.That(typeof(MinigameStageLayout).IsAssignableFrom(layoutType), Is.True);
                Assert.That(layoutType.BaseType, Is.EqualTo(typeof(MinigameStageLayout)), $"{kind} layout derives straight from the shared layout");
            }
        }

        [Test]
        public void ShootStagePrefab_HasTheTurretMeteorsDefenceLineBackdropAndParticles()
        {
            MinigameViewSet viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(MinigameViewSetPath);
            ShootStageView stage = viewSet.ShootStage;
            Assert.That(stage, Is.Not.Null, "Shoot uses a world stage prefab of its own.");
            Assert.That(AssetDatabase.GetAssetPath(stage), Is.EqualTo($"{MinigamePrefabFolder}/Stage/ShootStage.prefab"));
            Assert.That(viewSet.StageFor(MinigameModuleKind.Shoot), Is.Null, "Shoot is no longer on the shared layout.");
            Assert.That(stage.StageCamera, Is.Not.Null);
            Assert.That(stage.Backdrop.sprite, Is.Not.Null);
            Assert.That(stage.Nebula.sprite, Is.Not.Null);
            Assert.That(stage.Planet.sprite, Is.Not.Null);
            foreach (StageSprite sprite in stage.GetComponentsInChildren<StageSprite>(true))
            {
                Assert.That(sprite.Renderer.sprite, Is.Not.Null, $"Shoot/{sprite.name} has no sprite");
                Assert.That(AssetDatabase.Contains(sprite.Renderer.sprite), Is.True, $"Shoot/{sprite.name} uses a sprite that is not an asset");
            }

            Assert.That(stage.Player.HasArt, Is.True, "The turret base is a picture.");
            Assert.That(stage.PlayerHitSprite, Is.Not.Null);
            Assert.That(stage.Barrel.HasArt, Is.True, "The barrel is a picture.");
            Assert.That(stage.ShotTemplate.HasArt, Is.True);
            Assert.That(stage.SpawnTemplate.HasArt, Is.True);
            Assert.That(stage.MeteorSprites.Length, Is.EqualTo(3), "Three meteor pictures.");
            Assert.That(stage.MeteorSprites.All(sprite => sprite != null && AssetDatabase.Contains(sprite)), Is.True);
            Assert.That(stage.WarningSprite, Is.Not.Null);
            Assert.That(stage.GuideTemplate, Is.Not.Null);
            Assert.That(stage.Skyline.Stretch, Is.True, "The skyline stretches along the defence line.");
            Assert.That(stage.Ground, Is.Not.Null);
            Assert.That(stage.ShieldLine, Is.Not.Null);
            foreach (ParticleSystem system in new[]
                     {
                         stage.MuzzleFlash, stage.MuzzleSmoke, stage.MeteorTrail, stage.MeteorBreak, stage.MeteorDebris, stage.MeteorSparks,
                         stage.ShockRing, stage.TurretHitBurst, stage.TurretSmoke, stage.GroundImpact, stage.DeployPuff, stage.StarsFar, stage.StarsNear
                     })
            {
                Assert.That(system, Is.Not.Null);
            }
        }

        [Test]
        public void BalanceStagePrefab_HasTheBarTheBallRigAndParticlesAndAHalfSpeedMotionScale()
        {
            MinigameViewSet viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(MinigameViewSetPath);
            BalanceStageView stage = viewSet.BalanceStage;
            Assert.That(stage, Is.Not.Null, "Balance uses a world stage prefab.");
            Assert.That(AssetDatabase.GetAssetPath(stage), Is.EqualTo($"{MinigamePrefabFolder}/Stage/BalanceStage.prefab"));
            Assert.That(stage.StageCamera, Is.Not.Null);
            Assert.That(stage.Bar.sprite, Is.Not.Null);
            Assert.That(stage.Ball.sprite, Is.Not.Null);
            Assert.That(stage.BallRig, Is.Not.Null);
            Assert.That(stage.Ball.transform.parent, Is.SameAs(stage.BallRig), "The ball spins inside its rig.");
            Assert.That(stage.MotionScale, Is.EqualTo(0.5f), "Balance is set to half speed (1.0 is the old tuning).");
            Assert.That(stage.RollDust, Is.Not.Null);
            Assert.That(stage.FallBurst, Is.Not.Null);
            Assert.That(stage.RespawnPuff, Is.Not.Null);
            Assert.That(stage.StableSparkle, Is.Not.Null);
        }

        [Test]
        public void ApplyPlatformLayout_WebHidesDisplayRowAndKeepsTheRestOfThePage()
        {
            var owner = new GameObject("UiPlatformLayoutOwner");
            try
            {
                UiView view = UiLayout.BuildForPrefab(owner.transform, UiHalf.Setting).View;
                UiLayout.ApplyPlatformLayout(view, screenControlsSupported: true);
                Assert.That(view.FullscreenToggleButton.transform.parent.gameObject.activeSelf, Is.True);

                var music = (RectTransform)view.MusicVolumeUpButton.transform;
                Vector2 musicBefore = music.anchorMin;

                UiLayout.ApplyPlatformLayout(view, screenControlsSupported: false);
                UiLayout.ApplyPlatformLayout(view, screenControlsSupported: false);

                Assert.That(view.FullscreenToggleButton.transform.parent.gameObject.activeSelf, Is.False, "Window and resolution share one hidden row.");
                Assert.That(view.FullscreenToggleButton.transform.parent.name, Is.EqualTo("DisplayRow"));
                Assert.That(view.ResolutionButton.transform.parent, Is.SameAs(view.FullscreenToggleButton.transform.parent));
                Assert.That(music.anchorMin, Is.EqualTo(musicBefore), "The row above the hidden one does not move.");
                Assert.That(view.MusicVolumeUpButton.transform.parent, Is.Not.SameAs(view.FullscreenToggleButton.transform.parent), "Music volume is not in the hidden row.");
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        private static IEnumerable<string> RequiredRoles(MinigameModuleKind kind)
        {
            return kind switch
            {
                MinigameModuleKind.LaneDodge => new[] { "Player", "SpawnTemplate", "Board" },
                MinigameModuleKind.GridDodge => new[] { "Player", "SpawnTemplate", "Board", "Border" },
                MinigameModuleKind.Jump => new[] { "Player", "SpawnTemplate", "Ground" },
                MinigameModuleKind.Dodge => new[] { "Player", "SpawnTemplate" },
                MinigameModuleKind.ClickGauge => new[] { "Bellows", "FlameOuter", "FlameMiddle", "FlameInner", "Hearth", "Forest", "Glow", "Darkness", "Vignette", "StarTemplate", "SmokeTemplate", "WindTemplate", "SpawnTemplate", "DisplayMaterial" },
                MinigameModuleKind.EnterTarget => new[] { "Player", "Target" },
                _ => Array.Empty<string>()
            };
        }

        private static Object RoleValue(MinigameStageLayout stage, string role)
        {
            var value = stage.GetType().GetField(role).GetValue(stage) as Object;
            return value != null ? value : null;
        }

        private static IEnumerable<string> SetReferences(UiView view)
        {
            foreach (FieldInfo field in typeof(UiView).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.IsNotSerialized) continue;
                object value = field.GetValue(view);
                bool isSet = value switch
                {
                    Object unityObject => unityObject != null,
                    Array array => array.Length > 0 && array.Cast<object>().All(item => item is not Object element || element != null),
                    _ => false
                };
                if (isSet) yield return field.Name;
            }
        }
    }
}
