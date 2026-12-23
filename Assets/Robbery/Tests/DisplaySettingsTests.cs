using NUnit.Framework;
using UnityEngine;

namespace RobAndRepeat.Tests
{
    public class DisplaySettingsTests
    {
        [TestCase(0f,.06f,1.7f)]
        [TestCase(.5f,.12f,3.4f)]
        [TestCase(1f,.24f,6.8f)]
        public void CameraAndMenuScaleAroundTheirDefaults(float level,float camera,float pointer)
        {
            Assert.AreEqual(camera,Robbery.CameraSpeed(level),.00001f);
            Assert.AreEqual(pointer,Robbery.PointerSpeed(level),.00001f);
        }

        [Test]
        public void WindowStartsAtEightyPercentAndRemembersManualResize()
        {
            Assert.AreEqual(new Vector2Int(2400,1500),DisplaySettings.WindowSize(3000,1875,0,0));
            Assert.AreEqual(new Vector2Int(1536,864),DisplaySettings.WindowSize(3000,1875,1536,864));
        }

        [Test]
        public void SmallerDisplayBoundsOldWindow()
        {
            Assert.AreEqual(new Vector2Int(1216,648),DisplaySettings.WindowSize(1280,720,2400,1500));
            Assert.AreEqual(new Vector2Int(608,360),DisplaySettings.WindowSize(640,400,5,10));
        }

        [Test]
        public void OptionsWrapAndBadPreferencesReturnToTheDefault()
        {
            int[] choices={1,2,4};
            Assert.AreEqual(2,DisplaySettings.Select(choices,99,0,2));
            Assert.AreEqual(4,DisplaySettings.Select(choices,1,-1,2));
            Assert.AreEqual(1,DisplaySettings.Select(choices,4,1,2));
        }
    }
}
