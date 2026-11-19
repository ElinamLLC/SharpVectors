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
    public sealed class StructFrag05_NonSvgAnchorRegressionTest
    {
        private static readonly string SvgPath = TestFileLocator.ResolveFromRepo(
            "Samples", "W3cSvgTestSuites", "Svg11", "svg", "struct-frag-05-t.svg");

        [Test]
        public void StructFrag05_ForeignNamespaceAnchor_DoesNotThrow()
        {
            if (!File.Exists(SvgPath))
            {
                Assert.Ignore($"W3C SVG file not found at {SvgPath}");
            }

            DrawingGroup drawing = null;

            Assert.DoesNotThrow(() =>
            {
                using (var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = false }))
                {
                    drawing = reader.Read(SvgPath);
                }
            });

            Assert.That(drawing, Is.Not.Null);
            Assert.That(drawing.Children.Count, Is.GreaterThan(0));
        }
    }
}