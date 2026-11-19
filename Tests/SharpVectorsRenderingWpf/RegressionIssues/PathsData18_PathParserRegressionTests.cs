using System.Linq;

using NUnit.Framework;

using SharpVectors.Dom.Svg;

namespace SharpVectors.Rendering.Wpf.Tests.RegressionIssues
{
    [TestFixture]
    public sealed class PathsData18_PathParserRegressionTests
    {
        [Test]
        public void HorizontalCommand_StopsAtInvalidCharacter_AndKeepsConsumedSegment()
        {
            var list = new SvgPathSegList("M 20 100 H 40#90", false);
            var endpoints = list.Points;

            Assert.That(endpoints.Length, Is.EqualTo(2));
            Assert.That(endpoints[0].X, Is.EqualTo(20).Within(0.0001));
            Assert.That(endpoints[0].Y, Is.EqualTo(100).Within(0.0001));
            Assert.That(endpoints[1].X, Is.EqualTo(40).Within(0.0001));
            Assert.That(endpoints[1].Y, Is.EqualTo(100).Within(0.0001));
        }

        [Test]
        public void HorizontalCommand_ParsesAdjacentDecimalStart_AsNextNumber()
        {
            var list = new SvgPathSegList("M 20 120 H 40.5.6", false);
            var endpoints = list.Points;

            Assert.That(endpoints.Length, Is.EqualTo(3));

            float[] xs = endpoints.Select(p => p.X).ToArray();
            float[] ys = endpoints.Select(p => p.Y).ToArray();

            Assert.That(xs[0], Is.EqualTo(20).Within(0.0001));
            Assert.That(xs[1], Is.EqualTo(40.5).Within(0.0001));
            Assert.That(xs[2], Is.EqualTo(0.6).Within(0.0001));

            Assert.That(ys[0], Is.EqualTo(120).Within(0.0001));
            Assert.That(ys[1], Is.EqualTo(120).Within(0.0001));
            Assert.That(ys[2], Is.EqualTo(120).Within(0.0001));
        }

        [Test]
        public void RelativeHorizontalCommand_ParsesSignAsImplicitSeparator()
        {
            var list = new SvgPathSegList("M 20 140 h 10-20", false);
            var endpoints = list.Points;

            Assert.That(endpoints.Length, Is.EqualTo(3));
            Assert.That(endpoints[0].X, Is.EqualTo(20).Within(0.0001));
            Assert.That(endpoints[1].X, Is.EqualTo(30).Within(0.0001));
            Assert.That(endpoints[2].X, Is.EqualTo(10).Within(0.0001));

            Assert.That(endpoints[0].Y, Is.EqualTo(140).Within(0.0001));
            Assert.That(endpoints[1].Y, Is.EqualTo(140).Within(0.0001));
            Assert.That(endpoints[2].Y, Is.EqualTo(140).Within(0.0001));
        }

        [Test]
        public void RelativeCurveAfterClose_UsesClosedSubpathStartAsCurrentPoint()
        {
            var list = new SvgPathSegList(
                "m 3180 1330 c 1 1 2 2 10 10 z m 0 10 c 1 1 2 2 3 3", false);

            var curve = list[4] as SvgPathSegCurvetoCubicRel;
            Assert.That(curve, Is.Not.Null);

            Assert.That(curve.Limits[0].X, Is.EqualTo(3180).Within(0.0001));
            Assert.That(curve.Limits[0].Y, Is.EqualTo(1340).Within(0.0001));
            Assert.That(curve.AbsXY.X, Is.EqualTo(3183).Within(0.0001));
            Assert.That(curve.AbsXY.Y, Is.EqualTo(1343).Within(0.0001));
        }

        [Test]
        public void StartPath_ResetsPathFlagsAndRelativeCurrentPoint()
        {
            var list = new SvgPathSegList(string.Empty, false);
            var handler = new SvgPathSegHandler(list);

            handler.StartPath();
            handler.MovetoAbs(10, 20);
            handler.CurvetoCubicAbs(11, 21, 12, 22, 13, 23);
            handler.ClosePath();
            handler.EndPath();

            Assert.That(handler.IsClosed, Is.True);
            Assert.That(handler.MayHaveCurves, Is.True);

            handler.StartPath();
            handler.MovetoRel(3, 4);

            Assert.That(handler.IsClosed, Is.False);
            Assert.That(handler.MayHaveCurves, Is.False);
            Assert.That(list.NumberOfItems, Is.EqualTo(1));
            Assert.That(list[0].AbsXY.X, Is.EqualTo(3).Within(0.0001));
            Assert.That(list[0].AbsXY.Y, Is.EqualTo(4).Within(0.0001));
        }
    }
}