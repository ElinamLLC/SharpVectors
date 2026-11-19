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
    public sealed class Issue307_TSpanWhitespaceRegressionTest
    {
        [Test]
        public void Issue307_TSpanWordSeparator_IsPreserved()
        {
            string baselineSvg = @"<?xml version='1.0' encoding='utf-8'?>
<svg width='170mm' height='222mm' viewBox='0 0 170 222' xmlns='http://www.w3.org/2000/svg'>
  <text x='13.914' y='13.484' stroke='none' fill='#000000ff' font-family='Arial' font-size='3.174'>Failing test!</text>
</svg>";

            string tspanSvg = @"<?xml version='1.0' encoding='utf-8'?>
<svg width='170mm' height='222mm' viewBox='0 0 170 222' xmlns='http://www.w3.org/2000/svg'>
  <text x='13.914' y='13.484' stroke='none' fill='#000000ff' font-family='Arial' font-size='3.174'><tspan fill='green'>Failing</tspan><tspan> </tspan><tspan fill='red'>test!</tspan></text>
</svg>";

            string baseDir = TestContext.CurrentContext.TestDirectory;
            string baselinePath = Path.Combine(baseDir, "Issue307_baseline.svg");
            string tspanPath = Path.Combine(baseDir, "Issue307_tspan.svg");

            File.WriteAllText(baselinePath, baselineSvg);
            File.WriteAllText(tspanPath, tspanSvg);

            try
            {
                var settings = new WpfDrawingSettings { IncludeRuntime = false };

                DrawingGroup baseline;
                DrawingGroup tspan;
                using (var reader = new FileSvgReader(settings))
                {
                    baseline = reader.Read(baselinePath);
                    tspan = reader.Read(tspanPath);
                }

                Assert.That(baseline, Is.Not.Null);
                Assert.That(tspan, Is.Not.Null);

                double baselineWidth = baseline.Bounds.Width;
                double tspanWidth = tspan.Bounds.Width;
                double widthDiff = System.Math.Abs(baselineWidth - tspanWidth);

                Assert.That(widthDiff, Is.LessThanOrEqualTo(0.6),
                    $"Expected tspan text width to match plain text width when separator space is preserved. " +
                    $"Baseline={baselineWidth:F3}, TSpan={tspanWidth:F3}, Diff={widthDiff:F3}");
            }
            finally
            {
                if (File.Exists(baselinePath))
                {
                    File.Delete(baselinePath);
                }
                if (File.Exists(tspanPath))
                {
                    File.Delete(tspanPath);
                }
            }
        }
    }
}