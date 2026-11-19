using System.IO;
using System.Threading;

using NUnit.Framework;

using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;
using SharpVectors.Runtime;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SharpVectors.Rendering.Wpf.Tests.RegressionIssues
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public sealed class StructFragTiny_PracticalRenderingTest
    {
        [TestCase("struct-frag-02-t.svg")]
        [TestCase("struct-frag-03-t.svg")]
        public void StructFragTiny_RendersNonEmptyDrawing(string fileName)
        {
            string svgPath = TestFileLocator.ResolveFromRepo(
                "Samples", "W3cSvgTestSuites", "Svg11", "svg", fileName);

            if (!File.Exists(svgPath))
            {
                Assert.Ignore($"W3C SVG file not found at {svgPath}");
            }

            var settings = new WpfDrawingSettings { IncludeRuntime = false };
            using (var reader = new FileSvgReader(settings))
            {
                var drawing = reader.Read(svgPath);

                Assert.That(drawing, Is.Not.Null);
                Assert.That(drawing.Bounds.Width, Is.GreaterThan(0),
                    "Expected non-empty rendered width.");
                Assert.That(drawing.Bounds.Height, Is.GreaterThan(0),
                    "Expected non-empty rendered height.");

                BitmapSource bitmap = RenderToBitmap(drawing, 480, 360);
                Assert.That(CountNonTransparentPixels(bitmap), Is.GreaterThan(0),
                    "Expected non-transparent rendered content.");
            }
        }

        [TestCase("struct-frag-02-t.svg")]
        [TestCase("struct-frag-03-t.svg")]
        public void StructFragTiny_ResourcePageStyleRead_RendersVisibleContent(string fileName)
        {
            string svgPath = TestFileLocator.ResolveFromRepo(
                "Samples", "W3cSvgTestSuites", "Svg11", "svg", fileName);

            if (!File.Exists(svgPath))
            {
                Assert.Ignore($"W3C SVG file not found at {svgPath}");
            }

            var settings = new WpfDrawingSettings();
            settings.CultureInfo = settings.NeutralCultureInfo;
            settings.IncludeRuntime = false;
            settings.TextAsGeometry = true;
            settings.InteractiveMode = SvgInteractiveModes.None;
            settings[WpfDrawingSettings.PropertyIsResources] = true;

            using (var reader = new FileSvgReader(settings))
            using (var textReader = new StreamReader(svgPath))
            {
                var drawing = reader.Read(textReader);

                Assert.That(drawing, Is.Not.Null);
                Assert.That(drawing.Bounds.Width, Is.GreaterThan(0),
                    "Expected non-empty rendered width for resource-style read.");
                Assert.That(drawing.Bounds.Height, Is.GreaterThan(0),
                    "Expected non-empty rendered height for resource-style read.");

                BitmapSource bitmap = RenderToBitmap(drawing, 480, 360);
                Assert.That(CountNonTransparentPixels(bitmap), Is.GreaterThan(0),
                    "Expected non-transparent rendered content for resource-style read.");
            }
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

        private static int CountNonTransparentPixels(BitmapSource bitmap)
        {
            int width = bitmap.PixelWidth;
            int height = bitmap.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[stride * height];

            bitmap.CopyPixels(pixels, stride, 0);

            int count = 0;
            for (int i = 3; i < pixels.Length; i += 4)
            {
                if (pixels[i] != 0)
                {
                    count++;
                }
            }

            return count;
        }
    }
}