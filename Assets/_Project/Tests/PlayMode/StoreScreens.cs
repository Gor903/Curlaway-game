#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Curlaway.Ads;
using Curlaway.App;
using Curlaway.Gameplay;
using Curlaway.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Curlaway.Tests.PlayMode
{
    // Draws the App Store pictures at every size Apple lists; .github/workflows/store-screens.yml runs it with graphics on.
    // The canvas goes through the board camera into a texture, because a batch editor has no Game view to resize.
    [Category("Device")]
    [Category("StoreScreens")]
    public class StoreScreens : GameTestFixture
    {
        const string OutputDirectory = ".artifacts/screenshots";
        const int ClearedLevels = 62;
        const int Hints = 8;
        const int SumieStyle = 2;
        const int OceanStyle = 3;
        const int JpegQuality = 95;
        const int Samples = 4;

        RenderTexture target;
        float shippedTopBar;

        // Pixels; top and bottom are the insets iOS reports there (App Store Connect Help, screenshot specifications).
        [UnityTest]
        public IEnumerator Shoot([ValueSource(nameof(Sizes))] Size size)
        {
            AppController.AdServiceOverride = new EditorAdService();
            AppController.PurchaseServiceOverride = new EditorPurchaseService();
            yield return Boot(ClearedLevels, Hints);
            Time.timeScale = 1f;
            Frame(size);

            yield return Save(size, "01-home");
            Assert.IsTrue(app.OpenLevel(ClearedLevels));
            yield return Save(size, "02-level");
            // Lines take their colours when a level opens, so the style goes first, as it does in play.
            Assert.IsTrue(app.ChooseStyle(OceanStyle));
            Assert.IsTrue(app.OpenLevel(ClearedLevels));
            yield return Save(size, "03-level-ocean");
            Assert.IsTrue(app.ChooseStyle(SumieStyle));
            Assert.IsTrue(app.OpenLevel(ClearedLevels));
            yield return Save(size, "04-level-sumie");
            Assert.IsTrue(app.ChooseStyle(0));
            app.OpenStyles();
            yield return Save(size, "05-styles");
            app.OpenLevels();
            yield return Save(size, "06-levels");
            app.OpenShop();
            yield return Save(size, "extra-shop");
        }

        public override void TearDown()
        {
            if (controller != null && shippedTopBar > 0f) controller.Config.topBarFraction = shippedTopBar;
            if (controller != null) controller.Camera.GetComponent<Camera>().targetTexture = null;
            if (target != null) target.Release();
            base.TearDown();
        }

        void Frame(Size size)
        {
            target = new RenderTexture(size.Width, size.Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = Samples };
            Camera camera = controller.Camera.GetComponent<Camera>();
            camera.targetTexture = target;

            var fitter = Object.FindAnyObjectByType<SafeAreaFitter>();
            var safe = (RectTransform)fitter.transform;
            Canvas canvas = safe.GetComponentInParent<Canvas>().rootCanvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 1000;

            // The editor's own safe area is the whole screen, so the device's insets go in by hand.
            fitter.enabled = false;
            safe.anchorMin = new Vector2(0f, (float)size.Bottom / size.Height);
            safe.anchorMax = new Vector2(1f, 1f - (float)size.Top / size.Height);
            shippedTopBar = controller.Config.topBarFraction;
            controller.Config.topBarFraction = ViewMath.TopReserved(shippedTopBar, size.Height - size.Top, size.Height - size.Top - size.Bottom, size.Height);
        }

        IEnumerator Save(Size size, string name)
        {
            for (int i = 0; i < 5; i++) yield return null;
            Camera camera = controller.Camera.GetComponent<Camera>();
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(size.Width, size.Height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, size.Width, size.Height), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            string folder = Path.Combine(OutputDirectory, size.Name);
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), picture.EncodeToJPG(JpegQuality));
            Object.Destroy(picture);
        }

        public readonly struct Size
        {
            public readonly string Name;
            public readonly int Width;
            public readonly int Height;
            public readonly int Top;
            public readonly int Bottom;

            public Size(string name, int width, int height, int top, int bottom)
            {
                Name = name;
                Width = width;
                Height = height;
                Top = top;
                Bottom = bottom;
            }

            public override string ToString() => Name;
        }

        static readonly Size[] Sizes =
        {
            new Size("iphone-dynamic-island-large", 1320, 2868, 186, 102),
            new Size("iphone-dynamic-island-medium", 1206, 2622, 186, 102),
            new Size("iphone-face-id-large", 1284, 2778, 141, 102),
            new Size("iphone-face-id-medium", 1170, 2532, 141, 102),
            new Size("iphone-home-button-large", 1242, 2208, 0, 0),
            new Size("iphone-home-button-medium", 750, 1334, 0, 0),
            new Size("iphone-home-button-4", 640, 1136, 0, 0),
            new Size("iphone-home-button-3-5", 640, 960, 0, 0),
            new Size("iphone-duo-outer", 1398, 2034, 60, 60),
            new Size("iphone-duo-inner", 2007, 2853, 60, 60),
            new Size("ipad-13", 2064, 2752, 48, 40),
            new Size("ipad-12-9", 2048, 2732, 48, 40),
            new Size("ipad-11", 1668, 2420, 48, 40),
            new Size("ipad-10-5", 1668, 2224, 0, 0),
            new Size("ipad-9-7", 1536, 2048, 0, 0),
        };
    }
}
#endif
