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
    public sealed class StylingCss06b_DynamicPseudoPracticalRenderingTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "styling-css-06-b.svg");

        [Test]
        public void StylingCss06b_DoesNotRenderGreenViewportOverlay()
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

            int total = bitmap.PixelWidth * bitmap.PixelHeight;
            int nonTransparent = 0;
            int strongGreen = 0;

            byte[] pixels = new byte[bitmap.PixelHeight * bitmap.PixelWidth * 4];
            bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);

            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte b = pixels[i + 0];
                byte g = pixels[i + 1];
                byte r = pixels[i + 2];
                byte a = pixels[i + 3];

                if (a < 10)
                {
                    continue;
                }

                nonTransparent++;

                if (g >= 180 && g >= r + 50 && g >= b + 50)
                {
                    strongGreen++;
                }
            }

            double coverageRatio = (double)nonTransparent / total;
            double greenRatio = nonTransparent == 0 ? 0 : (double)strongGreen / nonTransparent;

            Assert.That(coverageRatio, Is.LessThan(0.50),
                $"Unexpected large painted coverage ({coverageRatio:P1}); possible viewport-filling overlay.");

            Assert.That(greenRatio, Is.LessThan(0.60),
                $"Unexpected dominant green paint ratio ({greenRatio:P1}); dynamic pseudo-class may be over-matching.");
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
    }
}