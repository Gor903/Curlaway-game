using Curlaway.UI;
using NUnit.Framework;
using UnityEngine;

namespace Curlaway.Tests.UI
{
    public class WideScreenColumnTests
    {
        GameObject screen;
        RectTransform button;
        RectTransform decor;
        RectTransform back;
        WideScreenColumn column;

        [SetUp]
        public void SetUp()
        {
            screen = new GameObject("Screen", typeof(RectTransform));
            button = Child(new Vector2(0.2f, 0.5f), new Vector2(0.8f, 0.6f));
            decor = Child(Vector2.zero, Vector2.one);
            back = Child(new Vector2(0f, 0.9f), new Vector2(0f, 0.9f));
            column = screen.AddComponent<WideScreenColumn>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(screen);

        [Test]
        public void APhoneScreenIsLeftAsBuilt()
        {
            Resize(1080f, 2340f);

            Assert.AreEqual(0.2f, button.anchorMin.x, 1e-4f);
            Assert.AreEqual(0.8f, button.anchorMax.x, 1e-4f);
        }

        [Test]
        public void AWideScreenNarrowsOnlyTheInsetChildren()
        {
            Resize(1800f, 1600f);

            Assert.AreEqual(0.35f, button.anchorMin.x, 1e-4f);
            Assert.AreEqual(0.65f, button.anchorMax.x, 1e-4f);
            Assert.AreEqual(0f, decor.anchorMin.x);
            Assert.AreEqual(1f, decor.anchorMax.x);
            Assert.AreEqual(0f, back.anchorMin.x);
        }

        [Test]
        public void FoldingAgainRestoresTheBuiltWidth()
        {
            Resize(1800f, 1600f);
            Resize(1800f, 1600f);
            Resize(1080f, 2340f);

            Assert.AreEqual(0.2f, button.anchorMin.x, 1e-4f);
            Assert.AreEqual(0.8f, button.anchorMax.x, 1e-4f);
        }

        void Resize(float width, float height)
        {
            ((RectTransform)screen.transform).sizeDelta = new Vector2(width, height);
            column.Apply();
        }

        RectTransform Child(Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject("Child", typeof(RectTransform)).transform;
            rect.SetParent(screen.transform, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            return rect;
        }
    }
}
