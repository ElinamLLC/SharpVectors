using System.IO;
using System.Threading;

using NUnit.Framework;

using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;

using System.Windows.Media;

namespace SharpVectors.Rendering.Wpf.Tests.RegressionIssues
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public sealed class Issue149_LabelPracticalRenderingTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "WpfTestSvgSample", "Output", "Samples", "Issues", "Issue149-label.svg");

        [TestCase(false)]
        [TestCase(true)]
        public void Issue149_LabelSvg_RendersWithoutExceptions(bool includeRuntime)
        {
            if (!File.Exists(SvgPath))
            {
                Assert.Ignore($"Issue sample not found at {SvgPath}");
            }

            DrawingGroup drawing = null;

            Assert.DoesNotThrow(() =>
            {
                using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = includeRuntime }))
                {
                    drawing = reader.Read(SvgPath);
                }
            }, $"Expected Issue149 sample to render without exceptions (IncludeRuntime={includeRuntime}).");

            Assert.That(drawing, Is.Not.Null,
                $"Expected non-null drawing for Issue149 sample (IncludeRuntime={includeRuntime}).");

            Assert.That(drawing.CanFreeze, Is.True,
                $"Expected Issue149 drawing to be freezable for async UI handoff (IncludeRuntime={includeRuntime}).");
            Assert.DoesNotThrow(() => drawing.Freeze(),
                $"Expected Issue149 drawing freeze to succeed (IncludeRuntime={includeRuntime}).");
        }
    }
}
