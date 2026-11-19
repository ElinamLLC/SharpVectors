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
    public sealed class MaskingPath08_AllGreenPracticalRenderingTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "masking-path-08-b.svg");

        [Test]
        public void MaskingPath08_NineSubtests_RenderGreenWithoutRedLeaks()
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

            Point[] centers =
            {
                new Point(185, 125), new Point(235, 125), new Point(285, 125),
                new Point(185, 175), new Point(235, 175), new Point(285, 175),
                new Point(185, 225), new Point(235, 225), new Point(285, 225)
            };

            for (int i = 0; i < centers.Length; i++)
            {
                Color pixel = GetPixel(bitmap, (int)centers[i].X, (int)centers[i].Y);
                Assert.That(IsStrongGreen(pixel), Is.True,
                    $"Expected subtest cell {i + 1} center to be green. Pixel={pixel}");
            }

            int redPixels = CountStrongRedPixels(bitmap, 160, 100, 320, 260);
            Assert.That(redPixels, Is.LessThan(350),
                $"Expected little to no red in the 3x3 subtest area, but found {redPixels} strong-red pixels.");
        }

        private static int CountStrongRedPixels(BitmapSource bitmap, int minX, int minY, int maxX, int maxY)
        {
            int count = 0;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Color pixel = GetPixel(bitmap, x, y);
                    if (pixel.A > 30 && pixel.R >= 140 && pixel.R >= pixel.G + 35 && pixel.R >= pixel.B + 35)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static bool IsStrongGreen(Color color)
        {
            return color.A > 30 && color.G >= 120 && color.G >= color.R + 35 && color.G >= color.B + 35;
        }

        private static BitmapSource RenderToBitmap(Drawing drawing, int width, int height)
        {
            var visual = new DrawingVisual();
            using (DrawingContext context = visual.RenderOpen())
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
