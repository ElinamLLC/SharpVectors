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
    public sealed class MaskingPath07_ClipPathCompositionPracticalRenderingTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "masking-path-07-b.svg");

        [Test]
        public void MaskingPath07_ClipPathComposition_RendersExpectedIntersectionsWithoutRedLeaks()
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

            // Left subtest: child clip-path on <use xlink:href="#c2"> must clip c2 by c1
            Color leftIntersectionBlue = GetPixel(bitmap, 145, 195);
            Color leftOutsideChildClip = GetPixel(bitmap, 170, 220);
            Color leftPathOuterBlue = GetPixel(bitmap, 40, 90);
            Color leftPathHoleTransparent = GetPixel(bitmap, 90, 140);

            Assert.That(IsStrongBlue(leftIntersectionBlue), Is.True,
                $"Expected blue in left intersection region. Pixel={leftIntersectionBlue}");
            Assert.That(IsStrongBlue(leftOutsideChildClip), Is.False,
                $"Expected no blue where child clip-path should exclude c2 outside c1. Pixel={leftOutsideChildClip}");
            Assert.That(IsStrongBlue(leftPathOuterBlue), Is.True,
                $"Expected blue in outer p1 clip region. Pixel={leftPathOuterBlue}");
            Assert.That(IsStrongBlue(leftPathHoleTransparent), Is.False,
                $"Expected transparency in p1 hole (evenodd). Pixel={leftPathHoleTransparent}");

            // Right subtest: clip-path on clipPath element should intersect with clipCircle1
            int rightBlueInsideCircle = CountStrongBluePixelsInCircle(bitmap, 350, 170, 50, 250, 70, 460, 280);
            int rightBlueOutsideCircle = CountStrongBluePixelsOutsideCircle(bitmap, 350, 170, 52, 250, 70, 460, 280);

            Assert.That(rightBlueInsideCircle, Is.GreaterThan(350),
                $"Expected visible blue coverage inside right clip circle. InsideBlue={rightBlueInsideCircle}");
            Assert.That(rightBlueOutsideCircle, Is.LessThan(220),
                $"Expected little to no blue outside right clip circle after clipPath intersection. OutsideBlue={rightBlueOutsideCircle}");

            int firstRedX;
            int firstRedY;
            int redLeakPixels = CountStrongRedPixels(bitmap, 15, 65, 465, 285, out firstRedX, out firstRedY);
            Assert.That(redLeakPixels, Is.LessThan(120),
                $"Expected no meaningful red leaks in subtests, but found {redLeakPixels} strong red pixels. FirstRed=({firstRedX},{firstRedY})");
        }

        private static int CountStrongRedPixels(BitmapSource bitmap, int minX, int minY, int maxX, int maxY, out int firstX, out int firstY)
        {
            int count = 0;
            firstX = -1;
            firstY = -1;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Color pixel = GetPixel(bitmap, x, y);
                    if (pixel.A > 30 && pixel.R >= 140 && pixel.R >= pixel.G + 35 && pixel.R >= pixel.B + 35)
                    {
                        if (firstX < 0)
                        {
                            firstX = x;
                            firstY = y;
                        }
                        count++;
                    }
                }
            }
            return count;
        }

        private static int CountStrongBluePixelsInCircle(BitmapSource bitmap, int centerX, int centerY, int radius,
            int minX, int minY, int maxX, int maxY)
        {
            int count = 0;
            int radiusSq = radius * radius;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int dx = x - centerX;
                    int dy = y - centerY;
                    if ((dx * dx) + (dy * dy) > radiusSq)
                    {
                        continue;
                    }

                    if (IsStrongBlue(GetPixel(bitmap, x, y)))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static int CountStrongBluePixelsOutsideCircle(BitmapSource bitmap, int centerX, int centerY, int radius,
            int minX, int minY, int maxX, int maxY)
        {
            int count = 0;
            int radiusSq = radius * radius;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int dx = x - centerX;
                    int dy = y - centerY;
                    if ((dx * dx) + (dy * dy) <= radiusSq)
                    {
                        continue;
                    }

                    if (IsStrongBlue(GetPixel(bitmap, x, y)))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static bool IsStrongBlue(Color color)
        {
            return color.A > 30 && color.B >= 110 && color.B >= color.R + 30 && color.B >= color.G + 30;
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
