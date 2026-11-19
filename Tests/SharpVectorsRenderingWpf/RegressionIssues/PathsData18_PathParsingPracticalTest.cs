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
    public sealed class PathsData18_PathParsingPracticalTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "paths-data-18-f.svg");

        [TestCase(false)]
        [TestCase(true)]
        public void PathsData18_BlackLineRangesMatchExpectedParsing(bool optimizePath)
        {
            if (!File.Exists(SvgPath))
            {
                Assert.Ignore($"W3C SVG file not found at {SvgPath}");
            }

            var settings = new WpfDrawingSettings
            {
                IncludeRuntime = false,
                OptimizePath = optimizePath
            };

            DrawingGroup drawing;
            using (var reader = new FileSvgReader(settings))
            {
                drawing = reader.Read(SvgPath);
            }

            Assert.That(drawing, Is.Not.Null);

            BitmapSource bitmap = RenderToBitmap(drawing, 480, 360);

            int[] scanYs = { 50, 90, 130, 170, 210, 250, 290 };
            (int min, int max)[] expectedRanges =
            {
                (220, 380),
                (220, 380),
                (220, 380),
                (220, 380),
                (65, 384),
                (140, 300),
                (220, 380)
            };

            const int tolerance = 6;

            for (int i = 0; i < scanYs.Length; i++)
            {
                int y = scanYs[i];
                (int min, int max) actual = GetDarkRange(bitmap, y - 4, y + 4, 40, 440);
                (int min, int max) expected = expectedRanges[i];

                Assert.That(actual.min, Is.Not.EqualTo(-1),
                    $"No black line detected near y={y} with OptimizePath={optimizePath}.");

                Assert.That(actual.min, Is.InRange(expected.min - tolerance, expected.min + tolerance),
                    $"Black line start mismatch near y={y} with OptimizePath={optimizePath}. Expected ~{expected.min}, got {actual.min}.");

                Assert.That(actual.max, Is.InRange(expected.max - tolerance, expected.max + tolerance),
                    $"Black line end mismatch near y={y} with OptimizePath={optimizePath}. Expected ~{expected.max}, got {actual.max}.");
            }
        }

        private static (int min, int max) GetDarkRange(BitmapSource bitmap, int minY, int maxY, int minX, int maxX)
        {
            int width = maxX - minX + 1;
            int[] darkCounts = new int[width];

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Color pixel = GetPixel(bitmap, x, y);
                    if (pixel.A < 80)
                    {
                        continue;
                    }

                    if (pixel.R <= 60 && pixel.G <= 60 && pixel.B <= 60)
                    {
                        darkCounts[x - minX]++;
                    }
                }
            }

            int bestStart = -1;
            int bestEnd = -1;
            int currentStart = -1;
            int minBandHits = 2;

            for (int i = 0; i < darkCounts.Length; i++)
            {
                bool isDarkColumn = darkCounts[i] >= minBandHits;
                if (isDarkColumn)
                {
                    if (currentStart < 0)
                    {
                        currentStart = i;
                    }
                }
                else if (currentStart >= 0)
                {
                    int currentEnd = i - 1;
                    if (bestStart < 0 || (currentEnd - currentStart) > (bestEnd - bestStart))
                    {
                        bestStart = currentStart;
                        bestEnd = currentEnd;
                    }
                    currentStart = -1;
                }
            }

            if (currentStart >= 0)
            {
                int currentEnd = darkCounts.Length - 1;
                if (bestStart < 0 || (currentEnd - currentStart) > (bestEnd - bestStart))
                {
                    bestStart = currentStart;
                    bestEnd = currentEnd;
                }
            }

            if (bestStart < 0 || bestEnd < 0)
            {
                return (-1, -1);
            }

            return (bestStart + minX, bestEnd + minX);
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