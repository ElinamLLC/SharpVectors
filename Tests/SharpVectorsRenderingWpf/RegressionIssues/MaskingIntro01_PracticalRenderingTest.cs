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
    public sealed class MaskingIntro01_PracticalRenderingTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "masking-intro-01-f.svg");

        [Test]
        public void MaskingIntro01_MaskLuminanceAndStrokeAffectOutput()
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

            double topLeftLuma = GetPerceivedLumaOnWhite(GetPixel(bitmap, 210, 100));
            double bottomLeftLuma = GetPerceivedLumaOnWhite(GetPixel(bitmap, 210, 250));
            double topRightLuma = GetPerceivedLumaOnWhite(GetPixel(bitmap, 290, 100));
            double bottomRightLuma = GetPerceivedLumaOnWhite(GetPixel(bitmap, 290, 250));

            Assert.That(topLeftLuma, Is.LessThan(0.12),
                $"Expected upper-left clipped circle to remain dark. Luma={topLeftLuma:F3}");
            Assert.That(topRightLuma, Is.LessThan(0.12),
                $"Expected upper-right clipped circle to remain dark. Luma={topRightLuma:F3}");

            Assert.That(System.Math.Abs(topLeftLuma - topRightLuma), Is.LessThan(0.02),
                $"Expected top circles to be visually identical. Left={topLeftLuma:F3}, Right={topRightLuma:F3}");

            Assert.That(bottomLeftLuma, Is.GreaterThan(topLeftLuma + 0.65),
                $"Expected lower-left masked center to be lighter than upper-left clipped circle. Top={topLeftLuma:F3}, Bottom={bottomLeftLuma:F3}");

            Assert.That(bottomRightLuma, Is.GreaterThan(topRightLuma + 0.65),
                $"Expected lower-right masked center to be lighter than upper-right clipped circle. Top={topRightLuma:F3}, Bottom={bottomRightLuma:F3}");

            Assert.That(bottomLeftLuma, Is.GreaterThan(0.80),
                $"Expected lower-left masked center to be very light. Luma={bottomLeftLuma:F3}");
            Assert.That(bottomRightLuma, Is.GreaterThan(0.80),
                $"Expected lower-right masked center to be very light. Luma={bottomRightLuma:F3}");

            Assert.That(System.Math.Abs(bottomLeftLuma - bottomRightLuma), Is.LessThan(0.03),
                $"Expected lower-left center hole to match lower-right center tone. Left={bottomLeftLuma:F3}, Right={bottomRightLuma:F3}");

            int bottomInk = CountInk(bitmap, 145, 190, 355, 325, 5);
            Assert.That(bottomInk, Is.GreaterThan(4500),
                $"Expected masked lower circles to render visible content, but found only {bottomInk} ink pixels.");

            int leftStrokeRingDarkPixels = CountDarkPixelsInAnnulus(bitmap, 210, 250, 46, 58, 0.84);
            int rightNoStrokeRingDarkPixels = CountDarkPixelsInAnnulus(bitmap, 290, 250, 46, 58, 0.84);

            Assert.That(leftStrokeRingDarkPixels, Is.GreaterThan(150),
                $"Expected lower-left masked ring to remain visibly rendered. LeftRing={leftStrokeRingDarkPixels}");

            Assert.That(System.Math.Abs(leftStrokeRingDarkPixels - rightNoStrokeRingDarkPixels), Is.LessThan(400),
                $"Expected lower ring darkness to stay within a similar lightness band while tuning mask behavior. LeftRing={leftStrokeRingDarkPixels}, RightRing={rightNoStrokeRingDarkPixels}");
        }

        private static int CountDarkPixelsInAnnulus(BitmapSource bitmap, int centerX, int centerY, int minRadius, int maxRadius, double lumaThreshold)
        {
            int count = 0;
            int minRadiusSq = minRadius * minRadius;
            int maxRadiusSq = maxRadius * maxRadius;

            for (int y = centerY - maxRadius; y <= centerY + maxRadius; y++)
            {
                for (int x = centerX - maxRadius; x <= centerX + maxRadius; x++)
                {
                    int dx = x - centerX;
                    int dy = y - centerY;
                    int distanceSq = (dx * dx) + (dy * dy);
                    if (distanceSq < minRadiusSq || distanceSq > maxRadiusSq)
                    {
                        continue;
                    }

                    double luma = GetPerceivedLumaOnWhite(GetPixel(bitmap, x, y));
                    if (luma < lumaThreshold)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static int CountInk(BitmapSource bitmap, int minX, int minY, int maxX, int maxY, byte alphaThreshold)
        {
            int count = 0;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Color pixel = GetPixel(bitmap, x, y);
                    if (pixel.A > alphaThreshold)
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

        private static double GetPerceivedLumaOnWhite(Color color)
        {
            double alpha = color.A / 255.0;

            double r = ((color.R / 255.0) * alpha) + (1.0 - alpha);
            double g = ((color.G / 255.0) * alpha) + (1.0 - alpha);
            double b = ((color.B / 255.0) * alpha) + (1.0 - alpha);

            return (0.2126 * r) + (0.7152 * g) + (0.0722 * b);
        }
    }
}