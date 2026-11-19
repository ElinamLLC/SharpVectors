using System.IO;
using System.Threading;
using NUnit.Framework;
using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SharpVectors.Rendering.Wpf.Tests.RegressionIssues
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public sealed class StructUse10_PracticalRenderingTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "struct-use-10-f.svg");
        private static readonly string ReferencePath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "png", "struct-use-10-f.png");

        [Test]
        public void StructUse10F_RendersSuccessfully()
        {
            if (!File.Exists(SvgPath))
            {
                Assert.Ignore($"W3C SVG file not found at {SvgPath}");
            }

            var settings = new WpfDrawingSettings { IncludeRuntime = false };
            using (var reader = new FileSvgReader(settings))
            {
                var drawing = reader.Read(SvgPath);

                Assert.That(drawing, Is.Not.Null);
                Assert.That(drawing.Bounds.Width, Is.GreaterThan(0));
                Assert.That(drawing.Bounds.Height, Is.GreaterThan(0));
                Assert.That(drawing.Bounds.Width, Is.EqualTo(480).Within(1));
                Assert.That(drawing.Bounds.Height, Is.EqualTo(360).Within(1));
            }
        }

        [Test]
        public void StructUse10F_MatchesReferenceAtKeyPixels()
        {
            if (!File.Exists(SvgPath))
            {
                Assert.Ignore($"W3C SVG file not found at {SvgPath}");
            }

            if (!File.Exists(ReferencePath))
            {
                Assert.Ignore($"W3C reference PNG not found at {ReferencePath}");
            }

            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            {
                drawing = reader.Read(SvgPath);
            }

            Assert.That(drawing, Is.Not.Null);

            BitmapSource actual = RenderToBitmap(drawing, 480, 360);
            BitmapSource expected = LoadBitmap(ReferencePath);

            AssertPixelNear(actual, expected, 90, 150, 25, "first rectangle center");
            AssertPixelNear(actual, expected, 240, 150, 25, "second rectangle center");
            AssertPixelNear(actual, expected, 390, 150, 25, "third rectangle center");
            AssertPixelNear(actual, expected, 40, 150, 25, "first rectangle stroke");
            AssertPixelNear(actual, expected, 190, 150, 25, "second rectangle stroke");
            AssertPixelNear(actual, expected, 340, 150, 25, "third rectangle stroke");
        }

        private static BitmapSource LoadBitmap(string path)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new System.Uri(path, System.UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            return image;
        }

        private static BitmapSource RenderToBitmap(Drawing drawing, int width, int height)
        {
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                context.DrawDrawing(drawing);
            }

            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }

        private static void AssertPixelNear(BitmapSource actual, BitmapSource expected, int x, int y, int tolerance, string label)
        {
            var actualPixel = GetPixel(actual, x, y);
            var expectedPixel = GetPixel(expected, x, y);

            int dr = System.Math.Abs(actualPixel.R - expectedPixel.R);
            int dg = System.Math.Abs(actualPixel.G - expectedPixel.G);
            int db = System.Math.Abs(actualPixel.B - expectedPixel.B);

            Assert.That(dr <= tolerance && dg <= tolerance && db <= tolerance,
                $"Pixel mismatch at {label} ({x},{y}). " +
                $"Actual RGB=({actualPixel.R},{actualPixel.G},{actualPixel.B}), " +
                $"Expected RGB=({expectedPixel.R},{expectedPixel.G},{expectedPixel.B}), " +
                $"Diff=({dr},{dg},{db}), tolerance={tolerance}");
        }

        private static Color GetPixel(BitmapSource bitmap, int x, int y)
        {
            byte[] pixels = new byte[4];
            bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), pixels, 4, 0);
            return Color.FromArgb(pixels[3], pixels[2], pixels[1], pixels[0]);
        }
    }
}
