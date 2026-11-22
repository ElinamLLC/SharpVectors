using System.IO;
using System.Collections.Generic;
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

        [Test]
        public void VerticalText_AutoOrientedLatinGlyph_IsCenteredOnVerticalBaseline()
        {
            DrawingGroup drawing = RenderVerticalText("auto", "A");

            Assert.That(drawing.Bounds.X + drawing.Bounds.Width / 2, Is.EqualTo(40).Within(1));
        }

        [TestCase("7", 7d)]
        [TestCase("-70%", -16.8d)]
        [TestCase("sub", -19.2d)]
        [TestCase("super", 28.8d)]
        public void VerticalText_BaselineShift_MovesGlyphInExpectedDirection(string baselineShift,
            double expectedDisplacement)
        {
            const string glyph = "<tspan fill='fuchsia'>7</tspan>";
            BitmapSource baseline = RenderBitmap(RenderVerticalText("0", glyph));
            BitmapSource shifted = RenderBitmap(RenderVerticalText("0",
                "<tspan fill='fuchsia' baseline-shift='" + baselineShift + "'>7</tspan>"));

            int displacement = FindFuchsiaLeft(shifted) - FindFuchsiaLeft(baseline);
            Assert.That(displacement, Is.EqualTo(expectedDisplacement).Within(2));
        }

        [Test]
        public void HorizontalText_BaselineShiftSuper_RaisesGlyphByHalfAnEm()
        {
            BitmapSource baseline = RenderBitmap(RenderHorizontalText(null), 100, 80);
            BitmapSource superscript = RenderBitmap(RenderHorizontalText("super"), 100, 80);
            int baselineTop = FindGreenPixelTop(baseline);
            int superscriptTop = FindGreenPixelTop(superscript);

            Assert.That(baselineTop - superscriptTop, Is.EqualTo(18).Within(1));
        }

        [Test]
        public void VerticalText_CamelCaseFontFamily_UsesMatchingInstalledFamily()
        {
            FontFamily expectedFamily = null;
            foreach (FontFamily family in Fonts.SystemFontFamilies)
            {
                foreach (string familyName in family.FamilyNames.Values)
                {
                    if (string.Equals(familyName, "Lucida Sans Unicode", System.StringComparison.OrdinalIgnoreCase))
                    {
                        expectedFamily = family;
                        break;
                    }
                }
                if (expectedFamily != null)
                {
                    break;
                }
            }
            if (expectedFamily == null)
            {
                Assert.Ignore("Lucida Sans Unicode is not installed on this machine.");
            }

            var expectedTypeface = new Typeface(expectedFamily, FontStyles.Normal,
                FontWeights.Normal, FontStretches.Normal);
            GlyphTypeface expectedGlyphTypeface;
            Assert.That(expectedTypeface.TryGetGlyphTypeface(out expectedGlyphTypeface), Is.True);

            DrawingGroup drawing = RenderVerticalText("auto", "A", "LucidaSansUnicode");
            GlyphTypeface actualGlyphTypeface = FindGlyphTypeface(drawing);

            Assert.That(actualGlyphTypeface, Is.Not.Null);
            Assert.That(actualGlyphTypeface.FontUri, Is.EqualTo(expectedGlyphTypeface.FontUri));
        }

        [TestCase("text-align-07-t.svg", 70d)]
        [TestCase("text-align-08-b.svg", 95d)]
        public void HorizontalText_DevanagariGlyph_AlignsWithHangingBaseline(string sample,
            double expectedBaseline)
        {
            string svgPath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites", "Svg11",
                "svg", sample);
            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            {
                drawing = reader.Read(svgPath);
            }

            var glyphBounds = new List<Rect>();
            var fontUris = new List<string>();
            CollectAlignedHangingGlyphs(drawing, glyphBounds, fontUris);

            Assert.That(glyphBounds.Count, Is.EqualTo(3), "Expected one Devanagari glyph at each font size.");
            if (sample == "text-align-07-t.svg")
            {
                foreach (string fontUri in fontUris)
                {
                    if (fontUri.IndexOf("NIRMALA.TTC", System.StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        Assert.Ignore("This sample is using a different Devanagari fallback font.");
                    }
                }
            }

            foreach (Rect bounds in glyphBounds)
            {
                Assert.That(bounds.Top, Is.EqualTo(expectedBaseline).Within(2),
                    "The Devanagari hanging alignment point should land on the guide line.");
            }
        }

        [Test]
        public void HorizontalText_DevanagariGlyph_AlignsWithHangingBaseline_WhenRenderedAsGeometry()
        {
            const string svg = "<svg xmlns='http://www.w3.org/2000/svg' width='160' height='120'>" +
                "<text x='10' y='100' font-family='Arial Unicode MS, Georgia, Times New Roman, serif' " +
                "font-size='50' fill='black'><tspan x='10'>ण</tspan>" +
                "<tspan x='70' font-size='25'>ण</tspan><tspan x='110' font-size='10'>ण</tspan></text></svg>";
            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings
            {
                IncludeRuntime = false,
                TextAsGeometry = true
            }))
            using (var input = new StringReader(svg))
            {
                drawing = reader.Read(input);
            }

            Assert.That(drawing.Bounds.Top, Is.EqualTo(70).Within(2),
                "The shaped Devanagari outlines should align to the hanging line in geometry mode.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TextAlign08B_ScriptGlyphs_AlignWithGuides(bool textAsGeometry)
        {
            string svgPath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites", "Svg11",
                "svg", "text-align-08-b.svg");
            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings
            {
                IncludeRuntime = false,
                TextAsGeometry = textAsGeometry
            }))
            {
                drawing = reader.Read(svgPath);
            }

            BitmapSource bitmap = RenderBitmap(drawing, 480, 360);
            int[] glyphTops =
            {
                FindDarkPixelTop(bitmap, 170, 230, 25, 250),
                FindDarkPixelTop(bitmap, 305, 345, 25, 250),
                FindDarkPixelTop(bitmap, 370, 390, 25, 250)
            };

            foreach (int glyphTop in glyphTops)
            {
                Assert.That(glyphTop, Is.EqualTo(95).Within(2),
                    "Each SVG test's Devanagari triangle should start at the green hanging-baseline guide.");
            }

            int[] alphabeticGlyphBottoms =
            {
                FindDarkPixelBottom(bitmap, 50, 110, 25, 220),
                FindDarkPixelBottom(bitmap, 230, 268, 25, 220),
                FindDarkPixelBottom(bitmap, 342, 358, 25, 220)
            };

            foreach (int glyphBottom in alphabeticGlyphBottoms)
            {
                Assert.That(glyphBottom, Is.EqualTo(200).Within(2),
                    "Each Latin rectangle should reach the blue alphabetic-baseline guide.");
            }

            int[] ideographicGlyphBottoms =
            {
                FindDarkPixelBottom(bitmap, 110, 170, 25, 300),
                FindDarkPixelBottom(bitmap, 267, 305, 25, 300),
                FindDarkPixelBottom(bitmap, 357, 373, 25, 300)
            };

            foreach (int glyphBottom in ideographicGlyphBottoms)
            {
                Assert.That(glyphBottom, Is.EqualTo(230).Within(2),
                    "Each Japanese triangle's base should reach the fuchsia ideographic-baseline guide.");
            }
        }

        private static DrawingGroup RenderVerticalText(string orientation, string content)
        {
            return RenderVerticalText(orientation, content, "Arial");
        }

        private static DrawingGroup RenderVerticalText(string orientation, string content, string fontFamily)
        {
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' width='80' height='80'>" +
                "<text x='40' y='10' writing-mode='tb' glyph-orientation-vertical='" + orientation + "' " +
                "font-family='" + fontFamily + "' font-size='24' fill='black'>" + content + "</text></svg>";

            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            using (var input = new StringReader(svg))
            {
                return reader.Read(input);
            }
        }

        private static GlyphTypeface FindGlyphTypeface(Drawing drawing)
        {
            var glyphDrawing = drawing as GlyphRunDrawing;
            if (glyphDrawing != null)
            {
                return glyphDrawing.GlyphRun.GlyphTypeface;
            }

            var group = drawing as DrawingGroup;
            if (group != null && group.Children != null)
            {
                foreach (Drawing child in group.Children)
                {
                    GlyphTypeface glyphTypeface = FindGlyphTypeface(child);
                    if (glyphTypeface != null)
                    {
                        return glyphTypeface;
                    }
                }
            }

            return null;
        }

        private static void CollectAlignedHangingGlyphs(Drawing drawing, IList<Rect> glyphBounds,
            IList<string> fontUris)
        {
            var group = drawing as DrawingGroup;
            if (group == null)
            {
                return;
            }

            if (group.Transform is TranslateTransform && group.Children.Count == 1)
            {
                var glyphDrawing = group.Children[0] as GlyphRunDrawing;
                if (glyphDrawing != null && ContainsCharacter(glyphDrawing.GlyphRun.Characters, '\u0923'))
                {
                    glyphBounds.Add(group.Bounds);
                    fontUris.Add(glyphDrawing.GlyphRun.GlyphTypeface.FontUri.AbsoluteUri);
                    return;
                }
            }

            foreach (Drawing child in group.Children)
            {
                CollectAlignedHangingGlyphs(child, glyphBounds, fontUris);
            }
        }

        private static bool ContainsCharacter(IList<char> characters, char target)
        {
            if (characters == null)
            {
                return false;
            }

            for (int i = 0; i < characters.Count; i++)
            {
                if (characters[i] == target)
                {
                    return true;
                }
            }

            return false;
        }

        private static BitmapSource RenderBitmap(string orientation, string text)
        {
            DrawingGroup drawing = RenderVerticalText(orientation, text);
            return RenderBitmap(drawing);
        }

        private static BitmapSource RenderBitmap(DrawingGroup drawing)
        {
            return RenderBitmap(drawing, 80, 80);
        }

        private static BitmapSource RenderBitmap(DrawingGroup drawing, int width, int height)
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

        private static DrawingGroup RenderHorizontalText(string baselineShift)
        {
            string baselineShiftAttribute = string.IsNullOrEmpty(baselineShift)
                ? string.Empty
                : " baseline-shift='" + baselineShift + "'";
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' width='100' height='80'>" +
                "<text x='10' y='60' font-family='Arial' font-size='30' fill='green'>" +
                "<tspan" + baselineShiftAttribute + ">super</tspan></text></svg>";
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            using (var input = new StringReader(svg))
            {
                return reader.Read(input);
            }
        }

        private static int FindGreenPixelTop(BitmapSource bitmap)
        {
            int width = bitmap.PixelWidth;
            int height = bitmap.PixelHeight;
            var pixels = new byte[width * height * 4];
            bitmap.CopyPixels(pixels, width * 4, 0);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int offset = (y * width + x) * 4;
                    if (pixels[offset] < 32 && pixels[offset + 1] > 64 &&
                        pixels[offset + 2] < 32 && pixels[offset + 3] > 128)
                    {
                        return y;
                    }
                }
            }

            Assert.Fail("Expected to find the green glyph.");
            return int.MaxValue;
        }

        private static int FindDarkPixelTop(BitmapSource bitmap, int left, int right, int minY, int maxY)
        {
            int width = bitmap.PixelWidth;
            int height = bitmap.PixelHeight;
            var pixels = new byte[width * height * 4];
            bitmap.CopyPixels(pixels, width * 4, 0);

            int xStart = System.Math.Max(0, left);
            int xEnd = System.Math.Min(width, right);
            int yEnd = System.Math.Min(height, maxY);
            int yStart = System.Math.Max(0, minY);
            for (int y = yStart; y < yEnd; y++)
            {
                for (int x = xStart; x < xEnd; x++)
                {
                    int offset = (y * width + x) * 4;
                    if (pixels[offset] < 64 && pixels[offset + 1] < 64 &&
                        pixels[offset + 2] < 64 && pixels[offset + 3] > 128)
                    {
                        return y;
                    }
                }
            }

            return int.MaxValue;
        }

        private static int FindDarkPixelBottom(BitmapSource bitmap, int left, int right, int minY, int maxY)
        {
            int width = bitmap.PixelWidth;
            int height = bitmap.PixelHeight;
            var pixels = new byte[width * height * 4];
            bitmap.CopyPixels(pixels, width * 4, 0);

            int xStart = System.Math.Max(0, left);
            int xEnd = System.Math.Min(width, right);
            int yStart = System.Math.Max(0, minY);
            int yEnd = System.Math.Min(height, maxY);
            for (int y = yEnd - 1; y >= yStart; y--)
            {
                for (int x = xStart; x < xEnd; x++)
                {
                    int offset = (y * width + x) * 4;
                    if (pixels[offset] < 64 && pixels[offset + 1] < 64 &&
                        pixels[offset + 2] < 64 && pixels[offset + 3] > 128)
                    {
                        return y;
                    }
                }
            }

            return int.MinValue;
        }

        private static int FindFuchsiaLeft(BitmapSource bitmap)
        {
            var pixels = new byte[80 * 80 * 4];
            bitmap.CopyPixels(pixels, 80 * 4, 0);

            int left = int.MaxValue;
            for (int y = 0; y < 80; y++)
            {
                for (int x = 0; x < 80; x++)
                {
                    int offset = (y * 80 + x) * 4;
                    if (pixels[offset] > 64 && pixels[offset + 1] < 32 && pixels[offset + 2] > 64)
                    {
                        left = System.Math.Min(left, x);
                    }
                }
            }

            Assert.That(left, Is.Not.EqualTo(int.MaxValue), "Expected to find the fuchsia glyph.");
            return left;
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
