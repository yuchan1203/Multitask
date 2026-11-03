using Multitask.UI;
using NUnit.Framework;

namespace Multitask.Tests.EditMode
{
    public sealed class SettingsLabelEditModeTests
    {
        [Test]
        public void SettingsLabels_ToggleLabelsSayCurrentState()
        {
            Assert.That(SettingsLabelPresentation.Effects(true), Is.EqualTo("효과음 켜짐"));
            Assert.That(SettingsLabelPresentation.Effects(false), Is.EqualTo("효과음 꺼짐"));
            Assert.That(SettingsLabelPresentation.Fullscreen(true), Is.EqualTo("전체 화면"));
            Assert.That(SettingsLabelPresentation.Fullscreen(false), Is.EqualTo("창 모드"));
        }

        [Test]
        public void SettingsLabels_VolumeRoundsToWholePercentAndClamps()
        {
            Assert.That(SettingsLabelPresentation.Volume(0f), Is.EqualTo("효과음 0%"));
            Assert.That(SettingsLabelPresentation.Volume(0.65f), Is.EqualTo("효과음 65%"));
            Assert.That(SettingsLabelPresentation.Volume(1f), Is.EqualTo("효과음 100%"));
            Assert.That(SettingsLabelPresentation.Volume(-0.5f), Is.EqualTo("효과음 0%"));
            Assert.That(SettingsLabelPresentation.Volume(1.5f), Is.EqualTo("효과음 100%"));
            Assert.That(SettingsLabelPresentation.MusicVolume(0.65f), Is.EqualTo("배경음악 65%"));
            Assert.That(SettingsLabelPresentation.MusicVolume(-1f), Is.EqualTo("배경음악 0%"));
        }

        [Test]
        public void SettingsLabels_ResolutionKeepsServiceLabelAndFallsBack()
        {
            Assert.That(SettingsLabelPresentation.Resolution("2560 x 1440"), Is.EqualTo("해상도 2560 x 1440"));
            Assert.That(SettingsLabelPresentation.Resolution(null),
                Is.EqualTo($"해상도 {SettingsLabelPresentation.DefaultResolutionLabel}"));
        }

        [Test]
        public void SettingsLabels_SurviveRuntimeFontSubstitution()
        {
            // 라벨은 TMP 폰트에 없는 글리프를 치환하는 FormatForDisplay를 거친다. 통과 후에도 문자열이 그대로여야 한다.
            Assert.That(RuntimeFontProvider.FormatForDisplay(SettingsLabelPresentation.Effects(true)),
                Is.EqualTo("효과음 켜짐"));
            Assert.That(RuntimeFontProvider.FormatForDisplay(SettingsLabelPresentation.Resolution("1920 x 1080")),
                Is.EqualTo("해상도 1920 x 1080"));
        }
    }
}
