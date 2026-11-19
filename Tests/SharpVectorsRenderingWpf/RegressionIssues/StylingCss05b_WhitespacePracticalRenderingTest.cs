using System.IO;
using System.Threading;
using System.Collections.Generic;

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
    public sealed class StylingCss05b_WhitespacePracticalRenderingTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "styling-css-05-b.svg");

        [Test]
        public void StylingCss05b_PreservesSpaceBetweenBonAndAvantMidi()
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

            BitmapSource actual = RenderToBitmap(drawing, 480, 360);

            int maxWordGap = FindMaxBlueWordGap(actual, 120, 340, 150, 240);

            Assert.That(maxWordGap, Is.GreaterThanOrEqualTo(8),
                $"Expected a visible gap between 'Bon' and 'avant-midi', but max detected blue-word gap was {maxWordGap}px.");
        }

        private static int FindMaxBlueWordGap(BitmapSource bitmap, int minX, int maxX, int minY, int maxY)
        {
            int maxGap = 0;

            for (int y = minY; y <= maxY; y++)
            {
                List<(int Start, int End)> runs = GetBlueRuns(bitmap, y, minX, maxX);
                if (runs.Count < 2)
                {
                    continue;
                }

                for (int i = 0; i < runs.Count - 1; i++)
                {
                    int leftLen = runs[i].End - runs[i].Start + 1;
                    int rightLen = runs[i + 1].End - runs[i + 1].Start + 1;
                    if (leftLen < 3 || rightLen < 3)
                    {
                        continue;
                    }

                    int gap = runs[i + 1].Start - runs[i].End - 1;
                    if (gap > maxGap)
                    {
                        maxGap = gap;
                    }
                }
            }

            return maxGap;
        }

        private static List<(int Start, int End)> GetBlueRuns(BitmapSource bitmap, int y, int minX, int maxX)
        {
            var runs = new List<(int Start, int End)>();

            bool inRun = false;
            int start = 0;

            for (int x = minX; x <= maxX; x++)
            {
                Color pixel = GetPixel(bitmap, x, y);
                bool isBlue = pixel.A >= 6 && pixel.B >= pixel.R + 20 && pixel.B >= pixel.G + 20;

                if (isBlue && !inRun)
                {
                    inRun = true;
                    start = x;
                }
                else if (!isBlue && inRun)
                {
                    inRun = false;
                    runs.Add((start, x - 1));
                }
            }

            if (inRun)
            {
                runs.Add((start, maxX));
            }

            return runs;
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