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
    public sealed class MaskingPath06_ImageClipPropertyPracticalRenderingTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "masking-path-06-b.svg");

        [Test]
        public void MaskingPath06_ClipProperty_ClipsRasterAndSvgImagesToInsetRect()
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

            Color topOutside = GetPixel(bitmap, 40, 80);
            Color topInside = GetPixel(bitmap, 70, 80);
            Color topOutsideRight = GetPixel(bitmap, 230, 80);
            Color topOutsideBottom = GetPixel(bitmap, 70, 160);

            Assert.That(topOutside.A, Is.LessThan(20),
                $"Expected raster image to be clipped outside red inset rectangle. Alpha={topOutside.A}");
            Assert.That(topInside.A, Is.GreaterThan(180),
                $"Expected raster image content inside red inset rectangle. Alpha={topInside.A}");
            Assert.That(topOutsideRight.A, Is.LessThan(20),
                $"Expected raster image to be clipped at the right side of the red inset rectangle. Alpha={topOutsideRight.A}");
            Assert.That(topOutsideBottom.A, Is.LessThan(20),
                $"Expected raster image to be clipped at the bottom side of the red inset rectangle. Alpha={topOutsideBottom.A}");

            Color bottomOutside = GetPixel(bitmap, 250, 230);
            Color bottomInside = GetPixel(bitmap, 280, 230);
            Color bottomOutsideRight = GetPixel(bitmap, 440, 230);
            Color bottomOutsideBottom = GetPixel(bitmap, 280, 305);

            Assert.That(bottomOutside.A, Is.LessThan(20),
                $"Expected SVG image to be clipped outside red inset rectangle. Alpha={bottomOutside.A}");
            Assert.That(bottomInside.A, Is.GreaterThan(180),
                $"Expected SVG image content inside red inset rectangle. Alpha={bottomInside.A}");
            Assert.That(bottomOutsideRight.A, Is.LessThan(20),
                $"Expected SVG image to be clipped at the right side of the red inset rectangle. Alpha={bottomOutsideRight.A}");
            Assert.That(bottomOutsideBottom.A, Is.LessThan(20),
                $"Expected SVG image to be clipped at the bottom side of the red inset rectangle. Alpha={bottomOutsideBottom.A}");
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
