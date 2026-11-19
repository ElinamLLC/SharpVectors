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
    public sealed class MaskingPath11_TextCutoutMaskPracticalRenderingTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "masking-path-11-b.svg");

        [Test]
        public void MaskingPath11_BlueCircleWithTransparentAbc_IsRendered()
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

            Color blueCirclePoint = GetPixel(bitmap, 240, 150);
            Assert.That(IsStrongBlue(blueCirclePoint), Is.True,
                $"Expected visible blue paint inside masked circle. Pixel={blueCirclePoint}");

            Color outsideCirclePoint = GetPixel(bitmap, 195, 135);
            Assert.That(IsStrongBlue(outsideCirclePoint), Is.False,
                $"Expected non-blue checkerboard outside circular mask region. Pixel={outsideCirclePoint}");

            int nonBlueTextBandPixels = CountNonBluePixels(bitmap, 200, 170, 280, 210);
            Assert.That(nonBlueTextBandPixels, Is.GreaterThan(320),
                $"Expected visible transparent ABC cutout over checkerboard in text band. NonBluePixels={nonBlueTextBandPixels}");
        }

        private static int CountNonBluePixels(BitmapSource bitmap, int minX, int minY, int maxX, int maxY)
        {
            int count = 0;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Color pixel = GetPixel(bitmap, x, y);
                    if (pixel.A > 30 && !IsStrongBlue(pixel))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static bool IsStrongBlue(Color color)
        {
            return color.A > 30 && color.B >= 110 && color.B >= color.R + 35 && color.B >= color.G + 35;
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
