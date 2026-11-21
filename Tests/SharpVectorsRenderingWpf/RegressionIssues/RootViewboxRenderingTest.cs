using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using NUnit.Framework;
using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;

namespace SharpVectors.Rendering.Wpf.Tests.RegressionIssues
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public sealed class RootViewboxRenderingTest
    {
        [TestCase("0_g2emrupxrcm_0_4.svg", 214.8981, -0.0334, 936.2039, 662.0668)]
        [TestCase("Globe.svg", 550, 550, 700, 700)]
        [TestCase("Kompas-Graphics.svg", 0, 0, 1188, 840)]
        public void RootViewbox_ShouldClipAndKeepViewportPositionUnlessIgnored(
            string fileName, double expectedX, double expectedY, double expectedWidth, double expectedHeight)
        {
            string path = TestFileLocator.ResolveFromRepo("Samples", "WpfTestSvgSample", "Output", "Samples", "UserSamples", fileName);
            if (!File.Exists(path))
            {
                Assert.Ignore($"ViewBox sample not found at {path}");
            }

            DrawingGroup clippedDrawing = Read(path, false);
            DrawingGroup clippedRoot = clippedDrawing.Children[0] as DrawingGroup;

            Assert.That(clippedRoot, Is.Not.Null, "Expected the root SVG drawing group.");
            Assert.That(clippedRoot.ClipGeometry, Is.Not.Null,
                "A non-identity root viewBox transform must retain its viewport clip.");
            AssertRect(clippedRoot.ClipGeometry.Bounds, expectedX, expectedY, expectedWidth, expectedHeight);
            Assert.That(clippedDrawing.Bounds.X, Is.InRange(-0.5, 2.0),
                "Root viewBox rendering should keep the drawing aligned to the viewport origin.");
            Assert.That(clippedDrawing.Bounds.Y, Is.InRange(-0.5, 2.0),
                "Root viewBox rendering should keep the drawing aligned to the viewport origin.");

            DrawingGroup unclippedDrawing = Read(path, true);
            DrawingGroup unclippedRoot = unclippedDrawing.Children[0] as DrawingGroup;

            Assert.That(unclippedRoot, Is.Not.Null, "Expected the root SVG drawing group.");
            Assert.That(unclippedRoot.ClipGeometry, Is.Null,
                "IgnoreRootViewbox should remove the root SVG viewport clip.");
        }

        private static DrawingGroup Read(string path, bool ignoreRootViewbox)
        {
            using (var reader = new FileSvgReader(new WpfDrawingSettings
            {
                IncludeRuntime = false,
                IgnoreRootViewbox = ignoreRootViewbox
            }))
            {
                DrawingGroup drawing = reader.Read(path);
                Assert.That(drawing, Is.Not.Null, $"Expected sample to render: {path}");
                return drawing;
            }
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
