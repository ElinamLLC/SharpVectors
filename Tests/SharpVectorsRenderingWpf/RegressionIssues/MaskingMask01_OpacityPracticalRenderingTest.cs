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
    public sealed class MaskingMask01_OpacityPracticalRenderingTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "masking-mask-01-b.svg");

        [Test]
        public void MaskingMask01_UniformMaskMatchesUniformFillOpacity()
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

            Color gradientTop = GetPixel(bitmap, 80, 55);
            Color gradientBottom = GetPixel(bitmap, 80, 105);
            Color maskedHalf = GetPixel(bitmap, 80, 135);
            Color fillHalf = GetPixel(bitmap, 80, 175);

            Assert.That(gradientTop.G, Is.GreaterThanOrEqualTo(gradientBottom.G),
                $"Expected gradient top to be at least as opaque as gradient bottom. Top={gradientTop}, Bottom={gradientBottom}");
            Assert.That(gradientTop.R, Is.LessThanOrEqualTo(gradientBottom.R),
                $"Expected gradient top red contribution to be no greater than gradient bottom. Top={gradientTop}, Bottom={gradientBottom}");

            Assert.That(System.Math.Abs(maskedHalf.R - fillHalf.R), Is.LessThanOrEqualTo(10),
                $"Expected masked 50% rectangle red channel to match direct 50% fill. MaskedR={maskedHalf.R}, FillR={fillHalf.R}");
            Assert.That(System.Math.Abs(maskedHalf.G - fillHalf.G), Is.LessThanOrEqualTo(10),
                $"Expected masked 50% rectangle green channel to match direct 50% fill. MaskedG={maskedHalf.G}, FillG={fillHalf.G}");
            Assert.That(System.Math.Abs(maskedHalf.B - fillHalf.B), Is.LessThanOrEqualTo(10),
                $"Expected masked 50% rectangle blue channel to match direct 50% fill. MaskedB={maskedHalf.B}, FillB={fillHalf.B}");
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