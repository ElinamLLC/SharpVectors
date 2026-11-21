using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NUnit.Framework;
using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;

namespace SharpVectors.Rendering.Wpf.Tests.RegressionIssues
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class VerticalGlyphOrientationRenderingTest
    {
        [TestCase("90", "A")]
        [TestCase("90", "A<tspan>B</tspan>")]
        [TestCase("90deg", "A")]
        [TestCase("90deg", "A<tspan>B</tspan>")]
        public void VerticalText_WithNinetyDegreeGlyphOrientation_Renders(string orientation, string content)
        {
            var drawing = RenderVerticalText(orientation, content);
            Assert.That(drawing, Is.Not.Null);
            Assert.That(drawing.Bounds.Width, Is.GreaterThan(0));
            Assert.That(drawing.Bounds.Height, Is.GreaterThan(0));
        }

        [Test]
        public void VerticalText_DegreeUnitChangesNonLatinGlyphOrientation()
        {
            BitmapSource automatic = RenderBitmap("auto", "Ω");
            BitmapSource sideways = RenderBitmap("90deg", "Ω");

            Assert.That(CountDifferentPixels(automatic, sideways), Is.GreaterThan(10));
        }

        private static DrawingGroup RenderVerticalText(string orientation, string content)
        {
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' width='80' height='80'>" +
                "<text x='40' y='10' writing-mode='tb' glyph-orientation-vertical='" + orientation + "' " +
                "font-family='Arial' font-size='24' fill='black'>" + content + "</text></svg>";

            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            using (var input = new StringReader(svg))
            {
                return reader.Read(input);
            }
        }

        private static BitmapSource RenderBitmap(string orientation, string text)
        {
            DrawingGroup drawing = RenderVerticalText(orientation, text);
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                context.DrawDrawing(drawing);
            }

            var bitmap = new RenderTargetBitmap(80, 80, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }

        private static int CountDifferentPixels(BitmapSource left, BitmapSource right)
        {
            var leftPixels = new byte[80 * 80 * 4];
            var rightPixels = new byte[80 * 80 * 4];
            left.CopyPixels(leftPixels, 80 * 4, 0);
            right.CopyPixels(rightPixels, 80 * 4, 0);

            int differentPixels = 0;
            for (int i = 0; i < leftPixels.Length; i += 4)
            {
                if (leftPixels[i] != rightPixels[i] || leftPixels[i + 1] != rightPixels[i + 1] ||
                    leftPixels[i + 2] != rightPixels[i + 2] || leftPixels[i + 3] != rightPixels[i + 3])
                {
                    differentPixels++;
                }
            }

            return differentPixels;
        }
    }
}
