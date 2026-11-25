using System;
using NUnit.Framework;
using SharpVectors.Dom;
using SharpVectors.Dom.Svg;
using SharpVectors.Renderers;

namespace SharpVectors.Rendering.Wpf.Tests.TextRendering
{
    [TestFixture]
    public class SvgTextContentElementTests
    {
        [Test]
        public void GetSubStringLength_UsesUtf16CodeUnitIndicesForSvgGlyphs()
        {
            SvgTextContentElement text = LoadText(
                "<font id='test-font' horiz-adv-x='1000'><font-face font-family='TestFont' units-per-em='1000'/>" +
                "<glyph unicode='a' horiz-adv-x='100'/><glyph unicode='&#x10000;' horiz-adv-x='200'/>" +
                "<glyph unicode='b' horiz-adv-x='400'/></font>",
                "a&#x10000;b");

            Assert.That(text.GetNumberOfChars(), Is.EqualTo(4));

            float[] expected = { 1, 3, 3, 7, 2, 2, 6, 2, 6, 4 };
            long[] starts = { 0, 0, 0, 0, 1, 1, 1, 2, 2, 3 };
            long[] lengths = { 1, 2, 3, 4, 1, 2, 3, 1, 2, 1 };

            for (int i = 0; i < expected.Length; i++)
            {
                Assert.That(text.GetSubStringLength(starts[i], lengths[i]), Is.EqualTo(expected[i]));
            }
        }

        [Test]
        public void GetSubStringLength_ClampsLongRangeAndRejectsNegativeArguments()
        {
            SvgTextContentElement text = LoadText(
                "<font id='test-font' horiz-adv-x='1000'><font-face font-family='TestFont' units-per-em='1000'/>" +
                "<glyph unicode='a' horiz-adv-x='100'/><glyph unicode='b' horiz-adv-x='400'/></font>",
                "ababa");

            Assert.That(text.GetSubStringLength(0, 15), Is.EqualTo(11));
            Assert.That(text.GetSubStringLength(5, 1), Is.EqualTo(0));

            DomException outOfRangeStart = Assert.Throws<DomException>(() => text.GetSubStringLength(6, 0));
            Assert.That(outOfRangeStart.Code, Is.EqualTo(DomExceptionType.IndexSizeErr));

            DomException negativeStart = Assert.Throws<DomException>(() => text.GetSubStringLength(-1, 1));
            Assert.That(negativeStart.Code, Is.EqualTo(DomExceptionType.IndexSizeErr));

            DomException negativeLength = Assert.Throws<DomException>(() => text.GetSubStringLength(1, -1));
            Assert.That(negativeLength.Code, Is.EqualTo(DomExceptionType.IndexSizeErr));
        }

        private static SvgTextContentElement LoadText(string fontMarkup, string textContent)
        {
            var window = new GdiSvgWindow(100, 100, null);
            var document = window.CreateEmptySvgDocument();
            document.LoadXml(
                "<svg xmlns='http://www.w3.org/2000/svg'><defs>" + fontMarkup + "</defs>" +
                "<text id='text' font-family='TestFont' font-size='10'>" + textContent + "</text></svg>");

            return document.DocumentElement.SelectSingleNode(".//*[local-name()='text']") as SvgTextContentElement;
        }
    }
}