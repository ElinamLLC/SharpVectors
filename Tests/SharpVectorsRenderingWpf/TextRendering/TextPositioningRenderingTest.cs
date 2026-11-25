using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NUnit.Framework;
using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;
using SharpVectors.Rendering.Wpf.Tests;

namespace SharpVectors.Rendering.Wpf.Tests.TextRendering
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class TextPositioningRenderingTest
    {
        [Test]
        public void HorizontalText_XListPositionsEachCharacter()
        {
            DrawingGroup drawing = RenderText("x='10 60'", "AB");

            Assert.That(drawing.Bounds.Left, Is.EqualTo(10).Within(2));
            Assert.That(drawing.Bounds.Width, Is.GreaterThan(45));
        }

        [Test]
        public void HorizontalText_DxListOffsetsTheSpecifiedCharacter()
        {
            DrawingGroup baseline = RenderText("x='10'", "AB");
            DrawingGroup shifted = RenderText("x='10' dx='0 40'", "AB");

            Assert.That(shifted.Bounds.Right - baseline.Bounds.Right, Is.GreaterThan(30));
        }

        [Test]
        public void HorizontalText_DyListOffsetsTheSpecifiedCharacter()
        {
            DrawingGroup baseline = RenderText("x='10' y='50'", "AB");
            DrawingGroup shifted = RenderText("x='10' y='50' dy='0 30'", "AB");

            Assert.That(shifted.Bounds.Height, Is.GreaterThan(baseline.Bounds.Height + 20));
        }

        [Test]
        public void HorizontalText_YListPositionsEachCharacter()
        {
            DrawingGroup baseline = RenderText("x='10' y='50'", "AB");
            DrawingGroup positioned = RenderText("x='10' y='50 20'", "AB");

            Assert.That(positioned.Bounds.Height, Is.GreaterThan(baseline.Bounds.Height + 20));
        }

        [Test]
        public void HorizontalText_RotateValueAppliesToRemainingCharacters()
        {
            BitmapSource baseline = RenderBitmap(RenderText("x='10'", "WW"));
            BitmapSource rotated = RenderBitmap(RenderText("x='10' rotate='90'", "WW"));

            Assert.That(CountDifferentPixels(baseline, rotated), Is.GreaterThan(50));
        }

        [Test]
        public void HorizontalText_SpacingAndGlyphsExpandsToTextLength()
        {
            DrawingGroup baseline = RenderText("x='10'", "AB");
            DrawingGroup stretched = RenderText(
                "x='10' textLength='90' lengthAdjust='spacingAndGlyphs'", "AB");

            Assert.That(stretched.Bounds.Width, Is.GreaterThan(baseline.Bounds.Width * 2));
        }

        [Test]
        public void HorizontalText_SpacingLengthAdjustAddsInterCharacterSpace()
        {
            DrawingGroup baseline = RenderText("x='10'", "AB");
            DrawingGroup spaced = RenderText("x='10' textLength='90'", "AB");

            Assert.That(spaced.Bounds.Width, Is.GreaterThan(baseline.Bounds.Width * 2));
        }

        [Test]
        public void W3cTSpan02B_InheritedAndNestedRotationDoesNotLeaveRedText()
        {
            string svgPath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites",
                "Svg11", "svg", "text-tspan-02-b.svg");
            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            {
                drawing = reader.Read(svgPath);
            }

            BitmapSource bitmap = RenderBitmap(drawing, 480, 360);

            Assert.That(CountColorPixels(bitmap, 0), Is.GreaterThan(0),
                "The green target text should be visible.");
            Assert.That(CountColorPixels(bitmap, 2), Is.EqualTo(0),
                "The W3C reference red text should be fully covered by matching green text. Red bounds: " +
                GetColorBounds(bitmap, 2) + "; green bounds: " + GetColorBounds(bitmap, 0));
        }

        [Test]
        public void W3cTextText09T_MultiXYContinuesAfterWhitespace()
        {
            string svgPath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites",
                "Svg11", "svg", "text-text-09-t.svg");
            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            {
                drawing = reader.Read(svgPath);
            }

            BitmapSource bitmap = RenderBitmap(drawing, 480, 360);
            Assert.That(CountDarkPixels(bitmap, 320, 100, 450, 170), Is.GreaterThan(50),
                "The positioned X and Y after Multi should remain visible after the space glyph.");
        }

        [Test]
        public void W3cTextDeco01B_RendersNestedTextDecorations()
        {
            string svgPath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites",
                "Svg11", "svg", "text-deco-01-b.svg");
            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            {
                drawing = reader.Read(svgPath);
            }

            BitmapSource bitmap = RenderBitmap(drawing, 480, 360);

            Assert.That(drawing.Bounds.Width, Is.GreaterThan(0));
            Assert.That(drawing.Bounds.Height, Is.GreaterThan(0));
            Assert.That(CountColorPixels(bitmap, 0), Is.GreaterThan(0),
                "The green-stroked text should remain visible after applying decorations.");
        }

        [Test]
        public void W3cTextAltGlyph01B_HappyUsesGlyphAdvanceWithoutExtraSpacing()
        {
            string svgPath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites",
                "Svg11", "svg", "text-altglyph-01-b.svg");
            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            {
                drawing = reader.Read(svgPath);
            }

            BitmapSource bitmap = RenderBitmap(drawing, 480, 360);
            Rect pinkBounds = GetPinkTextBounds(bitmap);

            Assert.That(pinkBounds.Left, Is.EqualTo(138).Within(2), pinkBounds.ToString());
            Assert.That(pinkBounds.Width, Is.EqualTo(185).Within(8), pinkBounds.ToString());
        }

        [Test]
        public void W3cTextTSpan01B_PreservesSpacesAroundNestedSpanText()
        {
            string svgPath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites",
                "Svg11", "svg", "text-tspan-01-b.svg");
            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            {
                drawing = reader.Read(svgPath);
            }

            BitmapSource bitmap = RenderBitmap(drawing, 480, 360);
            Rect blueBounds = GetColorPixelBounds(bitmap, 1, 45, 75);
            Rect greenBounds = GetColorPixelBounds(bitmap, 0, 45, 75);

            Assert.That(blueBounds.Left, Is.EqualTo(75).Within(3), blueBounds.ToString());
            Assert.That(blueBounds.Right, Is.EqualTo(213).Within(3), blueBounds.ToString());
            Assert.That(greenBounds.Left, Is.EqualTo(130).Within(3), greenBounds.ToString());
            Assert.That(greenBounds.Right, Is.EqualTo(150).Within(3), greenBounds.ToString());
        }

        [Test]
        public void W3cTextTRef02B_PreservesSpaceBetweenReferencedWords()
        {
            string svgPath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites",
                "Svg11", "svg", "text-tref-02-b.svg");
            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            {
                drawing = reader.Read(svgPath);
            }

            BitmapSource bitmap = RenderBitmap(drawing, 480, 360);
            Rect greenBounds = GetColorPixelBounds(bitmap, 0, 155, 220);

            Assert.That(greenBounds.Left, Is.EqualTo(78).Within(3), greenBounds.ToString());
            Assert.That(greenBounds.Right, Is.EqualTo(257).Within(3), greenBounds.ToString());
        }

        [Test]
        public void TextAnchor_MiddleCentersTextOnItsXCoordinate()
        {
            DrawingGroup drawing = RenderText("x='60' text-anchor='middle'", "Testpattern");

            Assert.That(drawing.Bounds.Left + drawing.Bounds.Width / 2,
                Is.EqualTo(60).Within(2), drawing.Bounds.ToString());
        }

        [Test]
        public void TextAnchor_MiddleCentersTextWithRotationList()
        {
            DrawingGroup drawing = RenderText("x='60' rotate='0 0' text-anchor='middle'", "Testpattern");

            Assert.That(drawing.Bounds.Left + drawing.Bounds.Width / 2,
                Is.EqualTo(60).Within(2), drawing.Bounds.ToString());
        }

        [Test]
        public void TextAnchor_EndAlignsTextWithWordSpacing()
        {
            DrawingGroup drawing = RenderText(
                "x='60' word-spacing='4' text-anchor='end'", "Testpattern");

            Assert.That(drawing.Bounds.Right, Is.EqualTo(60).Within(3), drawing.Bounds.ToString());
        }

        [Test]
        public void TextAnchor_RtlMixedTextHonorsStartAndEndAnchors()
        {
            const string text = "Hello שלום 123";
            DrawingGroup startAligned = RenderText(
                "x='60' direction='rtl' text-anchor='start'", text);
            DrawingGroup endAligned = RenderText(
                "x='60' direction='rtl' text-anchor='end'", text);

            Assert.That(startAligned.Bounds.Right, Is.EqualTo(60).Within(3),
                "Start: " + startAligned.Bounds + "; End: " + endAligned.Bounds);
            Assert.That(endAligned.Bounds.Left, Is.EqualTo(60).Within(3),
                "Start: " + startAligned.Bounds + "; End: " + endAligned.Bounds);
        }

        [Test]
        public void W3cTextIntro09B_RendersMixedBidiHebrewLines()
        {
            string svgPath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites",
                "Svg11", "svg", "text-intro-09-b.svg");
            string referencePath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites",
                "Svg11", "png", "text-intro-09-b.png");
            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            {
                drawing = reader.Read(svgPath);
            }

            BitmapSource rendered = RenderBitmap(drawing, 480, 360);
            BitmapSource reference;
            using (var stream = File.OpenRead(referencePath))
            {
                var frame = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat,
                    BitmapCacheOption.OnLoad);
                reference = new FormatConvertedBitmap(frame, PixelFormats.Pbgra32, null, 0);
                reference.Freeze();
            }
            int[] lineTops = { 50, 150, 250 };
            for (int i = 0; i < lineTops.Length; i++)
            {
                int top = lineTops[i];
                int renderedInk = CountDarkPixels(rendered, 5, top, 475, top + 50);
                int referenceInk = CountDarkPixels(reference, 5, top, 475, top + 50);
                int differentInk = CountDifferentDarkPixels(rendered, reference, 5, top, 475, top + 50);
                int renderedComparedToFirst = i == 0 ? 0 : CountDifferentDarkPixels(rendered, 5, 50,
                    475, 100, top);
                int differentToReferenceLine1 = i == 0 ? differentInk :
                    CountDifferentDarkPixels(rendered, top, reference, 50, 5, 475, 50);

                Assert.That(renderedInk, Is.GreaterThan(50), "Expected Hebrew/Latin text on line " + (i + 1));
                Assert.That(referenceInk, Is.GreaterThan(50), "Expected reference text on line " + (i + 1));
                if (i > 0)
                {
                    Assert.That(renderedComparedToFirst, Is.GreaterThan(500),
                        "Bidi properties should change the visual order on line " + (i + 1));
                    Assert.That(differentInk, Is.LessThan(differentToReferenceLine1),
                        "Line " + (i + 1) + " should match its reference order better than line 1.");
                }
            }
        }

        [Test]
        public void W3cTextIntro02B_PreservesRtlBidiOverride()
        {
            string svgPath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites",
                "Svg11", "svg", "text-intro-02-b.svg");
            const string logicalText = "Text \"אני יכול לאכול זכוכית וזה לא מזיק לי\" is in Hebrew";
            char[] overrideVisualChars = logicalText.ToCharArray();
            System.Array.Reverse(overrideVisualChars);
            string overrideVisualText = new string(overrideVisualChars);

            string expectedSvgText = File.ReadAllText(svgPath)
                .Replace("<text x=\"10\" y=\"180\" unicode-bidi=\"bidi-override\" direction=\"rtl\" text-anchor=\"end\">" +
                    logicalText + "</text>",
                    "<text x=\"10\" y=\"180\" unicode-bidi=\"bidi-override\" direction=\"ltr\" text-anchor=\"start\">" +
                    overrideVisualText + "</text>");
            Assert.That(expectedSvgText, Does.Contain(overrideVisualText));

            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            {
                drawing = reader.Read(svgPath);
            }

            DrawingGroup expectedDrawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            using (var input = new StringReader(expectedSvgText))
            {
                expectedDrawing = reader.Read(input);
            }

            BitmapSource rendered = RenderBitmap(drawing, 480, 360);
            BitmapSource expected = RenderBitmap(expectedDrawing, 480, 360);
            int ltrOverrideDifference = CountDifferentDarkPixels(rendered, expected, 5, 60, 475, 110);
            int overrideDifference = CountDifferentDarkPixels(rendered, expected, 5, 160, 475, 210);
            int normalVsOverrideDifference = CountDifferentDarkPixels(rendered, 5, 160, 475, 210, 260);

            Assert.That(ltrOverrideDifference, Is.LessThan(100),
                "The LTR override line should retain its logical text order.");
            Assert.That(overrideDifference, Is.LessThan(100),
                "The RTL override line should display the reversed visual-order text.");
            Assert.That(CountDarkPixels(rendered, 5, 260, 475, 310), Is.GreaterThan(50),
                "The normal RTL line should remain visible.");
            Assert.That(normalVsOverrideDifference, Is.GreaterThan(500),
                "Normal RTL and RTL bidi-override must produce distinct visual order.");
        }

        [Test]
        public void W3cTextTSelect02F_UsesLogicalBidiOrderForMixedHebrewText()
        {
            string svgPath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites",
                "Svg11", "svg", "text-tselect-02-f.svg");
            string svgText = File.ReadAllText(svgPath);
            string svgFontPath = TestFileLocator.ResolveFromRepo("Samples", "W3cSvgTestSuites",
                "Svg11", "resources", "SVGFreeSans.svg");
            string expectedSvgText = svgText.Replace(
                "../resources/SVGFreeSans.svg#ascii", new System.Uri(svgFontPath).AbsoluteUri + "#ascii")
                .Replace(
                "<text id=\"text\" font-size=\"48\" y=\"128\" x=\"10\">",
                "<text id=\"text\" font-size=\"48\" y=\"128\" x=\"10\" direction=\"ltr\" unicode-bidi=\"bidi-override\">")
                .Replace("abc אבג 123 דהו def", "abc והד 123 גבא def");
            Assert.That(expectedSvgText, Does.Contain("direction=\"ltr\" unicode-bidi=\"bidi-override\""));
            Assert.That(expectedSvgText, Does.Contain("abc והד 123 גבא def"));

            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            {
                drawing = reader.Read(svgPath);
            }

            DrawingGroup expectedDrawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            using (var input = new StringReader(expectedSvgText))
            {
                expectedDrawing = reader.Read(input);
            }

            BitmapSource rendered = RenderBitmap(drawing, 480, 360);
            BitmapSource expected = RenderBitmap(expectedDrawing, 480, 360);
            int differentInk = CountDifferentDarkPixels(rendered, expected, 5, 130, 475, 210);

            Assert.That(CountDarkPixels(rendered, 5, 130, 475, 210), Is.GreaterThan(50),
                "The mixed Hebrew text should be visible.");
            Assert.That(differentInk, Is.LessThan(100),
                "Mixed-direction text should match the explicitly ordered Hebrew/number runs.");
        }

        [Test]
        public void Issue207_TextAnchorMiddleCentersTextpattern()
        {
            string svgPath = TestFileLocator.ResolveFromRepo("Tests", "SharpVectorsRenderingWpf",
                "Data", "Issue207_Text-Anchor.svg");
            string svgText = File.ReadAllText(svgPath).Replace(
                ".ref { font: bold 125px sans-serif; fill:darkblue }",
                ".ref { font: bold 125px sans-serif; fill:none }");
            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            using (var input = new StringReader(svgText))
            {
                drawing = reader.Read(input);
            }

            BitmapSource bitmap = RenderBitmap(drawing, 800, 400);
            int left;
            int right;
            int center = GetRedTextCenterX(bitmap, 150, 250, out left, out right);
            Assert.That(left, Is.LessThan(390), "The red Testpattern should extend left of its anchor.");
            Assert.That(right, Is.GreaterThan(410), "The red Testpattern should extend right of its anchor.");
            Assert.That(center, Is.EqualTo(400).Within(3),
                "The Testpattern text should be centered on x=400 despite word-spacing.");
        }

        private static DrawingGroup RenderText(string positioningAttributes, string text)
        {
            string defaultY = positioningAttributes.Contains(" y=") ? string.Empty : " y='50'";
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' width='120' height='80'>" +
                "<text " + positioningAttributes + defaultY + " font-family='Arial' font-size='24' " +
                "fill='black'>" + text + "</text></svg>";
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
            using (var input = new StringReader(svg))
            {
                return reader.Read(input);
            }
        }

        private static BitmapSource RenderBitmap(DrawingGroup drawing)
        {
            return RenderBitmap(drawing, 120, 80);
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

        private static int CountColorPixels(BitmapSource bitmap, int channel)
        {
            var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);

            int count = 0;
            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte red = pixels[i + 2];
                byte green = pixels[i + 1];
                byte blue = pixels[i];
                byte alpha = pixels[i + 3];
                if (alpha <= 128)
                {
                    continue;
                }

                if (channel == 0 && green > 64 && red < 64 && blue < 64)
                {
                    count++;
                }
                else if (channel == 2 && red > 64 && green < 64 && blue < 64)
                {
                    count++;
                }
            }

            return count;
        }

        private static int GetRedTextCenterX(BitmapSource bitmap, int top, int bottom,
            out int left, out int right)
        {
            var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);

            left = bitmap.PixelWidth;
            right = -1;
            for (int y = top; y < bottom; y++)
            {
                for (int x = 0; x < bitmap.PixelWidth; x++)
                {
                    int offset = (y * bitmap.PixelWidth + x) * 4;
                    if (pixels[offset + 3] > 128 && pixels[offset + 2] > 120 &&
                        pixels[offset + 1] < 100 && pixels[offset] < 100)
                    {
                        left = System.Math.Min(left, x);
                        right = System.Math.Max(right, x);
                    }
                }
            }

            Assert.That(right, Is.GreaterThanOrEqualTo(left), "Expected red text pixels in the target row.");
            return (left + right) / 2;
        }

        private static int CountDarkPixels(BitmapSource bitmap, int left, int top, int right, int bottom)
        {
            var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);

            int count = 0;
            for (int y = top; y < bottom; y++)
            {
                for (int x = left; x < right; x++)
                {
                    int offset = (y * bitmap.PixelWidth + x) * 4;
                    if (pixels[offset + 3] > 128 && pixels[offset] < 100 &&
                        pixels[offset + 1] < 100 && pixels[offset + 2] < 100)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static int CountDifferentDarkPixels(BitmapSource first, BitmapSource second,
            int left, int top, int right, int bottom)
        {
            var firstPixels = new byte[first.PixelWidth * first.PixelHeight * 4];
            var secondPixels = new byte[second.PixelWidth * second.PixelHeight * 4];
            first.CopyPixels(firstPixels, first.PixelWidth * 4, 0);
            second.CopyPixels(secondPixels, second.PixelWidth * 4, 0);

            int count = 0;
            for (int y = top; y < bottom; y++)
            {
                for (int x = left; x < right; x++)
                {
                    int offset = (y * first.PixelWidth + x) * 4;
                    bool firstIsDark = firstPixels[offset + 3] > 128 && firstPixels[offset] < 100 &&
                        firstPixels[offset + 1] < 100 && firstPixels[offset + 2] < 100;
                    bool secondIsDark = secondPixels[offset + 3] > 128 && secondPixels[offset] < 100 &&
                        secondPixels[offset + 1] < 100 && secondPixels[offset + 2] < 100;
                    if (firstIsDark != secondIsDark)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static int CountDifferentDarkPixels(BitmapSource first, int firstTop,
            BitmapSource second, int secondTop, int left, int right, int height)
        {
            var firstPixels = new byte[first.PixelWidth * first.PixelHeight * 4];
            var secondPixels = new byte[second.PixelWidth * second.PixelHeight * 4];
            first.CopyPixels(firstPixels, first.PixelWidth * 4, 0);
            second.CopyPixels(secondPixels, second.PixelWidth * 4, 0);

            int count = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = left; x < right; x++)
                {
                    int firstOffset = ((firstTop + y) * first.PixelWidth + x) * 4;
                    int secondOffset = ((secondTop + y) * second.PixelWidth + x) * 4;
                    bool firstIsDark = firstPixels[firstOffset + 3] > 128 && firstPixels[firstOffset] < 100 &&
                        firstPixels[firstOffset + 1] < 100 && firstPixels[firstOffset + 2] < 100;
                    bool secondIsDark = secondPixels[secondOffset + 3] > 128 && secondPixels[secondOffset] < 100 &&
                        secondPixels[secondOffset + 1] < 100 && secondPixels[secondOffset + 2] < 100;
                    if (firstIsDark != secondIsDark)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static int CountDifferentDarkPixels(BitmapSource first, int left, int firstTop,
            int right, int bottom, int secondTop)
        {
            var firstPixels = new byte[first.PixelWidth * first.PixelHeight * 4];
            first.CopyPixels(firstPixels, first.PixelWidth * 4, 0);

            int count = 0;
            for (int y = firstTop; y < bottom; y++)
            {
                for (int x = left; x < right; x++)
                {
                    int firstOffset = (y * first.PixelWidth + x) * 4;
                    int secondOffset = ((secondTop + y - firstTop) * first.PixelWidth + x) * 4;
                    bool firstIsDark = firstPixels[firstOffset + 3] > 128 && firstPixels[firstOffset] < 100 &&
                        firstPixels[firstOffset + 1] < 100 && firstPixels[firstOffset + 2] < 100;
                    bool secondIsDark = firstPixels[secondOffset + 3] > 128 && firstPixels[secondOffset] < 100 &&
                        firstPixels[secondOffset + 1] < 100 && firstPixels[secondOffset + 2] < 100;
                    if (firstIsDark != secondIsDark)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static string GetColorBounds(BitmapSource bitmap, int channel)
        {
            var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
            int left = bitmap.PixelWidth;
            int top = bitmap.PixelHeight;
            int right = -1;
            int bottom = -1;

            for (int y = 0; y < bitmap.PixelHeight; y++)
            {
                for (int x = 0; x < bitmap.PixelWidth; x++)
                {
                    int offset = (y * bitmap.PixelWidth + x) * 4;
                    byte red = pixels[offset + 2];
                    byte green = pixels[offset + 1];
                    byte blue = pixels[offset];
                    if (pixels[offset + 3] <= 128 ||
                        (channel == 2 ? red <= 64 || green >= 64 || blue >= 64 :
                            green <= 64 || red >= 64 || blue >= 64))
                    {
                        continue;
                    }

                    left = System.Math.Min(left, x);
                    top = System.Math.Min(top, y);
                    right = System.Math.Max(right, x);
                    bottom = System.Math.Max(bottom, y);
                }
            }

            return string.Format("({0},{1})-({2},{3})", left, top, right, bottom);
        }

        private static Rect GetPinkTextBounds(BitmapSource bitmap)
        {
            var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
            int left = bitmap.PixelWidth;
            int top = bitmap.PixelHeight;
            int right = -1;
            int bottom = -1;

            for (int y = 0; y < 230; y++)
            {
                for (int x = 0; x < bitmap.PixelWidth; x++)
                {
                    int offset = (y * bitmap.PixelWidth + x) * 4;
                    if (pixels[offset + 3] <= 128 || pixels[offset + 2] <= 64 ||
                        pixels[offset + 1] >= 128 || pixels[offset] <= 64)
                    {
                        continue;
                    }

                    left = System.Math.Min(left, x);
                    top = System.Math.Min(top, y);
                    right = System.Math.Max(right, x);
                    bottom = System.Math.Max(bottom, y);
                }
            }

            Assert.That(right, Is.GreaterThanOrEqualTo(left), "Expected pink HAPPY glyph pixels.");
            return new Rect(left, top, right - left + 1, bottom - top + 1);
        }

        private static Rect GetColorPixelBounds(BitmapSource bitmap, int channel, int top, int bottom)
        {
            var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
            int left = bitmap.PixelWidth;
            int pixelTop = bitmap.PixelHeight;
            int right = -1;
            int pixelBottom = -1;

            for (int y = top; y < bottom; y++)
            {
                for (int x = 0; x < bitmap.PixelWidth; x++)
                {
                    int offset = (y * bitmap.PixelWidth + x) * 4;
                    byte red = pixels[offset + 2];
                    byte green = pixels[offset + 1];
                    byte blue = pixels[offset];
                    bool matches = pixels[offset + 3] > 128 &&
                        (channel == 0 ? green > 64 && red < 64 && blue < 64 :
                            blue > 64 && red < 64 && green < 64);
                    if (!matches)
                    {
                        continue;
                    }

                    left = System.Math.Min(left, x);
                    right = System.Math.Max(right, x);
                    pixelTop = System.Math.Min(pixelTop, y);
                    pixelBottom = System.Math.Max(pixelBottom, y);
                }
            }

            Assert.That(right, Is.GreaterThanOrEqualTo(left), "Expected text pixels in the target row.");
            return new Rect(left, pixelTop, right - left + 1, pixelBottom - pixelTop + 1);
        }

        private static int CountDifferentPixels(BitmapSource left, BitmapSource right)
        {
            var leftPixels = new byte[left.PixelWidth * left.PixelHeight * 4];
            var rightPixels = new byte[right.PixelWidth * right.PixelHeight * 4];
            left.CopyPixels(leftPixels, left.PixelWidth * 4, 0);
            right.CopyPixels(rightPixels, right.PixelWidth * 4, 0);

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
