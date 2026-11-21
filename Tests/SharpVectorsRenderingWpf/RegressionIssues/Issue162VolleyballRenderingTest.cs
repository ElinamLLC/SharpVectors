using System;
using System.IO;
using System.Threading;
using NUnit.Framework;
using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;

namespace SharpVectors.Rendering.Wpf.Tests.RegressionIssues
{
    [TestFixture]
    public class Issue162VolleyballRenderingTest
    {
        [TestCase(true)]
        [TestCase(false)]
        [Apartment(ApartmentState.STA)]
        public void VolleyballStrokeDoesNotExtendBeyondLeftContour(bool optimizePath)
        {
            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory ?? AppContext.BaseDirectory;
            string svgPath = Path.Combine(baseDirectory, "Data", "Issue162_volleyball-01.svg");
            var settings = new WpfDrawingSettings
            {
                IncludeRuntime = false,
                OptimizePath = optimizePath
            };

            using (var reader = new FileSvgReader(settings))
            {
                var drawing = reader.Read(svgPath);

                Assert.That(drawing, Is.Not.Null);
                Assert.That(drawing.Bounds.Left, Is.GreaterThanOrEqualTo(190),
                    "A near-linear, huge-radius arc must not create a stray stroke on the left side.");
            }
        }
    }
}
