using System.Collections;
using Multitask.Core;
using Multitask.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Multitask.Tests.PlayMode
{
    /// <summary>Catalog list, keys, colours and video (GAME_DESIGN_SPEC §6.3).</summary>
    public sealed class CatalogPlayModeTests : InputTestFixture
    {
        /// <summary>The control-group mark shown on a catalog row (exactly one of its three shapes is active).</summary>
        private static CatalogControlGroup ShownShape(UiView view, int row)
        {
            int found = -1;
            for (int group = 0; group < 3; group++)
            {
                if (!view.CatalogRowShapes[row * 3 + group].activeSelf) continue;
                Assert.That(found, Is.EqualTo(-1), $"row {row} shows two shapes");
                found = group;
            }

            Assert.That(found, Is.GreaterThanOrEqualTo(0), $"row {row} shows no shape");
            return (CatalogControlGroup)found;
        }

        private Keyboard keyboard;

        [UnityTest]
        public IEnumerator Catalog_ListKeysColoursAndVideo()
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.AccountStore.IsolateInMemory();
            controller.CompleteIntro();
            yield return PlayModeBoot.Wait(controller);
            controller.OpenCatalog();
            yield return PlayModeBoot.Wait(controller);
            UiView view = controller.View;

            Assert.That(controller.CatalogPageIndex, Is.Zero);
            Assert.That(view.CatalogRowNames[3].text, Is.EqualTo("받기"));
            Assert.That(view.CatalogRowFills[0].color, Is.EqualTo(MenuTheme.Green), "the chosen row is the screen colour");
            Assert.That(view.CatalogRowFills[1].color, Is.EqualTo(MenuTheme.Block));
            Assert.That(ShownShape(view, 0), Is.EqualTo(CatalogControlGroup.Axis), "dodge moves on one axis");
            Assert.That(ShownShape(view, 1), Is.EqualTo(CatalogControlGroup.Action), "click uses an action key");
            Assert.That(ShownShape(view, 9), Is.EqualTo(CatalogControlGroup.TwoAxis), "enter moves on two axes");
            Assert.That(view.CatalogRowTags[1].color, Is.EqualTo(MenuTheme.Block), "tags carry no colour code");
            Assert.That(view.CatalogVideoFallback.gameObject.activeSelf, Is.False, "every family has a video");
            Assert.That(controller.CatalogVideo.HasPoster, Is.True);

            yield return Tap(keyboard.downArrowKey);
            Assert.That(controller.CatalogPageIndex, Is.EqualTo(1));
            yield return Tap(keyboard.sKey);
            Assert.That(controller.CatalogPageIndex, Is.EqualTo(2));
            yield return Tap(keyboard.wKey);
            Assert.That(controller.CatalogPageIndex, Is.EqualTo(1));
            yield return Tap(keyboard.upArrowKey);
            yield return Tap(keyboard.upArrowKey);
            Assert.That(controller.CatalogPageIndex, Is.EqualTo(10), "the list wraps around");

            view.CatalogRows[3].onClick.Invoke();
            Assert.That(controller.CatalogPageIndex, Is.EqualTo(3));
            Assert.That(view.CatalogHeaderTitle.text, Is.EqualTo("받기"));
            Assert.That(view.CatalogHeaderInfo.text, Does.Contain("04 / 11"));
            Assert.That(view.CatalogDetailText.text, Does.StartWith("<b>조작</b>"));
            Assert.That(view.CatalogRowFills[3].color, Is.EqualTo(MenuTheme.Green));
            Assert.That(view.CatalogRowFills[0].color, Is.EqualTo(MenuTheme.Block));
            Assert.That(controller.CatalogVideo.FamilyId, Is.EqualTo("catch"));
            Assert.That(controller.CatalogVideo.HasPoster, Is.True);
            Assert.That(view.CatalogVideoImage.texture, Is.Not.Null, "the poster shows until the video has a frame");
            Assert.That(view.CatalogVideoFallback.gameObject.activeSelf, Is.False);

            yield return Tap(keyboard.enterKey);
            Assert.That(controller.Practice.IsSetupOpen, Is.True);
            yield return Tap(keyboard.downArrowKey);
            Assert.That(controller.CatalogPageIndex, Is.EqualTo(3), "list keys wait while the practice picker is open");
            yield return Tap(keyboard.escapeKey);
            Assert.That(controller.Practice.IsSetupOpen, Is.False);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Catalog));

            yield return Tap(keyboard.escapeKey);
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.MainMenu));
            yield return null;
            Assert.That(controller.CatalogVideo.FamilyId, Is.Null, "leaving the catalog stops the video");
            yield return PlayModeBoot.Unload(controller);
        }

        /// <summary>Press and release one key, each on its own frame, as the game reads WasPressedThisFrame.</summary>
        private IEnumerator Tap(KeyControl key)
        {
            Press(key, queueEventOnly: true);
            yield return null;
            Release(key, queueEventOnly: true);
            yield return null;
        }
    }
}
