using System;
using System.Xml;
using System.Windows;
using System.Windows.Media;
using System.Diagnostics;

using SharpVectors.Dom;
using SharpVectors.Dom.Css;
using SharpVectors.Dom.Svg;
using SharpVectors.Renderers.Utils;

using static SharpVectors.Dom.CssConstants;

namespace SharpVectors.Renderers.Wpf
{
    public sealed class WpfSvgPaint : SvgPaint
    {
        #region Private Fields

        private static readonly StringComparison Comparer = StringComparison.OrdinalIgnoreCase;

        private string _propertyName;
        private WpfFill _paintFill;
        private SvgStyleableElement _element;
        private WpfDrawingContext _context;

        #endregion

        #region Constructors and Destructor

        public WpfSvgPaint(WpfDrawingContext context, SvgStyleableElement elm, string propName)
            : base(ResolveCssVariables(elm.GetComputedStyle(string.Empty).GetPropertyValue(propName)))
        {
            _propertyName = propName;
            _element = elm;
            _context = context;
        }

        private WpfSvgPaint(string str)
            : base(str)
        {
        }

        /// <summary>
        /// <summary>
        /// Resolves or strips unresolved CSS variable references to prevent rendering errors.
        /// </summary>
        /// <remarks>
        /// <para><b>Specification:</b> CSS Cascading Variables Module Level 1 (css-variables-1)</para>
        /// <para><b>Purpose:</b></para>
        /// CSS custom properties (variables) using the var() function may be unresolved at render time
        /// if the variable is not defined in any active style sheet. This method safely handles unresolved
        /// variables by extracting fallback values (if present) or returning an empty string to allow
        /// default values to be used instead of causing parse errors.
        /// <para><b>Supported Patterns:</b></para>
        /// <list type="bullet">
        ///   <item><description><b>Simple unresolved:</b> "var(--my-color)" → returns empty string (triggers default)</description></item>
        ///   <item><description><b>With fallback:</b> "var(--my-color, #FF0000)" → extracts and returns "#FF0000"</description></item>
        ///   <item><description><b>Nested fallback:</b> "var(--missing, var(--also-missing, #000))" → resolves recursively to "#000"</description></item>
        ///   <item><description><b>Fallback chain:</b> "var(--a, var(--b, var(--c, #000)))" → recursively resolves through chain depth limit (10)</description></item>
        ///   <item><description><b>Complex fallbacks:</b> "var(--x, rgb(255, 0, 0))" or "var(--x, calc(100% - 20px))" → properly handles nested parens</description></item>
        ///   <item><description><b>Multiple vars:</b> "var(--a) var(--b, #111)" → each processed independently</description></item>
        ///   <item><description><b>Whitespace normalization:</b> "var( --name , fallback )" → automatically trimmed</description></item>
        ///   <item><description><b>Null/Empty input:</b> Returns the input unchanged</description></item>
        ///   <item><description><b>Non-variable strings:</b> Returns unchanged (e.g., "red", "300", "#000")</description></item>
        /// </list>
        /// <para><b>Advanced Features:</b></para>
        /// <list type="bullet">
        ///   <item><description><b>Cycle Detection:</b> Prevents infinite recursion when fallback chains reference variables already visited</description></item>
        ///   <item><description><b>Depth Limiting:</b> Max recursion depth of 10 prevents stack overflow from pathological nesting</description></item>
        ///   <item><description><b>Nested Parentheses:</b> Correctly parses fallbacks containing function calls like rgb(), calc(), etc.</description></item>
        /// </list>
        /// <para><b>Debug Output:</b></para>
        /// Logs diagnostic messages for each resolution step, enabling troubleshooting
        /// without performance overhead in Release builds. Delegates to CssVariableResolver for detailed parsing.
        /// </remarks>
        /// <param name="value">A CSS property value that may contain var() function syntax.</param>
        /// <returns>A resolved property value, fallback value, or empty string if all variables are unresolved.</returns>
        private static string ResolveCssVariables(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }
            if (value.IndexOf("var(", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return value.Trim();
            }

            // Delegate to the enhanced CSS variable resolver with cycle detection and fallback chains
            string resolved = CssVariableResolver.ResolveVariables(value);

            // Log the resolution for diagnostics
            if (resolved != value)
            {
                if (string.IsNullOrEmpty(resolved))
                {
                    Debug.WriteLine($"[SVG Paint] CSS variable not resolved: '{value}' - using default value");
                }
                else
                {
                    Debug.WriteLine($"[SVG Paint] CSS variable resolved: '{value}' → '{resolved}'");
                }
            }

            return resolved;
        }

        #endregion

        #region Public Properties

        public WpfFill PaintServer
        {
            get {
                return _paintFill;
            }
        }

        public bool IsUserSpace
        {
            get {
                if (_paintFill != null)
                {
                    return _paintFill.IsUserSpace;
                }
                return false;
            }
        }

        public WpfFillType FillType
        {
            get {
                if (_paintFill != null)
                {
                    return _paintFill.FillType;
                }
                return WpfFillType.None;
            }
        }

        public bool IsFillTransformable
        {
            get {
                if (_paintFill != null)
                {
                    if (_paintFill.FillType == WpfFillType.Gradient)
                    {
                        if (!_paintFill.IsUserSpace)
                        {
                            return false;
                        }
                    }
                    if (_paintFill.FillType == WpfFillType.Pattern)
                    {
                        if (!_paintFill.IsUserSpace)
                        {
                            return false;
                        }
                    }
                }
                return true;
            }
        }

        public WpfSvgPaint WpfFallback
        {
            get {
                if (this.Fallback != null)
                {
                    WpfSvgPaint fallbackPaint = new WpfSvgPaint(this.Fallback.CssText);
                    fallbackPaint._propertyName = this._propertyName;
                    fallbackPaint._element = this._element;
                    fallbackPaint._context = this._context;

                    return fallbackPaint;
                }

                return null;
            }
        }

        #endregion

        #region Public Methods

        public Brush GetBrush()
        {
            var brush = GetBrush(null, PropFill, true);
            if (brush != null)
            {
                _context.AddResources(brush);
            }
            return brush;
        }

        public Brush GetBrush(bool setOpacity)
        {
            var brush = GetBrush(null, PropFill, setOpacity);
            if (brush != null)
            {
                _context.AddResources(brush);
            }
            return brush;
        }

        public Brush GetBrush(Geometry geometry)
        {
            var brush = GetBrush(geometry, PropFill, true);
            if (brush != null)
            {
                _context.AddResources(brush);
            }
            return brush;
        }

        public Brush GetBrush(Geometry geometry, bool setOpacity)
        {
            var brush = GetBrush(geometry, PropFill, setOpacity);
            if (brush != null)
            {
                _context.AddResources(brush);
            }
            return brush;
        }

        public Pen GetPen(bool setOpacity = true)
        {
            var pen = this.GetPen(null, setOpacity);
            if (pen != null)
            {
                _context.AddResources(pen);
            }
            return pen;
        }

        public Pen GetPen(Geometry geometry, bool setOpacity = true)
        {
            SvgPaintType paintType = this.PaintType;
            if (paintType == SvgPaintType.None)
            {
                return null;
            }

            double strokeWidth = GetStrokeWidth();
            if (strokeWidth.Equals(0.0d))
                return null;

            WpfSvgPaintContext paintContext = null;

            WpfSvgPaint stroke;
            if (paintType == SvgPaintType.CurrentColor)
            {
                stroke = new WpfSvgPaint(_context, _element, PropColor);
            }
            else if (paintType == SvgPaintType.ContextFill)
            {
                paintContext = GetFillContext();
                if (paintContext != null)
                {
                    stroke = paintContext.Fill;
                }
                else
                {
                    stroke = this;
                }
            }
            else if (paintType == SvgPaintType.ContextStroke)
            {
                paintContext = GetStrokeContext();
                if (paintContext != null)
                {
                    stroke = paintContext.Stroke;
                }
                else
                {
                    stroke = this;
                }
            }
            else
            {
                stroke = this;
            }

            Brush brush = stroke.GetBrush(geometry, PropStroke, setOpacity);
            if (brush == null)
            {
                WpfSvgPaint fallbackPaint = stroke.WpfFallback;
                if (fallbackPaint != null)
                {
                    brush = fallbackPaint.GetBrush(geometry, PropStroke, setOpacity);
                }
            }
            Pen pen = new Pen(brush, strokeWidth);

            if (_element.HasAttribute(PropStrokeOpacity))
            {
                double opacityValue = -1;

                string opacity = _element.GetAttribute(PropStrokeOpacity);
                if (!string.IsNullOrWhiteSpace(opacity))
                {
                    opacityValue = SvgNumber.ParseNumber(opacity);
                    opacityValue = Math.Min(opacityValue, 1);
                    opacityValue = Math.Max(opacityValue, 0);
                    if (opacityValue >= 0 && opacityValue < 1)
                    {
                        brush.Opacity = opacityValue;
                    }
                }
            }

            var lineCap = this.GetLineCap();
            pen.StartLineCap = pen.EndLineCap = lineCap;
            pen.LineJoin = GetLineJoin();
            double miterLimit = GetMiterLimit(strokeWidth);
            if (miterLimit > 0)
            {
                pen.MiterLimit = miterLimit;
            }

            //pen.MiterLimit = 1.0f;

            DoubleCollection dashArray = GetDashArray(strokeWidth);
            if (dashArray != null && dashArray.Count != 0)
            {
                bool isValidDashes = true;
                int nonZeroCount = 0;

                // Specs: If all of the values in the list are zero, then the stroke is
                // rendered as a solid line without any dashing.
                // If any value in the list is negative, the dash-array value is invalid.
                for (int i = 0; i < dashArray.Count; i++)
                {
                    if (dashArray[i] < 0.0d)
                    {
                        isValidDashes = false;
                        break;
                    }
                    if (dashArray[i].Equals(0.0d) == false)
                    {
                        nonZeroCount++;
                    }
                }
                isValidDashes = isValidDashes && nonZeroCount != 0;

                if (isValidDashes)
                {
                    DashStyle dashStyle = new DashStyle(dashArray, GetDashOffset(strokeWidth));

                    pen.DashStyle = dashStyle;
                    // This is the one that works well for the XAML, the default is not Flat as
                    // stated in the documentations...
                    //pen.DashCap = PenLineCap.Flat;
                    pen.DashCap = lineCap;
                }
            }
            if (pen != null)
            {
                _context.AddResources(pen);
            }
            return pen;
        }

        public WpfSvgPaint GetScopeStroke()
        {
            WpfSvgPaintContext paintContext = this.GetStrokeContext();
            if (paintContext != null)
            {
                return paintContext.Stroke;
            }
            return null;
        }

        internal static bool Equals(double number1, double number2)
        {
            return number1.Equals(number2);
        }

        internal static bool Equals(GradientStop stop1, GradientStop stop2)
        {
            if (stop1 == null && stop2 == null)
            {
                return true;
            }
            if (stop1 == null || stop2 == null)
            {
                return false;
            }
            return Color.Equals(stop1.Color, stop2.Color) && stop1.Offset.Equals(stop2.Offset);
        }

        internal static bool Equals(Transform transform1, Transform transform2)
        {
            if (transform1 == null && transform2 == null)
            {
                return true;
            }
            if (transform1 == null || transform2 == null)
            {
                return false;
            }
            return Matrix.Equals(transform1.Value, transform2.Value);
        }

        public static bool IsEqual(Brush brush1, Brush brush2)
        {
            if (brush1.GetType() != brush2.GetType())
                return false;

            if (brush1 is SolidColorBrush)
            {
                var wpfBrush1 = (SolidColorBrush)brush1;
                var wpfBrush2 = (SolidColorBrush)brush2;

                return Color.Equals(wpfBrush1.Color, wpfBrush2.Color)
                    && Equals(wpfBrush1.Opacity, wpfBrush2.Opacity)
                    && Equals(wpfBrush1.Transform, wpfBrush2.Transform);
            }
            if (brush1 is LinearGradientBrush)
            {
                var wpfBrush1 = (LinearGradientBrush)brush1;
                var wpfBrush2 = (LinearGradientBrush)brush2;

                if (wpfBrush1.ColorInterpolationMode != wpfBrush2.ColorInterpolationMode
                    || wpfBrush1.EndPoint != wpfBrush2.EndPoint
                    || wpfBrush1.MappingMode != wpfBrush2.MappingMode
                    || !wpfBrush1.Opacity.Equals(wpfBrush2.Opacity)
                    || wpfBrush1.StartPoint != wpfBrush2.StartPoint
                    || wpfBrush1.SpreadMethod != wpfBrush2.SpreadMethod
                    || !Equals(wpfBrush1.Transform, wpfBrush2.Transform)
                    || wpfBrush1.GradientStops.Count != wpfBrush2.GradientStops.Count)
                {
                    return false;
                }

                for (int i = 0; i < wpfBrush1.GradientStops.Count; i++)
                {
                    if (!Equals(wpfBrush1.GradientStops[i], wpfBrush2.GradientStops[i]))
                    {
                        return false;
                    }
                }

                return true;
            }
            if (brush1 is RadialGradientBrush)
            {
                var wpfBrush1 = (RadialGradientBrush)brush1;
                var wpfBrush2 = (RadialGradientBrush)brush2;

                if (wpfBrush1.ColorInterpolationMode != wpfBrush2.ColorInterpolationMode
                    || wpfBrush1.GradientOrigin != wpfBrush2.GradientOrigin
                    || wpfBrush1.MappingMode != wpfBrush2.MappingMode
                    || !wpfBrush1.Opacity.Equals(wpfBrush2.Opacity)
                    || !wpfBrush1.RadiusX.Equals(wpfBrush2.RadiusX)
                    || !wpfBrush1.RadiusY.Equals(wpfBrush2.RadiusY)
                    || wpfBrush1.SpreadMethod != wpfBrush2.SpreadMethod
                    || !Equals(wpfBrush1.Transform, wpfBrush2.Transform)
                    || wpfBrush1.GradientStops.Count != wpfBrush2.GradientStops.Count)
                {
                    return false;
                }

                for (int i = 0; i < wpfBrush1.GradientStops.Count; i++)
                {
                    if (!Equals(wpfBrush1.GradientStops[i], wpfBrush2.GradientStops[i]))
                    {
                        return false;
                    }
                }

                return true;
            }
            if (brush1 is ImageBrush)
            {
                var wpfBrush1 = (ImageBrush)brush1;
                var wpfBrush2 = (ImageBrush)brush2;

                if (wpfBrush1.AlignmentX != wpfBrush2.AlignmentX
                    || wpfBrush1.AlignmentY != wpfBrush2.AlignmentY
                    || !wpfBrush1.Opacity.Equals(wpfBrush2.Opacity)
                    || wpfBrush1.Stretch != wpfBrush2.Stretch
                    || wpfBrush1.TileMode != wpfBrush2.TileMode
                    || wpfBrush1.Viewbox != wpfBrush2.Viewbox
                    || wpfBrush1.ViewboxUnits != wpfBrush2.ViewboxUnits
                    || wpfBrush1.Viewport != wpfBrush2.Viewport
                    || wpfBrush1.ViewportUnits != wpfBrush2.ViewportUnits
                    || !Equals(wpfBrush1.Transform, wpfBrush2.Transform)
                    || wpfBrush1.ImageSource != wpfBrush2.ImageSource)
                {
                    return false;
                }
                return true;
            }
            return false;
        }

        #endregion

        #region Private Methods

        private WpfSvgPaintContext GetFillContext()
        {
            WpfSvgPaintContext paintContext = null;
            if (_element != null && _context != null)
            {
                SvgElement element = _element;
                paintContext = _context.GetPaintContext(element.UniqueId);
                while (element != null && (paintContext != null && paintContext.Fill == null))
                {
                    element = element.ParentNode as SvgElement;
                    paintContext = null;
                    if (element != null)
                    {
                        paintContext = _context.GetPaintContext(element.UniqueId);

                        if (paintContext != null && paintContext.HasTarget)
                        {
                            if (paintContext.Fill == null)
                            {
                                paintContext = _context.GetPaintContext(paintContext.TargetId);
                            }
                        }
                    }
                }
            }
            return paintContext;
        }

        private WpfSvgPaintContext GetStrokeContext()
        {
            WpfSvgPaintContext paintContext = null;
            if (_element != null && _context != null)
            {
                SvgElement element = _element;
                paintContext = _context.GetPaintContext(element.UniqueId);
                while (element != null && (paintContext != null && paintContext.Stroke == null))
                {
                    element = element.ParentNode as SvgElement;
                    paintContext = null;
                    if (element != null)
                    {
                        paintContext = _context.GetPaintContext(element.UniqueId);

                        if (paintContext != null && paintContext.HasTarget)
                        {
                            if (paintContext.Stroke == null)
                            {
                                paintContext = _context.GetPaintContext(paintContext.TargetId);
                            }
                        }
                    }
                }
            }
            return paintContext;
        }

        private double GetOpacity(string fillOrStroke)
        {
            double opacityValue = 1;

            string opacity = _element.GetPropertyValue(fillOrStroke + "-opacity");
            if (!string.IsNullOrWhiteSpace(opacity))
            {
                opacityValue *= SvgNumber.ParseNumber(opacity);
            }

            opacity = _element.GetPropertyValue("opacity");
            if (!string.IsNullOrWhiteSpace(opacity))
            {
                opacityValue *= SvgNumber.ParseNumber(opacity);
            }

            opacityValue = Math.Min(opacityValue, 1);
            opacityValue = Math.Max(opacityValue, 0);

            return opacityValue;
        }

        private PenLineCap GetLineCap()
        {
            switch (_element.GetPropertyValue("stroke-linecap").Trim())
            {
                case ValRound:
                    return PenLineCap.Round;
                case ValSquare:
                    return PenLineCap.Square;
                case ValButt:
                    return PenLineCap.Flat;
                case ValTriangle:
                    return PenLineCap.Triangle;
                default:
                    return PenLineCap.Flat;
            }
        }

        private PenLineJoin GetLineJoin()
        {
            switch (_element.GetPropertyValue("stroke-linejoin").Trim())
            {
                case ValRound:
                    return PenLineJoin.Round;
                case ValBevel:
                    return PenLineJoin.Bevel;
                default:
                    return PenLineJoin.Miter;
            }
        }

        private double GetStrokeWidth()
        {
            string strokeWidth = _element.GetPropertyValue("stroke-width");

            // Handle CSS variables: if strokeWidth contains unresolved CSS variables (e.g., "var(--stroke-width, 0.65)"),
            // we cannot parse it. Return a default value instead.
            // This prevents crashes when CSS variables are not properly resolved by the CSS engine.
            if (ContainsCssVariable(strokeWidth))
            {
                return 1.0; // Default stroke width
            }

            if (strokeWidth.Length == 0)
                strokeWidth = "1px";

            try
            {
                SvgLength strokeWidthLength = new SvgLength(_element, "stroke-width",
                    SvgLengthDirection.Viewport, strokeWidth);

                return strokeWidthLength.Value;
            }
            catch
            {
                // If parsing fails for any reason, return default
                return 1.0;
            }
        }

        private double GetMiterLimit(double strokeWidth)
        {
            // Use this to prevent the default value of "4" being used...
            string miterLimitAttr = _element.GetAttribute("stroke-miterlimit");
            if (string.IsNullOrWhiteSpace(miterLimitAttr))
            {
                string strokeLinecap = _element.GetAttribute("stroke-linecap");
                if (string.Equals(strokeLinecap, "round", Comparer))
                {
                    return 1.0d;
                }
                return -1.0d;
            }

            string miterLimitStr = _element.GetPropertyValue("stroke-miterlimit");
            if (string.IsNullOrWhiteSpace(miterLimitStr) || (float)strokeWidth <= 0)
            {
                return -1.0d;
            }

            double miterLimit = SvgNumber.ParseNumber(miterLimitStr);
            //if (miterLimit < 1)
            //{
            //    throw new SvgException(SvgExceptionType.SvgInvalidValueErr,
            //        "stroke-miterlimit can not be less then 1");
            //}

            if (miterLimit < 1.0d)
            {
                return -1.0d;
            }

            double ratioLimit = miterLimit / strokeWidth;
            if (ratioLimit >= 1.8d)
            {
                return miterLimit;
            }

            return 1.0d;
        }

        private DoubleCollection GetDashArray(double strokeWidth)
        {
            string dashArrayText = _element.GetPropertyValue("stroke-dasharray");
            if (string.IsNullOrWhiteSpace(dashArrayText))
            {
                return null;
            }

            if (dashArrayText.Equals(ValNone, Comparer)
                || dashArrayText.Equals("null", Comparer))
            {
                // NOTE: Rule changed in Second Edition of Test Suite 1.1
                //string dashArrayAttr = _element.GetAttribute("stroke-dasharray");
                //if (string.IsNullOrWhiteSpace(dashArrayAttr) ||
                //    dashArrayAttr.Equals(ValNone, Comparer)
                //    || dashArrayAttr.Equals("null", Comparer))
                //{
                //    return null;
                //}
                //dashArrayText = dashArrayAttr;

                return null;
            }

            // Handle CSS variables: if the dashArrayText contains unresolved CSS variables (e.g., "var(--dash-pattern)"),
            // we cannot parse it as a number list. Return null as a safe fallback.
            // This prevents crashes when CSS variables are not properly resolved by the CSS engine.
            if (dashArrayText.StartsWith("var(", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            try
            {
                SvgNumberList list = new SvgNumberList(dashArrayText);

                uint len = list.NumberOfItems;
                DoubleCollection dashArray = new DoubleCollection((int)len);

                for (uint i = 0; i < len; i++)
                {
                    //divide by strokeWidth to take care of the difference between Svg and WPF
                    dashArray.Add(list.GetItem(i).Value / strokeWidth);
                }

                if ((len % 2) == 1)
                {
                    // SVG: if the list has an odd number of values, duplicate it once.
                    int originalCount = dashArray.Count;
                    for (int i = 0; i < originalCount; i++)
                    {
                        dashArray.Add(dashArray[i]);
                    }
                }

                return dashArray;
            }
            catch (Exception ex)
            {
                // If parsing fails for any reason (malformed values, etc.), return null as fallback
                // This prevents crashes and allows the SVG to render without the dash pattern
                System.Diagnostics.Debug.WriteLine($"Failed to parse stroke-dasharray value '{dashArrayText}': {ex.Message}");
                return null;
            }
        }

        private bool ContainsCssVariable(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }
            // Check if the value contains a CSS variable function
            return value.IndexOf("var(", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private double GetDashOffset(double strokeWidth)
        {
            string dashOffset = _element.GetPropertyValue("stroke-dashoffset");
            if (dashOffset.Length > 0)
            {
                // Handle CSS variables: if dashOffset contains unresolved CSS variables, skip it
                if (ContainsCssVariable(dashOffset))
                {
                    return 0;
                }

                try
                {
                    //divide by strokeWidth to take care of the difference between Svg and WPF DashStyle units
                    SvgLength dashOffsetLength = new SvgLength(_element, "stroke-dashoffset",
                        SvgLengthDirection.Viewport, dashOffset);
                    if (strokeWidth <= 0)
                    {
                        return 0;
                    }
                    return dashOffsetLength.Value / strokeWidth;
                }
                catch
                {
                    return 0;
                }
            }

            return 0;
        }

        private WpfFill GetPaintFill(string uri)
        {
            string absoluteUri = _element.ResolveUri(uri);
            if (absoluteUri.StartsWith("#", Comparer))
            {
                var elementId = absoluteUri.Substring(1);
                if (_context.ContainsUrl(elementId))
                {
                    return null;
                }
            }

            if (_element.Imported && _element.ImportDocument != null && _element.ImportNode != null)
            {
                // We need to determine whether the provided URI refers to element in the
                // original document or in the current document...
                SvgStyleableElement styleElm = _element.ImportNode as SvgStyleableElement;
                if (styleElm != null)
                {
                    var cssDeclaration = styleElm.GetComputedStyle(string.Empty);

                    string propertyValue = cssDeclaration.GetPropertyValue(_propertyName);

                    if (!string.IsNullOrWhiteSpace(propertyValue))
                    {
                        WpfSvgPaint importFill = new WpfSvgPaint(_context, styleElm, _propertyName);
                        if (string.Equals(uri, importFill.Uri, Comparer))
                        {
                            WpfFill fill = WpfFill.CreateFill(_element.ImportDocument, absoluteUri);
                            if (fill != null)
                            {
                                return fill;
                            }
                        }
                    }
                }
            }

            return WpfFill.CreateFill(_element.OwnerDocument, absoluteUri);
        }

        private WpfSvgPaint GetDeferredFill()
        {
            var nodeList = _element.OwnerDocument.SelectNodes("//*[@fill='currentColor']");
            if (nodeList == null || nodeList.Count == 0)
            {
                return null;
            }
            // Try a shortcut...
            SvgStyleableElement svgElement = _element.ParentNode as SvgStyleableElement;
            if (svgElement != null && svgElement.HasAttribute(PropFill)
                && string.Equals(ValCurrentcolor, svgElement.GetAttribute(PropFill), Comparer))
            {
                string color = svgElement.GetAttribute(PropColor);
                if (!string.IsNullOrWhiteSpace(color))
                {
                    return new WpfSvgPaint(_context, svgElement, PropColor);
                }
            }

            foreach (XmlNode nodeItem in nodeList)
            {
                svgElement = nodeItem as SvgStyleableElement;
                if (svgElement == null)
                {
                    continue;
                }

                var childNodeList = svgElement.GetElementsByTagName(_element.LocalName);
                if (childNodeList != null && childNodeList.Count != 0)
                {
                    foreach (var childNode in childNodeList)
                    {
                        if (childNode == _element)
                        {
                            string color = svgElement.GetAttribute(PropColor);
                            if (!string.IsNullOrWhiteSpace(color))
                            {
                                return new WpfSvgPaint(_context, svgElement, PropColor);
                            }
                        }
                    }
                }
            }
            return null;
        }

        private Brush GetBrush(Geometry geometry, string propPrefix, bool setOpacity)
        {
            WpfSvgPaintContext paintContext = null;

            SvgPaintType paintType = this.PaintType;

            WpfSvgPaint fill;
            if (paintType == SvgPaintType.None)
            {
                return null;
            }
            if (paintType == SvgPaintType.CurrentColor)
            {
                //TODO: Find a better way to support currentColor specified on parent element.
                var deferredFill = this.GetDeferredFill();
                if (deferredFill == null)
                {
                    fill = new WpfSvgPaint(_context, _element, PropColor);
                }
                else
                {
                    fill = deferredFill;
                }
            }
            else if (paintType == SvgPaintType.ContextFill)
            {
                paintContext = GetFillContext();
                if (paintContext != null)
                {
                    fill = paintContext.Fill;
                }
                else
                {
                    fill = this;
                }
            }
            else if (paintType == SvgPaintType.ContextStroke)
            {
                paintContext = GetStrokeContext();
                if (paintContext != null)
                {
                    fill = paintContext.Stroke;
                }
                else
                {
                    fill = this;
                }
            }
            else
            {
                fill = this;
            }

            SvgPaintType fillType = fill.PaintType;
            if (fillType == SvgPaintType.Uri || fillType == SvgPaintType.UriCurrentColor ||
                fillType == SvgPaintType.UriNone || fillType == SvgPaintType.UriRgbColor ||
                fillType == SvgPaintType.UriRgbColorIccColor)
            {
                _paintFill = GetPaintFill(fill.Uri);
                if (_paintFill != null)
                {
                    Brush brush = null;
                    if (geometry != null)
                    {
                        brush = _paintFill.GetBrush(geometry.Bounds, _context, geometry.Transform);
                    }
                    else
                    {
                        brush = _paintFill.GetBrush(Rect.Empty, _context, null);
                    }

                    if (brush != null)
                    {
                        brush.Opacity = GetOpacity(propPrefix);
                    }

                    return brush;
                }

                if (paintType == SvgPaintType.UriNone || paintType == SvgPaintType.Uri)
                {
                    return null;
                }
                if (paintType == SvgPaintType.UriCurrentColor)
                {
                    fill = new WpfSvgPaint(_context, _element, PropColor);
                }
                else
                {
                    fill = this;
                }
            }

            if (fill == null || fill.RgbColor == null)
            {
                return null;
            }

            if (fill.RgbColor.IsVarColor)
            {
                var cssVar = this.GetVarsValue(fill);
                if (cssVar != null)
                {
                    var cssVariables = _context.Settings.CssVariables;
                    if (cssVariables != null && cssVariables.ContainsKey(cssVar.VarName))
                    {
                        var cssColor = new CssColor(cssVariables[cssVar.VarName]);
                        Color? varColor = WpfConvert.ToColor(cssColor);
                        if (varColor != null)
                        {
                            var varBrush = new SolidColorBrush(varColor.Value);
                            if (setOpacity)
                            {
                                varBrush.Opacity = GetOpacity(propPrefix);
                            }
                            return varBrush;
                        }
                    }

                    var cssValue = _element.GetComputedCssValue(cssVar.VarName, string.Empty) as CssAbsPrimitiveValue;
                    if (cssValue != null)
                    {
                        Color? varColor = WpfConvert.ToColor(cssValue.GetRgbColorValue());
                        if (varColor != null)
                        {
                            var varBrush = new SolidColorBrush(varColor.Value);
                            if (setOpacity)
                            {
                                varBrush.Opacity = GetOpacity(propPrefix);
                            }
                            return varBrush;
                        }
                    }

                    var fallbackValue = cssVar.VarValue;
                    if (!string.IsNullOrWhiteSpace(fallbackValue))
                    {
                        var cssColor = new CssColor(fallbackValue);
                        Color? varColor = WpfConvert.ToColor(cssColor);
                        if (varColor != null)
                        {
                            var varBrush = new SolidColorBrush(varColor.Value);
                            if (setOpacity)
                            {
                                varBrush.Opacity = GetOpacity(propPrefix);
                            }
                            return varBrush;
                        }
                    }
                }
            }

            Color? solidColor = WpfConvert.ToColor(fill.RgbColor);
            if (solidColor == null)
            {
                return null;
            }

            SolidColorBrush solidBrush = new SolidColorBrush(solidColor.Value);
            if (setOpacity)
            {
                solidBrush.Opacity = GetOpacity(propPrefix);
            }
            return solidBrush;
        }

        private CssPrimitiveVarsValue GetVarsValue(WpfSvgPaint fill)
        {
            if (fill == null || fill.RgbColor == null)
            {
                return null;
            }
            if (!fill.RgbColor.IsVarColor)
            {
                return null;
            }
            var cssDeclaration = _element.GetComputedStyle(string.Empty);
            if (cssDeclaration == null)
            {
                return null;
            }
            var fillValue = cssDeclaration.GetPropertyCssValue(PropFill);
            if (fillValue == null)
            {
                return null;
            }
            if (fillValue.IsAbsolute)
            {
                // If fails to pick the variable variable, initialize it directly...
                if (fill.CssText.StartsWith("var"))
                {
                    return new CssPrimitiveVarsValue(fill.CssText, fill.ReadOnly);
                }

                var cssAbs = fillValue as CssAbsPrimitiveValue;
                if (cssAbs != null && cssAbs.CssValue != null)
                {
                    return cssAbs.CssValue as CssPrimitiveVarsValue;
                }
            }
            return fillValue as CssPrimitiveVarsValue;
        }

        #endregion
    }
}
