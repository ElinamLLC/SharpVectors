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
    public sealed class ExtremeViewboxRenderingTest
    {
        [TestCase("UserSamples", "testNewSQ104.svg", 586, -2506, 1200, 1650)]
        public void NegativeOrOffsetViewbox_ShouldRemainClippedAndFitCanvas(
            string category, string fileName, double viewX, double viewY, double viewWidth, double viewHeight)
        {
            string path = TestFileLocator.ResolveFromRepo(
                "Samples", "WpfTestSvgSample", "Output", "Samples", category, fileName);
            if (!File.Exists(path))
            {
                Assert.Ignore($"ViewBox sample not found at {path}");
            }

            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings
            {
                IncludeRuntime = false,
                IgnoreRootViewbox = false
            }))
            {
                drawing = reader.Read(path);
            }

            Assert.That(drawing, Is.Not.Null);
            DrawingGroup rootDrawing = drawing.Children[0] as DrawingGroup;
            Assert.That(rootDrawing, Is.Not.Null);
            Assert.That(rootDrawing.ClipGeometry, Is.Not.Null,
                "The viewer must retain the root viewBox clip while normalizing its display coordinates.");
            AssertRect(rootDrawing.ClipGeometry.Bounds, viewX, viewY, viewWidth, viewHeight);

            Rect sourceBounds = drawing.Bounds;
            var canvas = new SvgDrawingCanvas();
            canvas.RenderDiagrams(drawing);

            Assert.That(canvas.Bounds.X, Is.EqualTo(0).Within(0.01));
            Assert.That(canvas.Bounds.Y, Is.EqualTo(0).Within(0.01));
            Assert.That(canvas.Bounds.Width, Is.EqualTo(sourceBounds.Width).Within(0.01));
            Assert.That(canvas.Bounds.Height, Is.EqualTo(sourceBounds.Height).Within(0.01));
            Assert.That(canvas.DisplayOffset.X, Is.EqualTo(sourceBounds.X).Within(0.01));
            Assert.That(canvas.DisplayOffset.Y, Is.EqualTo(sourceBounds.Y).Within(0.01));
        }

        [Test]
        public void Issue243_ShouldShowFourTrafficLightsOutsideViewbox()
        {
            string path = TestFileLocator.ResolveFromRepo(
                "Samples", "WpfTestSvgSample", "Output", "Samples", "Issues", "Issue243.svg");
            if (!File.Exists(path))
            {
                Assert.Ignore($"ViewBox sample not found at {path}");
            }

            DrawingGroup drawing;
            using (var reader = new FileSvgReader(new WpfDrawingSettings
            {
                IncludeRuntime = false,
                IgnoreRootViewbox = false
            }))
            {
                drawing = reader.Read(path);
            }

            Assert.That(drawing, Is.Not.Null);
            DrawingGroup rootDrawing = drawing.Children[0] as DrawingGroup;
            Assert.That(rootDrawing, Is.Not.Null);
            Assert.That(rootDrawing.ClipGeometry, Is.Null,
                "The explicit overflow=visible setting should reveal artwork outside the narrow viewBox.");
            Assert.That(rootDrawing.Transform, Is.Not.Null,
                "The root viewBox transform should remain active while overflow is visible.");
            Assert.That(drawing.Bounds.Width, Is.GreaterThan(400),
                "The four horizontally arranged traffic lights should extend across the viewer.");
            Assert.That(drawing.Bounds.Height, Is.GreaterThan(230));

            var canvas = new SvgDrawingCanvas();
            canvas.RenderDiagrams(drawing);

            Assert.That(canvas.Bounds.X, Is.EqualTo(0).Within(0.01));
            Assert.That(canvas.Bounds.Y, Is.EqualTo(0).Within(0.01));
            Assert.That(canvas.Bounds.Width, Is.EqualTo(drawing.Bounds.Width).Within(0.01));
        }

        private static void AssertRect(Rect actual, double x, double y, double width, double height)
        {
            const double tolerance = 0.01;
            Assert.That(actual.X, Is.EqualTo(x).Within(tolerance));
            Assert.That(actual.Y, Is.EqualTo(y).Within(tolerance));
            Assert.That(actual.Width, Is.EqualTo(width).Within(tolerance));
            Assert.That(actual.Height, Is.EqualTo(height).Within(tolerance));
        }
    }
}
