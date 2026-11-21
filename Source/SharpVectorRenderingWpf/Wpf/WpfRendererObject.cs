using System;
using System.Diagnostics;
using System.Text.RegularExpressions;

using System.Windows;
using System.Windows.Media;

using SharpVectors.Dom;
using SharpVectors.Dom.Svg;

namespace SharpVectors.Renderers.Wpf
{
    public abstract class WpfRendererObject : DependencyObject, IDisposable
    {
        #region Private Fields

        private static readonly Regex _regFix = new Regex(@"[^[0-9a-zA-Z]]*");

        private static readonly Regex _regExCaps = new Regex(@"(?<=[A-Z])(?=[A-Z][a-z]) |
                 (?<=[^A-Z])(?=[A-Z]) | (?<=[A-Za-z])(?=[^A-Za-z])", RegexOptions.IgnorePatternWhitespace);

        #endregion

        #region Protected Fields

        protected bool _isDisposed; // To detect redundant calls
        protected WpfDrawingContext _context;

        // TODO-PAUL: Consider the possibility of providing this as option!
        protected bool _flattenClosedPath; // Experiental options
        protected double _flattenTolerance;
        protected ToleranceType _flattenToleranceType;

        #endregion

        #region Constructors and Destructor

        protected WpfRendererObject()
        {
            _flattenClosedPath    = false;
            _flattenTolerance     = 0.0022;
            _flattenToleranceType = ToleranceType.Relative;
        }

        protected WpfRendererObject(WpfDrawingContext context)
            : this()
        {
            _context = context;
        }

        // TODO: override a finalizer only if Dispose(bool disposing) above has code to free unmanaged resources.
        ~WpfRendererObject()
        {
            // Do not change this code. Put cleanup code in Dispose(bool disposing) above.
            this.Dispose(false);
        }

        #endregion

        #region Public Properties

        public bool IsDisposed
        {
            get {
                return _isDisposed;
            }
        }

        public virtual WpfDrawingContext Context
        {
            get {
                return _context;
            }
        }

        public virtual bool IsInitialized
        {
            get {
                return (_context != null);
            }
        }

        #endregion

        #region Public Methods

        public static bool IsNullOrIdentity(Transform transform)
        {
            return (transform == null || transform.Value.IsIdentity);
        }

        public static bool SplitByCaps(string input, out string output)
        {
            output = input;
            if (string.IsNullOrWhiteSpace(input))
            {
                return false;
            }
            output = _regExCaps.Replace(input, " ");

            return output.Length > input.Length;
        }

        public static string GetElementName(SvgElement element, WpfDrawingContext context = null)
        {
            if (element == null)
            {
                return string.Empty;
            }
            if (context != null && context.IDVisitor != null)
            {
                return context.IDVisitor.Visit(element, context);
            }
            string elementId = element.Id;
            if (string.IsNullOrWhiteSpace(elementId))
            {
                return string.Empty;
            }
            elementId = elementId.Trim();
            if (IsValidIdentifier(elementId))
            {
                return elementId;
            }

            return _regFix.Replace(elementId, "_");
        }

        public static string GetElementClassName(SvgElement element, WpfDrawingContext context = null)
        {
            if (element == null)
            {
                return string.Empty;
            }
            if (context != null && context.ClassVisitor != null)
            {
                return context.ClassVisitor.Visit(element, context);
            }

            string className = (element as ISvgStylable)?.ClassName?.BaseVal?.Trim();
            return string.IsNullOrWhiteSpace(className) ? string.Empty : className;
        }

        public static bool IsValidIdentifier(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
            {
                return false;
            }

            if (!IsIdentifierStart(identifier[0]))
            {
                return false;
            }

            for (int i = 1; i < identifier.Length; i++)
            {
                if (!IsIdentifierPart(identifier[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool IsIdentifierStart(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_' || char.IsLetter(c);
        }

        public static bool IsIdentifierPart(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')
                || c == '_' || (c >= '0' && c <= '9') || char.IsLetter(c);
        }

        public static Transform Combine(Transform first, Transform second,
            bool groupedFormat, bool checkEquality = true)
        {
            if (first == null && second == null)
            {
                return null;
            }
            if (first == null)
            {
                return second;
            }
            if (second == null)
            {
                return first;
            }
            if (first.Value.IsIdentity)
            {
                return second;
            }
            if (second.Value.IsIdentity)
            {
                return first;
            }
            if (checkEquality && Matrix.Equals(first.Value, second.Value))
            {
                return first;
            }
            if (groupedFormat)
            {
                TransformGroup transformGroup = new TransformGroup();
                transformGroup.Children.Add(first);
                transformGroup.Children.Add(second);

                return transformGroup;
            }
            return new MatrixTransform(Matrix.Multiply(first.Value, second.Value));
        }

        #endregion

        #region Geometry Methods

        public Geometry CreateGeometry(ISvgElement element, bool optimizePath)
        {
            if (element == null || element.RenderingHint != SvgRenderingHint.Shape)
            {
                return null;
            }

            try
            {
                string localName = element.LocalName;
                switch (localName)
                {
                    case SvgConstants.TagEllipse: 
                        return CreateGeometry((SvgEllipseElement)element);
                    case SvgConstants.TagRect:
                        return CreateGeometry((SvgRectElement)element);
                    case SvgConstants.TagLine:
                        return CreateGeometry((SvgLineElement)element);
                    case SvgConstants.TagPath:
                        if (optimizePath)
                        {
                            return CreateGeometryEx((SvgPathElement)element);
                        }
                        return CreateGeometry((SvgPathElement)element);
                    case SvgConstants.TagCircle:
                        return CreateGeometry((SvgCircleElement)element);
                    case SvgConstants.TagPolyline:
                        return CreateGeometry((SvgPolylineElement)element);
                    case SvgConstants.TagPolygon:
                        return CreateGeometry((SvgPolygonElement)element);
                }

            }
            catch (Exception ex)
            {
                // Log the error with element info for better debugging
                string elementId = (element is SvgElement svgElem) ? svgElem.Id ?? "[no-id]" : "[unknown]";
                Debug.WriteLine("Failed to create geometry for <" + element.LocalName + "> id=" + elementId + 
                    " - " + ex.GetType().Name + ": " + ex.Message);
                return null;
            }

            return null;
        }

        #region SvgEllipseElement Geometry

        public Geometry CreateGeometry(SvgEllipseElement element)
        {
            double _cx = Math.Round(element.Cx.AnimVal.Value, 4);
            double _cy = Math.Round(element.Cy.AnimVal.Value, 4);
            double _rx = Math.Round(element.Rx.AnimVal.Value, 4);
            double _ry = Math.Round(element.Ry.AnimVal.Value, 4);

            // New in SVG 2. The auto value for rx and ry was added to allow consistent parsing of these properties for both ellipses and rectangles.
            // Previously, if either rx or ry was unspecified, the ellipse would not render.
            double r = Math.Max(_rx, _ry);

            if (_rx <= 0 || _ry <= 0)
            {
                if (r <= 0)
                {
                    return null;
                }
                else
                {
                    if (_rx <= 0 && !element.HasAttribute("rx"))
                    {
                        _rx = r;
                    }
                    else if (_ry <= 0 && !element.HasAttribute("ry"))
                    {
                        _ry = r;
                    }
                }
                if (_rx <= 0 || _ry <= 0)
                {
                    return null;
                }
            }

            EllipseGeometry geometry = new EllipseGeometry(new Point(_cx, _cy), _rx, _ry);

            return geometry;
        }

        #endregion

        #region SvgRectElement Geometry

        public Geometry CreateGeometry(SvgRectElement element)
        {
            double dx     = Math.Round(element.X.AnimVal.Value,      4);
            double dy     = Math.Round(element.Y.AnimVal.Value,      4);
            double width  = Math.Round(element.Width.AnimVal.Value,  4);
            double height = Math.Round(element.Height.AnimVal.Value, 4);
            double rx     = Math.Round(element.Rx.AnimVal.Value,     4);
            double ry     = Math.Round(element.Ry.AnimVal.Value,     4);

            if (width <= 0 || height <= 0)
            {
                return null;
            }
            if (rx <= 0 && ry > 0)
            {
                rx = ry;
            }
            else if (rx > 0 && ry <= 0)
            {
                ry = rx;
            }

            return new RectangleGeometry(new Rect(dx, dy, width, height), rx, ry);
        }

        #endregion

        #region SvgLineElement Geometry

        public Geometry CreateGeometry(SvgLineElement element)
        {
            return new LineGeometry(new Point(Math.Round(element.X1.AnimVal.Value, 4),
                Math.Round(element.Y1.AnimVal.Value, 4)),
                new Point(Math.Round(element.X2.AnimVal.Value, 4), Math.Round(element.Y2.AnimVal.Value, 4)));
        }

        #endregion

        #region SvgPathElement Geometry

        public Geometry CreateGeometryEx(SvgPathElement element)
        {
            PathGeometry geometry = new PathGeometry();

            string pathScript = element.PathScript;
            if (string.IsNullOrWhiteSpace(pathScript))
            {
                return geometry;
            }

            var comparer = StringComparison.OrdinalIgnoreCase;
            string fillRule = element.GetPropertyValue("fill-rule");
            string clipRule = element.GetAttribute("clip-rule");
            if (!string.IsNullOrWhiteSpace(clipRule) && string.Equals(clipRule, "evenodd", comparer) 
                || string.Equals(clipRule, CssConstants.ValNonzero, comparer))
            {
                fillRule = clipRule;
            }
            if (string.Equals(fillRule, "evenodd", comparer))
                geometry.FillRule = FillRule.EvenOdd;
            else if (string.Equals(fillRule, CssConstants.ValNonzero, comparer))
                geometry.FillRule = FillRule.Nonzero;

            try
            {
                geometry.Figures = PathFigureCollection.Parse(pathScript);

                bool hasBacktracking = NormalizePathGeometry(geometry);
                if (hasBacktracking)
                {
                    return CreateGeometry(element);
                }

                // Note: PathFigureCollection.Parse() may return figures with zero bounds but still valid rendering
                // instructions. We keep all figures to ensure complete SVG compliance.
                // Some W3C SVGs and icons were being inappropriately filtered out before.



                if (_flattenClosedPath && element.IsClosed &&
                    geometry.MayHaveCurves() == element.MayHaveCurves)
                {
                    int closedCount = 0;
                    foreach (var figure in geometry.Figures)
                    {
                        if (figure.IsClosed)
                        {
                            closedCount++;
                        }
                    }

                    if (geometry.Figures.Count == closedCount)
                    {
                        return geometry.GetFlattenedPathGeometry(_flattenTolerance, _flattenToleranceType);
                    }
                }

                return geometry;
            }
            catch (Exception ex)
            {
                // Catch ALL exceptions (FormatException, ArgumentException, etc.) from WPF path parsing
                // and fallback to manual SVG path parsing which is more robust
                string elementId = element.GetAttribute("id");
                Trace.TraceWarning("WPF path parsing failed for " + (string.IsNullOrEmpty(elementId) ? "path" : "path id=" + elementId) 
                    + " (" + ex.GetType().Name + "): " + ex.Message + " - Falling back to manual SVG path parsing.");
                return CreateGeometry(element);
            }
        }

        private static bool NormalizePathGeometry(PathGeometry geometry)
        {
            if (geometry == null || geometry.Figures == null || geometry.Figures.Count == 0)
            {
                return false;
            }

            bool hasBacktracking = false;

            foreach (var figure in geometry.Figures)
            {
                Point previousPoint = figure.StartPoint;
                Vector previousVector = new Vector();
                bool hasPreviousVector = false;
                LineSegment previousLineSegment = null;

                for (int i = 0; i < figure.Segments.Count; i++)
                {
                    PathSegment segment = figure.Segments[i];
                    if (segment == null || !segment.IsStroked)
                    {
                        continue;
                    }

                    ArcSegment arc = segment as ArcSegment;
                    if (arc != null && IsEffectivelyLinearArc(arc.Size.Width, arc.Size.Height,
                        arc.IsLargeArc, previousPoint, arc.Point))
                    {
                        var line = new LineSegment(arc.Point, arc.IsStroked)
                        {
                            IsSmoothJoin = arc.IsSmoothJoin
                        };
                        figure.Segments[i] = segment = line;
                    }

                    if (segment is LineSegment lineSegment)
                    {
                        Point currentPoint = lineSegment.Point;
                        Vector currentVector = currentPoint - previousPoint;

                        if (IsBacktracking(previousVector, currentVector, hasPreviousVector))
                        {
                            hasBacktracking = true;
                            lineSegment.IsSmoothJoin = true;
                            if (previousLineSegment != null)
                            {
                                previousLineSegment.IsSmoothJoin = true;
                            }
                        }

                        hasPreviousVector = currentVector.LengthSquared > 1e-12;
                        previousVector = currentVector;
                        previousPoint = currentPoint;
                        previousLineSegment = lineSegment;
                    }
                    else if (segment is PolyLineSegment polyLineSegment)
                    {
                        bool shouldSmoothJoin = false;

                        foreach (Point currentPoint in polyLineSegment.Points)
                        {
                            Vector currentVector = currentPoint - previousPoint;

                            if (IsBacktracking(previousVector, currentVector, hasPreviousVector))
                            {
                                hasBacktracking = true;
                                shouldSmoothJoin = true;
                            }

                            hasPreviousVector = currentVector.LengthSquared > 1e-12;
                            previousVector = currentVector;
                            previousPoint = currentPoint;
                        }

                        if (shouldSmoothJoin)
                        {
                            polyLineSegment.IsSmoothJoin = true;
                            if (previousLineSegment != null)
                            {
                                previousLineSegment.IsSmoothJoin = true;
                            }
                        }

                        previousLineSegment = null;
                    }
                    else
                    {
                        Point currentPoint = GetSegmentEndPoint(segment, previousPoint);

                        Vector currentVector = currentPoint - previousPoint;
                        hasPreviousVector = currentVector.LengthSquared > 1e-12;
                        previousVector = currentVector;
                        previousPoint = currentPoint;
                        previousLineSegment = null;
                    }
                }

            }

            return hasBacktracking;
        }

        private static bool IsBacktracking(Vector previousVector, Vector currentVector, bool hasPreviousVector)
        {
            const double epsilon = 1e-9;

            if (!hasPreviousVector || previousVector.LengthSquared <= epsilon || currentVector.LengthSquared <= epsilon)
            {
                return false;
            }

            double cross = previousVector.X * currentVector.Y - previousVector.Y * currentVector.X;
            if (Math.Abs(cross) > epsilon)
            {
                return false;
            }

            double dot = previousVector.X * currentVector.X + previousVector.Y * currentVector.Y;
            return dot < 0;
        }

        private static Point GetSegmentEndPoint(PathSegment segment, Point currentPoint)
        {
            if (segment is LineSegment line)
            {
                return line.Point;
            }
            if (segment is BezierSegment bezier)
            {
                return bezier.Point3;
            }
            if (segment is QuadraticBezierSegment quadraticBezier)
            {
                return quadraticBezier.Point2;
            }
            if (segment is ArcSegment arc)
            {
                return arc.Point;
            }
            if (segment is PolyLineSegment polyLine && polyLine.Points.Count > 0)
            {
                return polyLine.Points[polyLine.Points.Count - 1];
            }
            if (segment is PolyBezierSegment polyBezier && polyBezier.Points.Count > 0)
            {
                return polyBezier.Points[polyBezier.Points.Count - 1];
            }
            if (segment is PolyQuadraticBezierSegment polyQuadraticBezier && polyQuadraticBezier.Points.Count > 0)
            {
                return polyQuadraticBezier.Points[polyQuadraticBezier.Points.Count - 1];
            }

            return currentPoint;
        }

        private static bool IsEffectivelyLinearArc(double rx, double ry, bool isLargeArc, Point startPoint, Point endPoint)
        {
            const double lineDeviationTolerance = 0.01;

            if (isLargeArc)
            {
                return false;
            }

            rx = Math.Abs(rx);
            ry = Math.Abs(ry);
            double maxRadius = Math.Max(rx, ry);
            double minRadius = Math.Min(rx, ry);
            if (minRadius <= 0 || double.IsInfinity(maxRadius) || double.IsNaN(maxRadius))
            {
                return false;
            }

            double dx = endPoint.X - startPoint.X;
            double dy = endPoint.Y - startPoint.Y;
            double halfChord = Math.Sqrt(dx * dx + dy * dy) / 2;
            double minimumCurvatureRadius = minRadius * (minRadius / maxRadius);
            if (halfChord <= 0 || halfChord >= minimumCurvatureRadius || minimumCurvatureRadius <= 0)
            {
                return false;
            }

            double maximumDeviation = halfChord * halfChord / (2 * minimumCurvatureRadius);
            return maximumDeviation <= lineDeviationTolerance;
        }

        public Geometry CreateGeometry(SvgPathElement element)
        {
            PathGeometry geometry = new PathGeometry();

            var comparer = StringComparison.OrdinalIgnoreCase;
            string fillRule = element.GetPropertyValue("fill-rule");
            string clipRule = element.GetAttribute("clip-rule");
            if (!string.IsNullOrWhiteSpace(clipRule) && string.Equals(clipRule, "evenodd", comparer) 
                || string.Equals(clipRule, CssConstants.ValNonzero, comparer))
            {
                fillRule = clipRule;
            }
            if (string.Equals(fillRule, "evenodd", comparer))
                geometry.FillRule = FillRule.EvenOdd;
            else if (string.Equals(fillRule, CssConstants.ValNonzero, comparer))
                geometry.FillRule = FillRule.Nonzero;

            SvgPointF initPoint = new SvgPointF(0, 0);
            SvgPointF lastPoint = new SvgPointF(0, 0);
            SvgPointF ptXY = new SvgPointF(0, 0);

            SvgPathSeg segment            = null;
            SvgPathSegMoveto pathMoveTo   = null;
            SvgPathSegLineto pathLineTo   = null;
            SvgPathSegCurveto pathCurveTo = null;
            SvgPathSegArc pathArc         = null;

            SvgPathSegList segments = element.PathSegList;
            int numSegs = segments.NumberOfItems;
            if (numSegs == 0)
            {
                return geometry;
            }

            PathFigure pathFigure = null;

            for (int i = 0; i < numSegs; i++)
            {
                segment = segments.GetItem(i);

                switch (segment.PathType)
                {
                    case SvgPathType.MoveTo: //if (DynamicCast.Cast(segment, out pathMoveTo))
                        pathMoveTo = (SvgPathSegMoveto)segment;
                        if (pathFigure != null)
                        {
                            pathFigure.IsClosed = false;
                            pathFigure.IsFilled = true;
                            geometry.Figures.Add(pathFigure);
                            pathFigure = null;
                        }

                        lastPoint = initPoint = pathMoveTo.AbsXY;

                        pathFigure = new PathFigure();
                        pathFigure.StartPoint = new Point(initPoint.ValueX, initPoint.ValueY);
                        break;

                    case SvgPathType.LineTo: //else if (DynamicCast.Cast(segment, out pathLineTo))
                        pathLineTo = (SvgPathSegLineto)segment;
                        ptXY = pathLineTo.AbsXY;

                        // Skip line segments that are degenerate or near-degenerate
                        double dx = ptXY.ValueX - lastPoint.ValueX;
                        double dy = ptXY.ValueY - lastPoint.ValueY;

                        // Only add non-trivial line segments
                        if (Math.Abs(dx) > 0.001 || Math.Abs(dy) > 0.001)
                        {
                            pathFigure.Segments.Add(new LineSegment(new Point(ptXY.ValueX, ptXY.ValueY), true));
                        }

                        lastPoint = ptXY;
                        break;

                    case SvgPathType.CurveTo: //else if (DynamicCast.Cast(segment, out pathCurveTo))
                        pathCurveTo = (SvgPathSegCurveto)segment;

                        SvgPointF xy = pathCurveTo.AbsXY;
                        SvgPointF x1y1 = pathCurveTo.CubicX1Y1;
                        SvgPointF x2y2 = pathCurveTo.CubicX2Y2;

                        // Skip degenerate Bezier curves (curves to nearly the same point as current)
                        double bezDx = xy.ValueX - lastPoint.ValueX;
                        double bezDy = xy.ValueY - lastPoint.ValueY;
                        if (Math.Abs(bezDx) > 0.001 || Math.Abs(bezDy) > 0.001)
                        {
                            pathFigure.Segments.Add(new BezierSegment(new Point(x1y1.ValueX, x1y1.ValueY),
                                new Point(x2y2.ValueX, x2y2.ValueY), new Point(xy.ValueX, xy.ValueY), true));
                        }

                        lastPoint = xy;
                        break;

                    case SvgPathType.ArcTo: //else if (DynamicCast.Cast(segment, out pathArc))
                        pathArc = (SvgPathSegArc)segment;
                        ptXY = pathArc.AbsXY;

                        // Check for degenerate arc (endpoints are identical or nearly identical)
                        double arcDx = ptXY.ValueX - lastPoint.ValueX;
                        double arcDy = ptXY.ValueY - lastPoint.ValueY;

                        if (Math.Abs(arcDx) < 0.001 && Math.Abs(arcDy) < 0.001)
                        {
                            // If the endpoints are too close, omit the segment entirely.
                        }
                        else if (pathArc.R1.Equals(0) || pathArc.R2.Equals(0))
                        {
                            // Ensure radii are valid
                            pathFigure.Segments.Add(new LineSegment(new Point(ptXY.ValueX, ptXY.ValueY), true));
                        }
                        else if (IsEffectivelyLinearArc(pathArc.R1, pathArc.R2, pathArc.LargeArcFlag,
                            new Point(lastPoint.ValueX, lastPoint.ValueY), new Point(ptXY.ValueX, ptXY.ValueY)))
                        {
                            pathFigure.Segments.Add(new LineSegment(new Point(ptXY.ValueX, ptXY.ValueY), true));
                        }
                        else
                        {
                            CalculatedArcValues calcValues = pathArc.GetCalculatedArcValues();

                            pathFigure.Segments.Add(new ArcSegment(new Point(ptXY.ValueX, ptXY.ValueY),
                                new Size(pathArc.R1, pathArc.R2), pathArc.Angle, pathArc.LargeArcFlag,
                                pathArc.SweepFlag ? SweepDirection.Clockwise : SweepDirection.Counterclockwise,
                                true));
                        }

                        lastPoint = ptXY;
                        break;

                    case SvgPathType.Close://else if (segment is SvgPathSegClosePath)
                        if (pathFigure != null)
                        {
                            pathFigure.IsClosed = true;
                            pathFigure.IsFilled = true;
                            geometry.Figures.Add(pathFigure);
                            pathFigure = null;
                        }

                        lastPoint = initPoint;
                        break;
                }
            }

            if (pathFigure != null)
            {
                pathFigure.IsClosed = false;
                pathFigure.IsFilled = true;
                geometry.Figures.Add(pathFigure);
            }

            return geometry;
        }

        #endregion

        #region SvgCircleElement Geometry

        public Geometry CreateGeometry(SvgCircleElement element)
        {
            double _cx = Math.Round(element.Cx.AnimVal.Value, 4);
            double _cy = Math.Round(element.Cy.AnimVal.Value, 4);
            double _r  = Math.Round(element.R.AnimVal.Value,  4);

            if (_r <= 0)
            {
                return null;
            }

            EllipseGeometry geometry = new EllipseGeometry(new Point(_cx, _cy), _r, _r);

            return geometry;
        }

        #endregion

        #region SvgPolylineElement Geometry

        public Geometry CreateGeometry(SvgPolylineElement element)
        {
            ISvgPointList list = element.AnimatedPoints;
            ulong nElems = list.NumberOfItems;
            if (nElems == 0)
            {
                return null;
            }

            PointCollection points = new PointCollection((int)nElems);

            for (uint i = 0; i < nElems; i++)
            {
                ISvgPoint point = list.GetItem(i);
                points.Add(new Point(Math.Round(point.X, 4), Math.Round(point.Y, 4)));
            }
            PolyLineSegment polyline = new PolyLineSegment();
            polyline.Points = points;

            PathFigure polylineFigure = new PathFigure();
            polylineFigure.StartPoint = points[0];
            polylineFigure.IsClosed = false;
            polylineFigure.IsFilled = true;

            polylineFigure.Segments.Add(polyline);

            PathGeometry geometry = new PathGeometry();

            string fillRule = element.GetPropertyValue("fill-rule");
            string clipRule = element.GetAttribute("clip-rule");
            if (!string.IsNullOrWhiteSpace(clipRule) &&
                string.Equals(clipRule, "evenodd") || string.Equals(clipRule, CssConstants.ValNonzero))
            {
                fillRule = clipRule;
            }
            if (fillRule == "evenodd")
                geometry.FillRule = FillRule.EvenOdd;
            else if (fillRule == CssConstants.ValNonzero)
                geometry.FillRule = FillRule.Nonzero;

            geometry.Figures.Add(polylineFigure);

            return geometry;
        }

        #endregion

        #region SvgPolygonElement Geometry

        public Geometry CreateGeometry(SvgPolygonElement element)
        {
            ISvgPointList list = element.AnimatedPoints;
            ulong nElems = list.NumberOfItems;
            if (nElems < 3)
            {
                return null;
            }

            PointCollection points = new PointCollection((int)nElems);

            for (uint i = 0; i < nElems; i++)
            {
                ISvgPoint point = list.GetItem(i);
                points.Add(new Point(Math.Round(point.X, 4), Math.Round(point.Y, 4)));
            }

            PolyLineSegment polyline = new PolyLineSegment();
            polyline.Points = points;

            PathFigure polylineFigure = new PathFigure();
            polylineFigure.StartPoint = points[0];
            polylineFigure.IsClosed = true;
            polylineFigure.IsFilled = true;

            polylineFigure.Segments.Add(polyline);

            PathGeometry geometry = new PathGeometry();

            string fillRule = element.GetPropertyValue("fill-rule");
            string clipRule = element.GetAttribute("clip-rule");
            if (!string.IsNullOrWhiteSpace(clipRule) &&
                string.Equals(clipRule, "evenodd") || string.Equals(clipRule, CssConstants.ValNonzero))
            {
                fillRule = clipRule;
            }
            if (fillRule == "evenodd")
                geometry.FillRule = FillRule.EvenOdd;
            else if (fillRule == CssConstants.ValNonzero)
                geometry.FillRule = FillRule.Nonzero;

            geometry.Figures.Add(polylineFigure);

            return geometry;
        }

        #endregion

        #endregion

        #region IDisposable Members

        // This code added to correctly implement the disposable pattern.

        #region Helpers


        #endregion

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            _isDisposed = true;
        }

        #endregion
    }
}
