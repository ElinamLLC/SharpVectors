using System.IO;
using System.Threading;
using NUnit.Framework;
using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Text;

namespace SharpVectors.Rendering.Wpf.Tests.RegressionIssues
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public sealed class CoordsViewAttr04_PracticalRenderingTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "coords-viewattr-04-f.svg");
        private static readonly string ReferencePath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "png", "coords-viewattr-04-f.png");

        [Test]
        public void CoordsViewAttr04_MatchesReferenceAtKeyPixels()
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

            var failures = new List<string>();
            AssertPixelNear(actual, expected, 40, 90, 30, "none mode sample", failures);
            AssertPixelNear(actual, expected, 145, 95, 30, "meet xMin sample", failures);
            AssertPixelNear(actual, expected, 215, 95, 30, "meet xMid sample", failures);
            AssertPixelNear(actual, expected, 155, 145, 30, "meet xMax sample", failures);
            AssertPixelNear(actual, expected, 315, 95, 30, "meet yMin sample", failures);
            AssertPixelNear(actual, expected, 365, 110, 30, "meet yMid sample", failures);
            AssertPixelNear(actual, expected, 415, 130, 30, "meet yMax sample", failures);
            AssertPixelNear(actual, expected, 135, 245, 30, "slice xMin sample", failures);
            AssertPixelNear(actual, expected, 185, 245, 30, "slice xMid sample", failures);
            AssertPixelNear(actual, expected, 235, 245, 30, "slice xMax sample", failures);
            AssertPixelNear(actual, expected, 325, 235, 30, "slice yMin sample", failures);
            AssertPixelNear(actual, expected, 395, 235, 30, "slice yMid sample", failures);
            AssertPixelNear(actual, expected, 325, 285, 30, "slice yMax sample", failures);

            if (failures.Count > 0)
            {
                var message = new StringBuilder();
                message.AppendLine("Pixel mismatches detected:");
                foreach (string failure in failures)
                {
                    message.AppendLine(failure);
                }

                Assert.Fail(message.ToString());
            }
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

        private static void AssertPixelNear(BitmapSource actual, BitmapSource expected, int x, int y, int tolerance, string label, List<string> failures)
        {
            var actualPixel = GetPixel(actual, x, y);
            var expectedPixel = GetPixel(expected, x, y);

            int dr = System.Math.Abs(actualPixel.R - expectedPixel.R);
            int dg = System.Math.Abs(actualPixel.G - expectedPixel.G);
            int db = System.Math.Abs(actualPixel.B - expectedPixel.B);

            if (!(dr <= tolerance && dg <= tolerance && db <= tolerance))
            {
                failures.Add(
                    $"- {label} ({x},{y}): Actual RGB=({actualPixel.R},{actualPixel.G},{actualPixel.B}), " +
                    $"Expected RGB=({expectedPixel.R},{expectedPixel.G},{expectedPixel.B}), " +
                    $"Diff=({dr},{dg},{db}), tolerance={tolerance}");
            }
        }

        private static Color GetPixel(BitmapSource bitmap, int x, int y)
        {
            byte[] pixels = new byte[4];
            bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), pixels, 4, 0);
            return Color.FromArgb(pixels[3], pixels[2], pixels[1], pixels[0]);
        }

    }
}