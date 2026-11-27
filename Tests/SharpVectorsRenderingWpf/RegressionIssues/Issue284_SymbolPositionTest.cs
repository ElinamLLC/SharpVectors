using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using NUnit.Framework;
using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;
using SharpVectors.Runtime;

namespace SharpVectors.Rendering.Wpf.Tests.RegressionIssues
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class Issue284_SymbolPositionTest
    {
        [TestCase("anzclxy", 473.6, 206.74, 14.184, 49.968)]
        [TestCase("a171or0j", 705.2, 122.83, 10.638, 37.476)]
        public void AccidentalSvg_SharpIsScaledAndPositionedAtItsUseBaseline(
            string id, double left, double top, double width, double height)
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "Issue284_accid-001.svg");
            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = true }))
            {
                drawing = reader.Read(path);
            }

            Rect? bounds = FindGroupBounds(drawing, id, Matrix.Identity);
            Assert.That(bounds, Is.Not.Null, "The sharp accidental should be present in the drawing.");
            Assert.That(bounds.Value.Left, Is.EqualTo(left).Within(0.1));
            Assert.That(bounds.Value.Top, Is.EqualTo(top).Within(0.1));
            Assert.That(bounds.Value.Width, Is.EqualTo(width).Within(0.1));
            Assert.That(bounds.Value.Height, Is.EqualTo(height).Within(0.1));
        }

        [TestCase("visible")]
        [TestCase("hidden")]
        public void SymbolViewBox_IsScaledRegardlessOfOverflow(string overflow)
        {
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='300' height='300'>" +
                "<defs><symbol id='s' viewBox='0 0 1000 1000' overflow='" + overflow + "'>" +
                "<rect x='100' y='100' width='200' height='300'/></symbol></defs>" +
                "<use xlink:href='#s' x='20' y='30' width='200' height='200'/></svg>";
            Rect bounds = Render(svg).Bounds;
            Assert.That(bounds.Left, Is.EqualTo(40).Within(0.01));
            Assert.That(bounds.Top, Is.EqualTo(50).Within(0.01));
            Assert.That(bounds.Width, Is.EqualTo(40).Within(0.01));
            Assert.That(bounds.Height, Is.EqualTo(60).Within(0.01));
        }

        [TestCase("xMinYMin meet", 20, 100)]
        [TestCase("xMidYMid meet", 70, 100)]
        [TestCase("xMaxYMax meet", 120, 100)]
        [TestCase("none", 20, 200)]
        public void SymbolViewBox_UsesOriginAndAspectAlignment(string alignment, double left, double width)
        {
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='300' height='300'>" +
                "<defs><symbol id='s' viewBox='10 20 100 200' preserveAspectRatio='" + alignment + "' overflow='visible'>" +
                "<rect x='10' y='20' width='100' height='200'/></symbol></defs>" +
                "<use xlink:href='#s' x='20' y='30' width='200' height='200'/></svg>";
            Rect bounds = Render(svg).Bounds;
            Assert.That(bounds.Left, Is.EqualTo(left).Within(0.01));
            Assert.That(bounds.Top, Is.EqualTo(30).Within(0.01));
            Assert.That(bounds.Width, Is.EqualTo(width).Within(0.01));
            Assert.That(bounds.Height, Is.EqualTo(200).Within(0.01));
        }

        [TestCase("visible", 50, 300, false)]
        [TestCase("hidden", 100, 200, false)]
        [TestCase("hidden", 100, 200, true)]
        public void SymbolOverflow_ClipsToViewportRatherThanViewBox(string overflow, double left, double width, bool resources)
        {
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='400' height='200' viewBox='0 0 400 200'>" +
                "<defs><symbol id='s' viewBox='0 0 100 100' overflow='" + overflow + "'>" +
                "<rect x='-100' y='0' width='300' height='100'/></symbol></defs>" +
                "<use xlink:href='#s' x='100' y='50' width='200' height='100'/></svg>";
            Rect bounds = Render(svg, resources).Bounds;
            Assert.That(bounds.Left, Is.EqualTo(left).Within(0.01));
            Assert.That(bounds.Top, Is.EqualTo(50).Within(0.01));
            Assert.That(bounds.Width, Is.EqualTo(width).Within(0.01));
            Assert.That(bounds.Height, Is.EqualTo(100).Within(0.01));
        }

        [Test]
        public void SymbolUseTransform_AppliesAfterViewBoxAndUsePosition()
        {
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='400' height='400'>" +
                "<defs><symbol id='s' viewBox='0 0 100 100' overflow='visible'><rect x='10' y='20' width='30' height='40'/></symbol></defs>" +
                "<use xlink:href='#s' x='20' y='30' width='200' height='200' transform='translate(5 10) scale(2)'/></svg>";
            Rect bounds = Render(svg).Bounds;
            Assert.That(bounds.Left, Is.EqualTo(85).Within(0.01));
            Assert.That(bounds.Top, Is.EqualTo(150).Within(0.01));
            Assert.That(bounds.Width, Is.EqualTo(120).Within(0.01));
            Assert.That(bounds.Height, Is.EqualTo(160).Within(0.01));
        }

        [Test]
        public void SymbolWithoutViewBox_DoesNotScaleToUseDimensions()
        {
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='300' height='300'>" +
                "<defs><symbol id='s' overflow='visible'><rect x='10' y='20' width='30' height='40'/></symbol></defs>" +
                "<use xlink:href='#s' x='50' y='60' width='200' height='200'/></svg>";
            Rect bounds = Render(svg).Bounds;
            Assert.That(bounds.Left, Is.EqualTo(60).Within(0.01));
            Assert.That(bounds.Top, Is.EqualTo(80).Within(0.01));
            Assert.That(bounds.Width, Is.EqualTo(30).Within(0.01));
            Assert.That(bounds.Height, Is.EqualTo(40).Within(0.01));
        }

        [TestCase("0", "100", "0 0 100 100")]
        [TestCase("100", "0", "0 0 100 100")]
        [TestCase("100", "100", "0 0 0 100")]
        public void SymbolWithEmptyViewport_DoesNotRender(string width, string height, string viewBox)
        {
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='300' height='300'>" +
                "<defs><symbol id='s' viewBox='" + viewBox + "' overflow='visible'><rect width='100' height='100'/></symbol></defs>" +
                "<use xlink:href='#s' x='20' y='30' width='" + width + "' height='" + height + "'/></svg>";
            Assert.That(Render(svg).Bounds.IsEmpty, Is.True);
        }

        [Test]
        public void EnsureViewboxPosition_UsesTransformedRatherThanLocalBounds()
        {
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' width='200' height='200'>" +
                "<g transform='translate(100 80)'><rect x='-20' y='-30' width='10' height='10'/></g></svg>";
            Rect bounds = Render(svg).Bounds;
            Assert.That(bounds.Left, Is.EqualTo(80).Within(0.01));
            Assert.That(bounds.Top, Is.EqualTo(50).Within(0.01));
        }

        [Test]
        public void EnsureViewboxPosition_StillMovesNegativeDrawingBoundsIntoView()
        {
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' width='200' height='200' overflow='visible'>" +
                "<g transform='translate(10 5)'><rect x='-20' y='-30' width='10' height='10'/></g></svg>";
            Rect bounds = Render(svg).Bounds;
            Assert.That(bounds.Left, Is.EqualTo(0).Within(0.01));
            Assert.That(bounds.Top, Is.EqualTo(0).Within(0.01));
        }

        [Test]
        public void EnsureViewboxPosition_DoesNotMoveAnAlreadyVisibleAxis()
        {
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' width='200' height='200' overflow='visible'>" +
                "<rect x='40' y='-30' width='10' height='10'/></svg>";
            Rect bounds = Render(svg).Bounds;
            Assert.That(bounds.Left, Is.EqualTo(40).Within(0.01));
            Assert.That(bounds.Top, Is.EqualTo(0).Within(0.01));
        }

        [Test]
        public void EnsureViewboxPosition_CanBeDisabled()
        {
            string svg = "<svg xmlns='http://www.w3.org/2000/svg' width='200' height='200' overflow='visible'>" +
                "<rect x='40' y='-30' width='10' height='10'/></svg>";
            var settings = new WpfDrawingSettings { IncludeRuntime = false, EnsureViewboxPosition = false };
            using (var reader = new FileSvgReader(settings))
            using (var input = new StringReader(svg))
            {
                Rect bounds = reader.Read(input).Bounds;
                Assert.That(bounds.Left, Is.EqualTo(40).Within(0.01));
                Assert.That(bounds.Top, Is.EqualTo(-30).Within(0.01));
            }
        }

        private static DrawingGroup Render(string svg, bool resources = false)
        {
            var settings = new WpfDrawingSettings { IncludeRuntime = false };
            settings[WpfDrawingSettings.PropertyIsResources] = resources;
            using (var reader = new FileSvgReader(settings))
            using (var input = new StringReader(svg))
            {
                return reader.Read(input);
            }
        }

        private static Rect? FindGroupBounds(Drawing drawing, string id, Matrix ancestors)
        {
            var group = drawing as DrawingGroup;
            if (group == null)
            {
                return null;
            }

            if (SvgObject.GetId(group) == id)
            {
                return new MatrixTransform(ancestors).TransformBounds(group.Bounds);
            }

            Matrix transform = group.Transform == null ? Matrix.Identity : group.Transform.Value;
            transform.Append(ancestors);
            foreach (Drawing child in group.Children)
            {
                Rect? bounds = FindGroupBounds(child, id, transform);
                if (bounds.HasValue)
                {
                    return bounds;
                }
            }
            return null;
        }
    }
}
