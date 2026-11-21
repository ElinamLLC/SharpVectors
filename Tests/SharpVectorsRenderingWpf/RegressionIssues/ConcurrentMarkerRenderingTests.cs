using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using NUnit.Framework;
using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;

namespace SharpVectors.Rendering.Wpf.Tests.RegressionIssues
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class ConcurrentMarkerRenderingTests
    {
        [Test]
        public void MarkerRendering_RemainsThreadSafeAcrossConcurrentDocuments()
        {
            string svgPath = TestFileLocator.ResolveFromRepo(
                "Samples", "W3cSvgTestSuites", "Svg11", "svg", "painting-marker-01-f.svg");

            if (!File.Exists(svgPath))
            {
                Assert.Ignore($"W3C SVG file not found at {svgPath}");
            }

            var settings = new WpfDrawingSettings { IncludeRuntime = true };
            if (!WpfRenderingCache.IsInitialized)
            {
                WpfRenderingCache.Initialize(settings.CacheInactivityPeriod,
                    settings.CacheCleanupInterval, Dispatcher.CurrentDispatcher);
            }

            var tasks = new Task[8];
            for (int i = 0; i < tasks.Length; i++)
            {
                tasks[i] = Task.Run(() =>
                {
                    for (int iteration = 0; iteration < 10; iteration++)
                    {
                        var reader = new FileSvgReader(new WpfDrawingSettings { IncludeRuntime = true });
                        var drawing = reader.Read(svgPath);
                        Assert.That(drawing, Is.Not.Null);
                    }
                });
            }

            Task.WaitAll(tasks);
        }
    }
}
