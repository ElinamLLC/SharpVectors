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
    public sealed class PaintingControl02_DashOverlayPracticalRenderingTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "painting-control-02-f.svg");

        [Test]
        public void PaintingControl02_DashOverlays_ShowBlackAndOrangeWithoutGaps()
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

            AssertLineHasNoGapsAndTwoColors(bitmap, 100, 110, 180, "dasharray directionality line");
            AssertLineHasNoGapsAndTwoColors(bitmap, 200, 110, 180, "dashoffset directionality line");
        }

        private static void AssertLineHasNoGapsAndTwoColors(BitmapSource bitmap, int x, int minY, int maxY, string name)
        {
            int gapPixels = 0;
            int blackPixels = 0;
            int orangePixels = 0;

            for (int y = minY; y <= maxY; y++)
            {
                Color pixel = GetPixel(bitmap, x, y);

                if (pixel.A < 180)
                {
                    gapPixels++;
                    continue;
                }

                bool isBlack = pixel.R <= 50 && pixel.G <= 50 && pixel.B <= 50;
                bool isOrange = pixel.R >= 180 && pixel.G >= 90 && pixel.G <= 210 && pixel.B <= 80;

                if (isBlack)
                {
                    blackPixels++;
                }
                else if (isOrange)
                {
                    orangePixels++;
                }
            }

            Assert.That(gapPixels, Is.LessThanOrEqualTo(2),
                $"Expected no white/transparent gaps on {name}, but found {gapPixels} gap pixels.");
            Assert.That(blackPixels, Is.GreaterThan(15),
                $"Expected visible black dash segments on {name}, but found only {blackPixels} pixels.");
            Assert.That(orangePixels, Is.GreaterThan(15),
                $"Expected visible orange dash segments on {name}, but found only {orangePixels} pixels.");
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