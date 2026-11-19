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
    public sealed class StylingCss06b_LinkTextRenderingPracticalTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "styling-css-06-b.svg");

        [Test]
        public void StylingCss06b_RendersAnchorWrappedTexts()
        {
            if (!File.Exists(SvgPath))
            {
                Assert.Ignore($"W3C SVG file not found at {SvgPath}");
            }

            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            {
                drawing = reader.Read(SvgPath);
            }

            Assert.That(drawing, Is.Not.Null);

            BitmapSource bitmap = RenderToBitmap(drawing, 480, 360);

            int visitedInk = CountInk(bitmap, 20, 40, 200, 95);
            int unvisitedInk = CountInk(bitmap, 220, 40, 440, 95);
            int hoverInk = CountInk(bitmap, 20, 110, 230, 165);

            Assert.That(visitedInk, Is.GreaterThan(120), $"Expected 'Visited' link area to contain rendered text ink, found {visitedInk} pixels.");
            Assert.That(unvisitedInk, Is.GreaterThan(120), $"Expected 'Unvisited' link area to contain rendered text ink, found {unvisitedInk} pixels.");
            Assert.That(hoverInk, Is.GreaterThan(120), $"Expected 'Hover me' link area to contain rendered text ink, found {hoverInk} pixels.");
        }

        private static int CountInk(BitmapSource bitmap, int minX, int minY, int maxX, int maxY)
        {
            int count = 0;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Color pixel = GetPixel(bitmap, x, y);
                    if (pixel.A >= 20)
                    {
                        count++;
                    }
                }
            }

            return count;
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

        private static Color GetPixel(BitmapSource bitmap, int x, int y)
        {
            byte[] pixels = new byte[4];
            bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), pixels, 4, 0);
            return Color.FromArgb(pixels[3], pixels[2], pixels[1], pixels[0]);
        }
    }
}