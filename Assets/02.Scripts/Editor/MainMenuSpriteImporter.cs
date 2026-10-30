using UnityEditor;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Imports the main menu images written by Tools/IntroVideo (render_intro.py --export-menu) as crisp UI sprites,
    /// so a re-export never needs the importer settings fixed by hand.
    /// </summary>
    public sealed class MainMenuSpriteImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/Resources/UI/MainMenu/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
