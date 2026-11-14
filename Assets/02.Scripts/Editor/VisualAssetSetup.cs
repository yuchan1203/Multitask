using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Multitask.Data;
using UnityEditor;
using UnityEngine;

namespace Multitask.EditorTools
{
    public static class VisualAssetSetup
    {
        private const string SourceDirectory = @"C:\Users\USER\Desktop\임시 multitask 자료\svg 파일 (원본)";
        private const string SpriteRootDirectory = "Assets/04.Sprites";
        private const string SpriteLibraryPath = "Assets/07.Datas/Visuals/SpriteLibrary.asset";
        private const int TexturedSpriteSvgType = 1;
        private const int ExpectedRuntimeSvgCount = 60;
        /// <summary>State sprites the library points at: 4 bows, 3 enter players, 5 enter targets and the 7 single pictures.</summary>
        private const int ExpectedStateSpriteCount = 19;

        private readonly struct SpriteImportSnapshot
        {
            public readonly string Guid;
            public readonly long LocalId;
            public readonly Vector2 NormalizedPivot;

            public SpriteImportSnapshot(string guid, long localId, Vector2 normalizedPivot)
            {
                Guid = guid;
                LocalId = localId;
                NormalizedPivot = normalizedPivot;
            }
        }

        private readonly struct AssetSpec
        {
            public readonly string Hash;
            public readonly string Name;
            public readonly float RotationCenterX;
            public readonly float RotationCenterY;

            public AssetSpec(string hash, string name, float rotationCenterX, float rotationCenterY)
            {
                Hash = hash;
                Name = name;
                RotationCenterX = rotationCenterX;
                RotationCenterY = rotationCenterY;
            }

            public string SourcePath => Path.Combine(SourceDirectory, $"{Hash}.svg");
            public string AssetPath => StateSpritePath(Name);
        }

        // Only pictures that still come from the Scratch originals. The shoot/jump hit pictures were deleted as unused
        // (956927c) and grid-background was redrawn as the pool, so importing them again would bring back or overwrite art.
        private static readonly AssetSpec[] Assets =
        {
            new("158b3e32b370ac4e755d7603c63da886", "archery-bow-2", 59.7f, 74f),
            new("1730b9a5fac1ee88123bfbb11c4a2ceb", "archery-bow-3", 59.7f, 74f),
            new("1cc3b967306853299edf4bf4dd801cd4", "archery-bow-4", 60.7030792f, 74.0030823f),
            new("e0af2d643fb4f0b22b6163189e9bb008", "enter-target-4", 21.10253f, 21.11271f),
            new("4548f8b208ea73ff26b943b0cc2984d3", "enter-target-3", 21.10253f, 21.11271f),
            new("bfeb508f8b13f9d7d6c9b1c32c9d32ab", "enter-target-2", 21.10253f, 21.11271f),
            new("c6a83c5e1434cf6cd6921d60921e1275", "enter-target-1", 21.10253f, 21.11271f),
            new("5120f2691d59e9941073610b43a832cc", "shoot-warning", 12.8750013f, 23.7766283f),
            new("6199fe81bc40ed852fc1dec41b8b221b", "flight-warning", 24.54279f, 12.8749981f),
            new("9512dc9b92c2250f0d02ecfb570fb9d2", "dodge-warning", 12.875f, 12.875f)
        };

        [MenuItem("Multitask/Assets/Import Preserved State Sprites")]
        public static void ImportAndWire()
        {
            if (!Directory.Exists(SourceDirectory))
            {
                throw new DirectoryNotFoundException($"Scratch SVG source folder was not found: {SourceDirectory}");
            }

            foreach (AssetSpec spec in Assets) Directory.CreateDirectory(Path.GetDirectoryName(spec.AssetPath));
            foreach (AssetSpec spec in Assets)
            {
                CopyIfChanged(spec);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            foreach (AssetSpec spec in Assets)
            {
                ApplyScratchPivot(spec);
            }

            GameSpriteLibrary library = AssetDatabase.LoadAssetAtPath<GameSpriteLibrary>(SpriteLibraryPath);
            if (library == null)
            {
                throw new InvalidOperationException($"Sprite library was not found: {SpriteLibraryPath}");
            }

            library.ConfigureStateSprites(
                Sprites("Assets/04.Sprites/Archery/archery-bow.svg", "archery-bow-2", "archery-bow-3", "archery-bow-4"),
                Sprites("Assets/04.Sprites/EnterTarget/enter-player.svg", "Assets/04.Sprites/EnterTarget/enter-player-fail.svg", "Assets/04.Sprites/EnterTarget/enter-player-success.svg"),
                Sprites("Assets/04.Sprites/EnterTarget/enter-target.svg", "enter-target-4", "enter-target-3", "enter-target-2", "enter-target-1"),
                null,
                Sprite("shoot-warning"),
                Sprite("flight-warning"),
                null,
                Sprite("Assets/04.Sprites/LaneDodge/lane-background.svg"),
                Sprite("Assets/04.Sprites/LaneDodge/lane-player.svg"),
                Sprite("Assets/04.Sprites/LaneDodge/lane-player-hit.svg"),
                Sprite("grid-background"),
                Sprite("dodge-warning"));

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (library.AssignedStateSpriteCount != ExpectedStateSpriteCount)
            {
                throw new InvalidOperationException(
                    $"Preserved sprite wiring is incomplete. states={library.AssignedStateSpriteCount}");
            }
            Debug.Log($"[VisualAssetSetup] Imported {Assets.Length} source SVGs and wired {library.AssignedStateSpriteCount} state references.");
        }

        [MenuItem("Multitask/Assets/Apply UI SVG Import Policy")]
        public static void ApplyUiSvgImportPolicy()
        {
            string[] assetPaths = Directory.GetFiles(SpriteRootDirectory, "*.svg", SearchOption.AllDirectories)
                .Select(path => path.Replace('\\', '/'))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            if (assetPaths.Length != ExpectedRuntimeSvgCount)
            {
                throw new InvalidOperationException(
                    $"Expected {ExpectedRuntimeSvgCount} runtime SVGs but found {assetPaths.Length}. Refusing a partial import policy update.");
            }

            var before = assetPaths.ToDictionary(path => path, CaptureSpriteImportSnapshot, StringComparer.Ordinal);
            foreach (string assetPath in assetPaths)
            {
                ApplyTexturedSpriteImport(assetPath);
            }

            foreach (string assetPath in assetPaths)
            {
                SpriteImportSnapshot after = CaptureSpriteImportSnapshot(assetPath);
                SpriteImportSnapshot expected = before[assetPath];
                if (!string.Equals(after.Guid, expected.Guid, StringComparison.Ordinal) ||
                    after.LocalId != expected.LocalId ||
                    Vector2.Distance(after.NormalizedPivot, expected.NormalizedPivot) > 0.0001f)
                {
                    throw new InvalidOperationException(
                        $"SVG reference identity or pivot changed during UI import: {assetPath}. " +
                        $"before={expected.Guid}/{expected.LocalId}/{expected.NormalizedPivot}, " +
                        $"after={after.Guid}/{after.LocalId}/{after.NormalizedPivot}");
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[VisualAssetSetup] Applied TexturedSprite UI policy to {assetPaths.Length} SVGs with GUID, local ID, and pivot preserved.");
        }

        private static void CopyIfChanged(AssetSpec spec)
        {
            if (!File.Exists(spec.SourcePath))
            {
                throw new FileNotFoundException($"Scratch source SVG is missing: {spec.SourcePath}");
            }

            string destination = Path.GetFullPath(spec.AssetPath);
            if (File.Exists(destination) && BytesEqual(spec.SourcePath, destination))
            {
                return;
            }
            File.Copy(spec.SourcePath, destination, true);
        }

        private static bool BytesEqual(string firstPath, string secondPath)
        {
            byte[] first = File.ReadAllBytes(firstPath);
            byte[] second = File.ReadAllBytes(secondPath);
            if (first.Length != second.Length) return false;
            for (int index = 0; index < first.Length; index++)
            {
                if (first[index] != second[index]) return false;
            }
            return true;
        }

        private static void ApplyScratchPivot(AssetSpec spec)
        {
            string svg = File.ReadAllText(spec.AssetPath);
            Match widthMatch = Regex.Match(svg, "\\bwidth=\"(?<value>-?[0-9.]+)\"");
            Match heightMatch = Regex.Match(svg, "\\bheight=\"(?<value>-?[0-9.]+)\"");
            if (!widthMatch.Success || !heightMatch.Success) return;

            float width = float.Parse(widthMatch.Groups["value"].Value, CultureInfo.InvariantCulture);
            float height = float.Parse(heightMatch.Groups["value"].Value, CultureInfo.InvariantCulture);
            if (width <= 0f || height <= 0f) return;
            Vector2 pivot = new(
                Mathf.Clamp01(spec.RotationCenterX / width),
                Mathf.Clamp01(1f - spec.RotationCenterY / height));

            AssetImporter importer = AssetImporter.GetAtPath(spec.AssetPath);
            if (importer == null) return;
            var serialized = new SerializedObject(importer);
            SetRequiredInt(serialized, "m_SvgType", TexturedSpriteSvgType, spec.AssetPath);
            SetInt(serialized, "m_Alignment", (int)SpriteAlignment.Custom);
            SetVector(serialized, "m_CustomPivot", pivot);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            importer.SaveAndReimport();
        }

        private static void ApplyTexturedSpriteImport(string assetPath)
        {
            AssetImporter importer = AssetImporter.GetAtPath(assetPath);
            if (importer == null)
            {
                throw new InvalidOperationException($"SVG importer was not found: {assetPath}");
            }

            var serialized = new SerializedObject(importer);
            SetRequiredInt(serialized, "m_SvgType", TexturedSpriteSvgType, assetPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            importer.SaveAndReimport();
        }

        private static SpriteImportSnapshot CaptureSpriteImportSnapshot(string assetPath)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath) ??
                AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
            if (sprite == null)
            {
                throw new InvalidOperationException($"Imported Sprite could not be loaded: {assetPath}");
            }
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long localId))
            {
                throw new InvalidOperationException($"Sprite identity could not be read: {assetPath}");
            }

            Vector2 normalizedPivot = new(
                sprite.rect.width <= 0f ? 0.5f : sprite.pivot.x / sprite.rect.width,
                sprite.rect.height <= 0f ? 0.5f : sprite.pivot.y / sprite.rect.height);
            return new SpriteImportSnapshot(guid, localId, normalizedPivot);
        }

        private static void SetRequiredInt(SerializedObject serialized, string path, int value, string assetPath)
        {
            SerializedProperty property = serialized.FindProperty(path);
            if (property == null)
            {
                throw new InvalidOperationException($"Required SVG importer property '{path}' was not found: {assetPath}");
            }
            property.intValue = value;
        }

        private static void SetInt(SerializedObject serialized, string path, int value)
        {
            SerializedProperty property = serialized.FindProperty(path);
            if (property != null) property.intValue = value;
        }

        private static void SetVector(SerializedObject serialized, string path, Vector2 value)
        {
            SerializedProperty property = serialized.FindProperty(path);
            if (property != null) property.vector2Value = value;
        }

        private static string StateSpritePath(string name)
        {
            string folder = name.Split('-')[0] switch
            {
                "archery" => "Archery",
                "catch" => "Catch",
                "dodge" => "Dodge",
                "enter" => "EnterTarget",
                "flight" => "Flight",
                "grid" => "GridDodge",
                "jump" => "Jump",
                "lane" => "LaneDodge",
                "shoot" => "Shoot",
                _ => throw new ArgumentException($"No sprite folder for state sprite: {name}")
            };
            return $"{SpriteRootDirectory}/{folder}/{name}.svg";
        }

        private static Sprite Sprite(string name)
        {
            string path = name.StartsWith("Assets/", StringComparison.Ordinal)
                ? name
                : StateSpritePath(name);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path) ??
                AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            if (sprite == null) throw new InvalidOperationException($"Imported sprite could not be loaded: {path}");
            return sprite;
        }

        private static Sprite[] Sprites(params string[] names)
        {
            var sprites = new Sprite[names.Length];
            for (int index = 0; index < names.Length; index++) sprites[index] = Sprite(names[index]);
            return sprites;
        }
    }
}
