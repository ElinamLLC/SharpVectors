using System.IO;
using System.Text;

using NUnit.Framework;

using SharpVectors.Dom.Svg;

namespace SharpVectors.Csss.Tests
{
    [TestFixture]
    public class CssUseImportedSelectorTests
    {
        [Test]
        public void ImportedCloneUnderUse_DoesNotMatchUseAncestorSelector()
        {
            const string svgText = @"<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink'>
  <style type='text/css'>
    .testclass1 { fill: green; }
    #testid1 .testclass1 { fill: red; }
  </style>
  <defs>
    <rect id='testrect1' class='testclass1' width='10' height='10'/>
  </defs>
  <use id='testid1' xlink:href='#testrect1'/>
</svg>";

            SvgDocument svgDoc = new SvgDocument(TestSvgWindow.Create());
            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(svgText)))
            {
                svgDoc.Load(stream);
            }

            var useElement = svgDoc.GetElementById("testid1") as SvgUseElement;
            var sourceRect = svgDoc.GetElementById("testrect1") as SvgElement;

            Assert.That(useElement, Is.Not.Null);
            Assert.That(sourceRect, Is.Not.Null);

            var clonedRect = sourceRect.CloneNode(true) as SvgStyleableElement;
            Assert.That(clonedRect, Is.Not.Null);

            var clonedSvgElement = clonedRect as SvgElement;
            clonedSvgElement.Imported = true;
            clonedSvgElement.ImportNode = sourceRect;
            clonedSvgElement.ImportDocument = svgDoc;

            useElement.AppendChild(clonedRect);

            string fill = clonedRect.GetPropertyValue("fill");

            useElement.RemoveChild(clonedRect);

            Assert.That(fill, Is.EqualTo("rgb(0,128,0)"));
        }

        [Test]
        public void NonImportedCloneUnderUse_MatchesUseAncestorSelector()
        {
            const string svgText = @"<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink'>
  <style type='text/css'>
    .testclass1 { fill: green; }
    #testid1 .testclass1 { fill: red; }
  </style>
  <defs>
    <rect id='testrect1' class='testclass1' width='10' height='10'/>
  </defs>
  <use id='testid1' xlink:href='#testrect1'/>
</svg>";

            SvgDocument svgDoc = new SvgDocument(TestSvgWindow.Create());
            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(svgText)))
            {
                svgDoc.Load(stream);
            }

            var useElement = svgDoc.GetElementById("testid1") as SvgUseElement;
            var sourceRect = svgDoc.GetElementById("testrect1") as SvgElement;

            Assert.That(useElement, Is.Not.Null);
            Assert.That(sourceRect, Is.Not.Null);

            var clonedRect = sourceRect.CloneNode(true) as SvgStyleableElement;
            Assert.That(clonedRect, Is.Not.Null);

            useElement.AppendChild(clonedRect);

            string fill = clonedRect.GetPropertyValue("fill");

            useElement.RemoveChild(clonedRect);

            Assert.That(fill, Is.EqualTo("rgb(255,0,0)"));
        }
    }
}