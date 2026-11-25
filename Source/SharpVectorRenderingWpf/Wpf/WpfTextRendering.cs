using System;
using System.Collections.Generic;
using System.Xml;
using System.Threading;
using System.Diagnostics;
using System.Text.RegularExpressions;

using System.Windows;
using System.Windows.Media;

using SharpVectors.Dom;
using SharpVectors.Dom.Svg;
using SharpVectors.Runtime;
using SharpVectors.Renderers.Texts;

namespace SharpVectors.Renderers.Wpf
{
    public sealed class WpfTextRendering : WpfRendering
    {
        #region Private Fields

        private const string Whitespace = " ";

        private readonly static Regex _tabNewline    = new Regex(@"[\n\f\t]");
        private readonly static Regex _decimalNumber = new Regex(@"^\d");

        private bool _isMeasuring;

        private bool _isGroupAdded;

        private bool _isTextPath;

        private double _textWidth;

        private SvgTextBaseElement _textElement;

        private DrawingGroup _drawGroup;
        private DrawingContext _drawContext;

        private WpfTextContext _textContext;

        private WpfHorzTextRenderer _horzRenderer;
        private WpfVertTextRenderer _vertRenderer;
        private WpfPathTextRenderer _pathRenderer;
        private List<TextRotationScope> _textRotationScopes;

        private sealed class TextRotationScope
        {
            private readonly double[] _rotations;
            private int _position;

            public TextRotationScope(double[] rotations)
            {
                _rotations = rotations;
            }

            public double GetRotation(double inheritedRotation)
            {
                if (_rotations.Length == 0)
                {
                    return inheritedRotation;
                }

                return _rotations[Math.Min(_position, _rotations.Length - 1)];
            }

            public void Advance()
            {
                _position++;
            }
        }

        #endregion

        #region Constructors and Destructor

        public WpfTextRendering(SvgElement element)
            : base(element)
        {
            _textElement = element as SvgTextBaseElement;
            if (_textElement != null)
            {
                _textContext = new WpfTextContext(_textElement, this);

                _horzRenderer = new WpfHorzTextRenderer(_textElement, this);
                _vertRenderer = new WpfVertTextRenderer(_textElement, this);
                _pathRenderer = new WpfPathTextRenderer(_textElement, this);
            }
        }

        #endregion

        #region Public Properties

        public override bool IsRecursive
        {
            get {
                return true;
            }
        }

        public bool IsMeasuring
        {
            get {
                return _isMeasuring;
            }
        }

        public bool IsTextPath
        {
            get {
                return _isTextPath;
            }
            set {
                _isTextPath = value;
            }
        }

        public double TextWidth
        {
            get {
                return _textWidth;
            }
        }

        public WpfTextContext TextContext
        {
            get {
                return _textContext;
            }
            private set {
                _textContext = value;
            }
        }

        #endregion

        #region Public Methods

        #region BeforeRender Method

        public override void BeforeRender(WpfDrawingRenderer renderer)
        {
            base.BeforeRender(renderer);
            if (_textElement == null || _textContext == null)
            {
                return;
            }

            _isTextPath   = false;
            _isGroupAdded = false;
            _textWidth    = 0;
            _isMeasuring  = false;

            SvgRenderingHint hint = _svgElement.RenderingHint;
            if (hint == SvgRenderingHint.Clipping)
            {
                return;
            }

            var context = renderer.Context;

            var comparer = StringComparison.OrdinalIgnoreCase;

            // We do not directly render the contents of the clip-path, unless specifically requested...
            if (string.Equals(_svgElement.ParentNode.LocalName, SvgConstants.TagClipPath, comparer) &&
                !context.RenderingClipRegion)
            {
                return;
            }

            _context = renderer.Context;

            SetQuality(context);
            SetTransform(context);

            SetClip(_context);

            SetMask(_context);

            _drawGroup = new DrawingGroup();

            string sVisibility = _textElement.GetPropertyValue(CssConstants.PropVisibility);
            string sDisplay = _textElement.GetPropertyValue(CssConstants.PropDisplay);
            if (string.Equals(sVisibility, CssConstants.ValHidden, comparer) 
                || string.Equals(sDisplay, CssConstants.ValNone, comparer))
            {
                _drawGroup.Opacity = 0;
            }

            string elementId = this.GetElementName();
            if (!string.IsNullOrWhiteSpace(elementId) && !context.IsRegisteredId(elementId))
            {
                SvgObject.SetName(_drawGroup, elementId);

                context.RegisterId(elementId);

                if (context.IncludeRuntime)
                {
                    SvgObject.SetId(_drawGroup, elementId);
                }
            }

            string elementClass = this.GetElementClass();
            if (!string.IsNullOrWhiteSpace(elementClass) && context.IncludeRuntime)
            {
                SvgObject.SetClass(_drawGroup, elementClass);
            }

            Transform textTransform = this.Transform;
            if (textTransform != null && !textTransform.Value.IsIdentity)
            {
                _drawGroup.Transform = textTransform;
            }
            else
            {
                textTransform = null; // render any identity transform useless...
            }
            Geometry textClip = this.ClipGeometry;
            if (textClip != null && !textClip.IsEmpty())
            {
                _drawGroup.ClipGeometry = textClip;
            }
            else
            {
                textClip = null; // render any empty geometry useless...
            }
            Brush textMask = this.Masking;
            if (textMask != null)
            {
                _drawGroup.OpacityMask = textMask;
            }

            if (textTransform != null || textClip != null || textMask != null)
            {
                DrawingGroup curGroup = _context.Peek();
                Debug.Assert(curGroup != null);
                if (curGroup != null)
                {
                    curGroup.Children.Add(_drawGroup);
                    context.Push(_drawGroup);

                    _isGroupAdded = true;
                }
            }

            _drawContext = _drawGroup.Open();

            _horzRenderer.Initialize(_drawContext, _context);
            _vertRenderer.Initialize(_drawContext, _context);
            _pathRenderer.Initialize(_drawContext, _context);
        }

        #endregion

        #region Render Method

        public override void Render(WpfDrawingRenderer renderer)
        {
            if (_textElement == null || _textContext == null)
            {
                return;
            }
            if (_drawGroup == null || _drawContext == null)
            {
                return;
            }

            var comparer = StringComparison.OrdinalIgnoreCase;

            bool isVertical = false;
            string writingMode = _textElement.GetPropertyValue("writing-mode");
            if (!string.IsNullOrWhiteSpace(writingMode) && string.Equals(writingMode, "tb", comparer))
            {
                isVertical = true;
            }

            Point ctp = new Point(0, 0); // current text position

            WpfTextPlacement placement = WpfTextPlacement.Create(_textElement, ctp, _textContext.IsTextPath);
            ctp = placement.Location;
            double rotate = placement.Rotation;
            if (!placement.HasPositions)
            {
                placement = null; // render it useless
            }
            _textRotationScopes = new List<TextRotationScope>();
            PushTextRotationScope(_textElement);
            string sBaselineShift    = _textElement.GetPropertyValue("baseline-shift").Trim();
            string alignmentBaseline = _textElement.GetPropertyValue("alignment-baseline").Trim();

            double shiftBy = 0;

            if (sBaselineShift.Length > 0 || alignmentBaseline.Length > 0)
            {
                double alignShiftBy = 0;

                double textFontSize = WpfTextRenderer.GetComputedFontSize(_textElement);
                if (alignmentBaseline.Length > 0)
                {
                    if (string.Equals(alignmentBaseline, "hanging", comparer))
                    {
                        alignShiftBy = -1.0 * textFontSize;
                    }
                    else if (string.Equals(alignmentBaseline, "middle", comparer))
                    {
                        alignShiftBy = -0.25F * textFontSize;
                    }
                }

                if (sBaselineShift.Length > 0)
                {
                    if (sBaselineShift.EndsWith("%", comparer))
                    {
                        shiftBy = SvgNumber.TryParseNumber(sBaselineShift.Substring(0,
                            sBaselineShift.Length - 1), shiftBy) / 100 * textFontSize;
                    }
                    else if (string.Equals(sBaselineShift, "sub", comparer))
                    {
                        shiftBy = -0.8F * textFontSize;
                    }
                    else if (string.Equals(sBaselineShift, "super", comparer))
                    {
                        shiftBy = (isVertical ? 1.2F : 0.6F) * textFontSize;
                    }
                    else if (string.Equals(sBaselineShift, CssConstants.ValBaseline, comparer))
                    {
                        shiftBy = 0;
                    }
                    else
                    {
                        shiftBy = SvgNumber.TryParseNumber(sBaselineShift, shiftBy);
                    }
                }

                shiftBy += alignShiftBy;
            }

            // For for fonts loading in the background...
            var svgDoc = _svgElement.OwnerDocument;
            if (svgDoc.IsFontsLoaded == false)
            {
                var svgWnd = svgDoc.Window as SvgWindow;
                if (svgWnd != null)
                {
                    svgWnd.AwaitTasks("SvgDocument");
                }
            }

            XmlNodeType nodeType = XmlNodeType.None;

            if (_svgElement.ChildNodes.Count == 1)
            {
                XmlNode child = _svgElement.ChildNodes[0];
                nodeType = child.NodeType;
                if (nodeType == XmlNodeType.Text || nodeType == XmlNodeType.CDATA)
                {
                    if (isVertical)
                    {
                        ctp.X -= shiftBy;
                        RenderVertText(_textElement, ref ctp,
                            WpfTextRenderer.GetText(_textElement, child), rotate, placement);
                        ctp.X += shiftBy;
                    }
                    else
                    {
                        ctp.Y -= shiftBy;
                        RenderHorzText(_textElement, ref ctp,
                            WpfTextRenderer.GetText(_textElement, child), rotate, placement);
                        ctp.Y += shiftBy;
                    }
                }
                else if (nodeType == XmlNodeType.Element)
                {
                    string nodeName = child.Name;
                    if (string.Equals(nodeName, "tref", comparer))
                    {
                        var trefElement = child as SvgTRefElement;
                        if (trefElement != null)
                        {
                            AddTRefElementRun(trefElement, ref ctp, isVertical, true);
                        }
                    }
                    else if (string.Equals(nodeName, "tspan", comparer))
                    {
                        var textContentElement = child as SvgTextContentElement;
                        if (textContentElement != null)
                        {
                            AddTextContentElementRun(textContentElement, ref ctp, isVertical, true);
                        }
                    }
                    else if (string.Equals(nodeName, "a", comparer))
                    {
                        var textContentElement = child as SvgTextContentElement;
                        if (textContentElement != null)
                        {
                            AddTextContentElementRun(textContentElement, ref ctp, isVertical, true);
                        }
                    }
                    else if (string.Equals(nodeName, "textPath", comparer))
                    {
                        var textPathElement = child as SvgTextPathElement;
                        if (textPathElement != null)
                        {
                            RenderTextPath(textPathElement, ref ctp, rotate, placement);
                        }
                    }
                    else if (string.Equals(nodeName, "altGlyph", comparer))
                    {
                        var altGlyphElement = child as SvgAltGlyphElement;
                        if (altGlyphElement != null)
                        {
                            AddAltGlyphElementRun(altGlyphElement, ref ctp, isVertical, true);
                        }
                    }
                }
                else if (nodeType == XmlNodeType.Whitespace)
                {
                    if (isVertical)
                    {
                        ctp.X -= shiftBy;
                        RenderVertText(_textElement, ref ctp,
                            WpfTextRenderer.GetText(_textElement, child), rotate, placement);
                        ctp.X += shiftBy;
                    }
                    else
                    {
                        ctp.Y -= shiftBy;
                        RenderHorzText(_textElement, ref ctp,
                            WpfTextRenderer.GetText(_textElement, child), rotate, placement);
                        ctp.Y += shiftBy;
                    }
                }
            }
            else
            {
                string textAnchor = _textElement.GetPropertyValue("text-anchor");

                WpfTextAnchor anchor = WpfTextAnchor.None;

                if (string.Equals(textAnchor, "middle", comparer))
                    anchor = WpfTextAnchor.Middle;
                else if (string.Equals(textAnchor, "end", comparer))
                    anchor = WpfTextAnchor.End;

                XmlNodeList nodeList = _svgElement.ChildNodes;
                int nodeCount = nodeList.Count;
                // This is a very simply hack to change centered text to left align, since for
                // text containing spans, different font weights may be applied to the spans...
                if (anchor == WpfTextAnchor.Middle)
                {
                    // Suspend the rendering...
                    _isMeasuring = true;
                    Point savedPt = new Point(ctp.X, ctp.Y);

                    _textContext.BeginMeasure(nodeCount);

                    for (int i = 0; i < nodeCount; i++)
                    {
                        XmlNode child = nodeList[i];
                        nodeType = child.NodeType;
                        //if (i == 0 && nodeType == XmlNodeType.Whitespace)
                        //{
                        //    continue;
                        //}
                        if (nodeType == XmlNodeType.Text)
                        {
                            if (string.IsNullOrWhiteSpace(child.Value))
                            {
                                if (_textElement.XmlSpace == "preserve" || isVertical ||
                                    HasTextContentOnBothSides(nodeList, i))
                                {
                                    if (isVertical)
                                    {
                                        ctp.X -= shiftBy;
                                        RenderVertTextRun(_textElement, ref ctp, Whitespace, rotate, placement, true);
                                        ctp.X += shiftBy;
                                    }
                                    else
                                    {
                                        ctp.Y -= shiftBy;
                                        RenderHorzTextRun(_textElement, ref ctp, Whitespace, rotate, placement, true);
                                        ctp.Y += shiftBy;
                                    }
                                }
                                continue;
                            }

                            var nodeText = GetTextWithNeighborSpacing(_textElement, child, nodeList, i);
                            if (i == (nodeCount - 1))
                            {
                                // No need to render the last white space...
                                nodeText = nodeText.TrimEnd();
                            }
                            else if (i == 0)
                            {
                                nodeText = nodeText.TrimStart();
                            }

                            if (isVertical)
                            {
                                ctp.X -= shiftBy;
                                RenderVertTextRun(_textElement, ref ctp, nodeText, rotate, placement);
                                ctp.X += shiftBy;
                            }
                            else
                            {
                                ctp.Y -= shiftBy;
                                RenderHorzTextRun(_textElement, ref ctp, nodeText, rotate, placement);
                                ctp.Y += shiftBy;
                            }
                        }
                        else if (nodeType == XmlNodeType.Element)
                        {
                            string nodeName = child.Name;
                            if (string.Equals(nodeName, "tref", comparer))
                            {
                            var trefElement = child as SvgTRefElement;
                            if (trefElement != null)
                            {
                                AddTRefElementRun(trefElement, ref ctp, isVertical, false);
                            }
                            }
                            else if (string.Equals(nodeName, "tspan", comparer))
                            {
                            var textContentElement = child as SvgTextContentElement;
                            if (textContentElement == null)
                            {
                                continue;
                            }
                            AddTextContentElementRun(textContentElement, ref ctp, isVertical, false);
                            }
                            else if (string.Equals(nodeName, "a", comparer))
                            {
                            var textContentElement = child as SvgTextContentElement;
                            if (textContentElement == null)
                            {
                                continue;
                            }
                            AddTextContentElementRun(textContentElement, ref ctp, isVertical, false);
                            }
                            else if (string.Equals(nodeName, "textPath", comparer))
                            {
                            var textPathElement = child as SvgTextPathElement;
                            if (textPathElement != null)
                            {
                                RenderTextPath(textPathElement, ref ctp, rotate, placement);
                            }
                            }
                            else if (string.Equals(nodeName, "altGlyph", comparer))
                            {
                            var altGlyphElement = child as SvgAltGlyphElement;
                            if (altGlyphElement != null)
                            {
                                AddAltGlyphElementRun(altGlyphElement, ref ctp, isVertical, false);
                            }
                            }
                        }
                        else if (nodeType == XmlNodeType.Whitespace)
                        {
                            if (isVertical)
                            {
                                ctp.X -= shiftBy;
                                RenderVertTextRun(_textElement, ref ctp, Whitespace, rotate, placement, true);
                                ctp.X += shiftBy;
                            }
                            else
                            {
                                ctp.Y -= shiftBy;
                                RenderHorzTextRun(_textElement, ref ctp, Whitespace, rotate, placement, true);
                                ctp.Y += shiftBy;
                            }
                        }
                    }

                    _textContext.EndMeasure();

                    ctp = savedPt;

                    ctp.X -= (_textWidth / 2d);

                    // Resume the rendering...
                    _isMeasuring = false;
                }

                _textRotationScopes.Clear();
                PushTextRotationScope(_textElement);

                for (int i = 0; i < nodeCount; i++)
                {
                    XmlNode child = nodeList[i];
                    nodeType = child.NodeType;
                    //if (i == 0 && nodeType == XmlNodeType.Whitespace)
                    //{
                    //    continue;
                    //}

                    if (nodeType == XmlNodeType.Text)
                    {
                        if (string.IsNullOrWhiteSpace(child.Value))
                        {
                            if (_textElement.XmlSpace == "preserve" || isVertical ||
                                HasTextContentOnBothSides(nodeList, i))
                            {
                                if (isVertical)
                                {
                                    ctp.X -= shiftBy;
                                    RenderVertTextRun(_textElement, ref ctp, Whitespace, rotate, placement, true);
                                    ctp.X += shiftBy;
                                }
                                else
                                {
                                    ctp.Y -= shiftBy;
                                    RenderHorzTextRun(_textElement, ref ctp, Whitespace, rotate, null, true);
                                    ctp.Y += shiftBy;
                                }
                            }
                            continue;
                        }

                        var nodeText = GetTextWithNeighborSpacing(_textElement, child, nodeList, i);
                        if (i == (nodeCount - 1)) 
                        {
                            // No need to render the last white space...
                            nodeText = nodeText.TrimEnd();
                        }
                        else if (i == 0)
                        {
                            nodeText = nodeText.TrimStart();
                        }

                        if (isVertical)
                        {
                            ctp.X -= shiftBy;
                            RenderVertTextRun(_textElement, ref ctp, nodeText, rotate, placement);
                            ctp.X += shiftBy;
                        }
                        else
                        {
                            ctp.Y -= shiftBy;
                            RenderHorzTextRun(_textElement, ref ctp, nodeText, rotate, placement);
                            ctp.Y += shiftBy;
                        }
                        if (placement != null && placement.HasOnlyInitialCoordinates)
                        {
                            placement = null;
                        }

                    }
                    else if (nodeType == XmlNodeType.Element)
                    {
                        string nodeName = child.Name;
                        if (string.Equals(nodeName, "tref", comparer))
                        {
                            var trefElement = child as SvgTRefElement;
                            if (trefElement != null)
                            {
                                AddTRefElementRun(trefElement, ref ctp, isVertical, false);
                            }
                        }
                        else if (string.Equals(nodeName, "tspan", comparer))
                        {
                            var textContentElement = child as SvgTextContentElement;
                            if (textContentElement == null)
                            {
                                continue;
                            }

                            AddTextContentElementRun(textContentElement, ref ctp, isVertical, false);

                        }
                        else if (string.Equals(nodeName, "a", comparer))
                        {
                            var textContentElement = child as SvgTextContentElement;
                            if (textContentElement == null)
                            {
                                continue;
                            }

                            AddTextContentElementRun(textContentElement, ref ctp, isVertical, false);

                        }
                        else if (string.Equals(nodeName, "textPath", comparer))
                        {
                            var textPathElement = child as SvgTextPathElement;
                            if (textPathElement != null)
                            {
                                RenderTextPath(textPathElement, ref ctp, rotate, placement);
                            }
                        }
                        else if (string.Equals(nodeName, "altGlyph", comparer))
                        {
                            var altGlyphElement = child as SvgAltGlyphElement;
                            if (altGlyphElement != null)
                            {
                                AddAltGlyphElementRun(altGlyphElement, ref ctp, isVertical, false);
                            }
                        }
                    }
                    else if (nodeType == XmlNodeType.Whitespace ||
                        nodeType == XmlNodeType.SignificantWhitespace)
                    {
                        if (_textElement.XmlSpace == "preserve" || isVertical ||
                            HasTextContentOnBothSides(nodeList, i))
                        {
                            if (isVertical)
                            {
                                ctp.X -= shiftBy;
                                RenderVertTextRun(_textElement, ref ctp, Whitespace, rotate, placement, true);
                                ctp.X += shiftBy;
                            }
                            else
                            {
                                ctp.Y -= shiftBy;
                                RenderHorzTextRun(_textElement, ref ctp, Whitespace, rotate, null, true);
                                ctp.Y += shiftBy;
                            }

                        }
                    }
                }
            }

            _textRotationScopes.Clear();

            // Register this drawing with the Drawing-Document...
            if (_drawGroup != null)
            {
                this.Rendered(_drawGroup);
            }
        }

        public void SetTextWidth(double textWidth)
        {
            _textWidth = textWidth;
        }

        public void AddTextWidth(double textWidth)
        {
            _textWidth += textWidth;
        }

        #endregion

        #region AfterRender Method

        private void ResetGuidelineSet(DrawingGroup group)
        {
            if (_textElement == null || _textContext == null)
            {
                return;
            }
            if (_isTextPath)
            {
                return;
            }

            DrawingCollection drawings = group.Children;
            int itemCount = drawings.Count;
            for (int i = 0; i < itemCount; i++)
            {
                DrawingGroup childGroup = drawings[i] as DrawingGroup;
                if (childGroup != null)
                {
                    childGroup.GuidelineSet = null;

                    ResetGuidelineSet(childGroup);
                }
            }
        }

        public override void AfterRender(WpfDrawingRenderer renderer)
        {
            if (_horzRenderer != null)
            {
                _horzRenderer.Uninitialize();
            }
            if (_vertRenderer != null)
            {
                _vertRenderer.Uninitialize();
            }
            if (_pathRenderer != null)
            {
                _pathRenderer.Uninitialize();
            }

            if (_drawContext != null)
            {
                _drawContext.Close();
                _drawContext = null;
            }

            WpfDrawingContext context = renderer.Context;

            // TODO-PAUL: Testing this for validity...
            // Remove the GuidelineSet from the groups added by the FormattedText to reduced the 
            // size of output XAML...
            if (_drawGroup != null)
            {
                ResetGuidelineSet(_drawGroup);

                if (_drawGroup.Children.Count == 1 &&
                    (_drawGroup.Transform == null && _drawGroup.ClipGeometry == null))
                {
                    DrawingGroup firstGroup = _drawGroup.Children[0] as DrawingGroup;
                    if (firstGroup != null && firstGroup.Transform == null && firstGroup.ClipGeometry == null)
                    {
                        _drawGroup.Children.RemoveAt(0);
                        foreach (var drawing in firstGroup.Children)
                        {
                            _drawGroup.Children.Add(drawing);
                        }

                        firstGroup = null;
                    }
                }
            }

            if (context.IncludeRuntime)
            {
                if (_drawGroup != null)
                {
                    // Add the element/object type...
                    SvgObject.SetType(_drawGroup, SvgObjectType.Text);

                    // Add title for tooltips, if any...
                    SvgTitleElement titleElement = _svgElement.SelectSingleNode("title") as SvgTitleElement;
                    if (titleElement != null)
                    {
                        string titleValue = titleElement.InnerText;
                        if (!string.IsNullOrWhiteSpace(titleValue))
                        {
                            SvgObject.SetTitle(_drawGroup, titleValue);
                        }
                    }
                }
            }

            if (!_isGroupAdded)
            {
                if (_drawGroup != null)
                {
                    DrawingGroup currentGroup = _context.Peek();
                    Debug.Assert(currentGroup != null);
                    if (_isTextPath || _drawGroup.Transform != null || _drawGroup.ClipGeometry != null)
                    {
                        if (currentGroup != null)
                        {
                            currentGroup.Children.Add(_drawGroup);
                        }
                    }
                    else if (_drawGroup.Children.Count != 0)
                    {
                        if (currentGroup != null)
                        {
                            currentGroup.Children.Add(_drawGroup);
                        }
                        //DrawingGroup firstGroup = _drawGroup.Children[0] as DrawingGroup;
                        //if (firstGroup != null && firstGroup.Children.Count != 0)
                        //{
                        //    if (currentGroup != null)
                        //    {
                        //        currentGroup.Children.Add(_drawGroup);
                        //    }
                        //}
                    }
                }
            }
            else
            {
                if (_drawGroup != null)
                {
                    DrawingGroup currentGroup = context.Peek();

                    if (currentGroup == null || currentGroup != _drawGroup)
                    {
                        throw new InvalidOperationException("An existing group is expected.");
                    }

                    context.Pop();
                }
            }

            _context   = null;
            _drawGroup = null;

            base.AfterRender(renderer);
        }

        #endregion

        #endregion

        #region Protected Methods

        protected override void Initialize(SvgElement element)
        {
            base.Initialize(element);

            _isMeasuring  = false;
            _isGroupAdded = false;
            _isTextPath   = false;
            _textWidth    = 0;
            _drawGroup    = null;

            _textElement = element as SvgTextBaseElement;
            if (_textElement == null)
            {
                throw new InvalidOperationException();
            }

            if (_textContext == null)
            {
                _textContext  = new WpfTextContext(_textElement, this);
            }
            else
            {
                _textContext.SetElement(_textElement);
            }

            if (_horzRenderer == null)
            {
                _horzRenderer = new WpfHorzTextRenderer(_textElement, this);
            }
            else
            {
                _horzRenderer.Uninitialize();
                _horzRenderer.SetElement(_textElement);
            }
            if (_vertRenderer == null)
            {
                _vertRenderer = new WpfVertTextRenderer(_textElement, this);
            }
            else
            {
                _vertRenderer.Uninitialize();
                _vertRenderer.SetElement(_textElement);
            }
            if (_pathRenderer == null)
            {
                _pathRenderer = new WpfPathTextRenderer(_textElement, this);
            }
            else
            {
                _pathRenderer.Uninitialize();
                _pathRenderer.SetElement(_textElement);
            }
        }

        #endregion

        #region Private Methods

        #region Horizontal Render Methods

        private void RenderHorzText(SvgTextContentElement element, ref Point ctp,
            string text, double rotate, WpfTextPlacement placement, bool isWhitespace = false)
        {
            if (_horzRenderer == null)
                return;
            if (string.IsNullOrWhiteSpace(text) && !isWhitespace)
                return;

            // For whitespace-only nodes, pass as-is; for normal text, trim
            string targetText = (isWhitespace && !string.IsNullOrEmpty(text)) ? text : text.Trim();
            if (placement != null)
            {
                placement.UpdatePositions(targetText);
            }
            placement = ApplyInheritedRotations(placement, targetText);

            if (placement == null)
            {
                double spacing = _horzRenderer.GetTextLengthSpacing(element, targetText);
                if (!spacing.Equals(0))
                {
                    placement = CreateTextLengthSpacingPlacement(targetText.Length, spacing);
                }
            }

            double textLengthScale = _horzRenderer.GetTextLengthScale(element, targetText);
            Point textStart = ctp;
            if (!textLengthScale.Equals(1))
            {
                _drawContext.PushTransform(new ScaleTransform(textLengthScale, 1,
                    textStart.X, textStart.Y));
            }

            // Force conversion to path geometry for text with surrogate pair, XmlXamlWriter cannot handle the output
            bool isGeometryMode = _context.TextAsGeometry;
            for (int i = 0; i < targetText.Length - 1; i++)
            {
                if (char.IsSurrogatePair(targetText[i], targetText[i + 1]))
                {
                    _context.TextAsGeometry = true;
                    break;
                }
            }
            // Pass isWhitespace flag to the renderer so it knows not to reject whitespace-only text
            _horzRenderer.RenderText(element, ref ctp, targetText, rotate, placement);

            if (!textLengthScale.Equals(1))
            {
                _drawContext.Pop();
                ctp.X = textStart.X + (ctp.X - textStart.X) * textLengthScale;
            }

            _context.TextAsGeometry = isGeometryMode;
        }

        private void RenderHorzTextRun(SvgTextContentElement element, ref Point ctp,
            string text, double rotate, WpfTextPlacement placement, bool isWhitespace = false)
        {
            if (_horzRenderer == null)
                return;
            if (string.IsNullOrWhiteSpace(text) && !isWhitespace)
                return;

            if (placement != null)
            {
                placement.UpdatePositions(text);
            }
            placement = ApplyInheritedRotations(placement, text);

            if (placement == null)
            {
                double spacing = _horzRenderer.GetTextLengthSpacing(element, text);
                if (!spacing.Equals(0))
                {
                    placement = CreateTextLengthSpacingPlacement(text.Length, spacing);
                }
            }

            double textLengthScale = _horzRenderer.GetTextLengthScale(element, text);
            Point textStart = ctp;
            if (!textLengthScale.Equals(1))
            {
                _drawContext.PushTransform(new ScaleTransform(textLengthScale, 1,
                    textStart.X, textStart.Y));
            }

            // Force conversion to path geometry for text with surrogate pair, XmlXamlWriter cannot handle the output
            bool isGeometryMode = _context.TextAsGeometry;
            for (int i = 0; i < text.Length - 1; i++)
            {
                if (char.IsSurrogatePair(text[i], text[i + 1]))
                {
                    _context.TextAsGeometry = true;
                    break;
                }
            }
            _horzRenderer.RenderTextRun(element, ref ctp, text, rotate, placement);

            if (!textLengthScale.Equals(1))
            {
                _drawContext.Pop();
                ctp.X = textStart.X + (ctp.X - textStart.X) * textLengthScale;
            }

            _context.TextAsGeometry = isGeometryMode;
        }

        #endregion

        #region Vertical Render Methods

        private void RenderVertText(SvgTextContentElement element, ref Point ctp,
            string text, double rotate, WpfTextPlacement placement, bool isWhitespace = false)
        {
            if (_vertRenderer == null)
                return;
            if (string.IsNullOrWhiteSpace(text) && !isWhitespace)
                return;

            // For whitespace-only nodes, pass as-is; for normal text, trim
            string targetText = (isWhitespace && !string.IsNullOrEmpty(text)) ? text : text.Trim();
            if (placement != null)
            {
                placement.UpdatePositions(targetText);
            }
            placement = ApplyInheritedRotations(placement, targetText);
            // Pass whitespace text to renderer
            _vertRenderer.RenderText(element, ref ctp, targetText, rotate, placement);
        }

        private void RenderVertTextRun(SvgTextContentElement element, ref Point ctp,
            string text, double rotate, WpfTextPlacement placement, bool isWhitespace = false)
        {
            if (_vertRenderer == null)
                return;
            if (string.IsNullOrWhiteSpace(text) && !isWhitespace)
                return;

            if (placement != null)
            {
                placement.UpdatePositions(text);
            }
            placement = ApplyInheritedRotations(placement, text);
            _vertRenderer.RenderTextRun(element, ref ctp, text, rotate, placement);
        }

        #endregion

        #region Text Path Methods

        private void RenderTextPath(SvgTextPathElement textPath, ref Point ctp,
            double rotate, WpfTextPlacement placement)
        {
            if (_pathRenderer == null)
            {
                return;
            }

            _pathRenderer.RenderText(textPath, ref ctp, string.Empty, rotate, placement);
        }

        #endregion

        #region TRef/TSpan Methods

        private bool PushTextRotationScope(SvgTextContentElement element)
        {
            SvgTextPositioningElement positioningElement = element as SvgTextPositioningElement;
            if (positioningElement == null)
            {
                return false;
            }

            ISvgNumberList rotations = positioningElement.Rotate.AnimVal;
            if (rotations == null || rotations.NumberOfItems == 0)
            {
                return false;
            }

            var values = new double[rotations.NumberOfItems];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = rotations.GetItem((uint)i).Value;
            }

            _textRotationScopes.Add(new TextRotationScope(values));
            return true;
        }

        private void PopTextRotationScope(bool wasPushed)
        {
            if (wasPushed && _textRotationScopes != null && _textRotationScopes.Count > 0)
            {
                _textRotationScopes.RemoveAt(_textRotationScopes.Count - 1);
            }
        }

        private WpfTextPlacement ApplyInheritedRotations(WpfTextPlacement placement, string text)
        {
            if (string.IsNullOrEmpty(text) || _textRotationScopes == null ||
                _textRotationScopes.Count == 0)
            {
                return placement;
            }

            IList<WpfTextPosition> sourcePositions = placement != null ? placement.Positions : null;
            var positions = new List<WpfTextPosition>(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                double rotation = 0;
                for (int j = 0; j < _textRotationScopes.Count; j++)
                {
                    rotation = _textRotationScopes[j].GetRotation(rotation);
                }

                WpfTextPosition position;
                if (sourcePositions != null && i < sourcePositions.Count)
                {
                    position = sourcePositions[i].WithRotation(rotation);
                }
                else
                {
                    position = new WpfTextPosition(new Point(), new Point(), rotation,
                        false, false, false, false, true);
                }
                positions.Add(position);

                for (int j = 0; j < _textRotationScopes.Count; j++)
                {
                    _textRotationScopes[j].Advance();
                }
            }

            Point location = placement != null ? placement.Location : new Point();
            double defaultRotation = placement != null ? placement.Rotation : 0;
            return new WpfTextPlacement(location, defaultRotation, positions, true);
        }

        private static WpfTextPlacement CreateTextLengthSpacingPlacement(int textLength, double spacing)
        {
            var positions = new List<WpfTextPosition>(textLength);
            for (int i = 0; i < textLength; i++)
            {
                double dx = i == 0 ? 0 : spacing;
                positions.Add(new WpfTextPosition(new Point(), new Point(dx, 0), 0,
                    false, false, i != 0, false, false));
            }

            return new WpfTextPlacement(new Point(), 0, positions, false);
        }

        private void AddAltGlyphElementRun(SvgAltGlyphElement element, ref Point ctp,
            bool isVertical, bool isSingleLine)
        {
            _textContext.PositioningElement = element;
            _textContext.PositioningStart = new Point(ctp.X, ctp.Y);

            WpfTextPlacement placement = WpfTextPlacement.Create(element, ctp);
            ctp = placement.Location;
            double rotate = placement.Rotation;
            if (!placement.HasPositions)
            {
                placement = null; // render it useless
            }

            _textContext.PositioningEnd = new Point(ctp.X, ctp.Y);

            if (isVertical)
            {
                if (isSingleLine)
                {
                    this.RenderVertText(element, ref ctp, WpfTextRenderer.GetText(element), rotate, placement);
                }
                else
                {
                    this.RenderVertTextRun(element, ref ctp, WpfTextRenderer.GetText(element), rotate, placement);
                }
            }
            else
            {
                if (isSingleLine)
                {
                    this.RenderHorzText(element, ref ctp, WpfTextRenderer.GetText(element), rotate, placement);
                }
                else
                {
                    this.RenderHorzTextRun(element, ref ctp, WpfTextRenderer.GetText(element), rotate, placement);
                }
            }
        }

        private void AddTRefElementRun(SvgTRefElement element, ref Point ctp,
            bool isVertical, bool isSingleLine)
        {
            _textContext.PositioningElement = element;
            _textContext.PositioningStart   = new Point(ctp.X, ctp.Y);

            WpfTextPlacement placement = null;
            double rotate = 0;
            SvgTextPositioningElement positioningElement = element as SvgTextPositioningElement;
            if (positioningElement != null)
            {
                placement = WpfTextPlacement.Create(positioningElement, ctp);
                ctp = placement.Location;
                rotate = placement.Rotation;
                if (!placement.HasPositions)
                {
                    placement = null; // render it useless
                }
            }
            bool hasRotationScope = PushTextRotationScope(element);

            _textContext.PositioningEnd = new Point(ctp.X, ctp.Y);

            if (isVertical)
            {
                if (isSingleLine)
                {
                    this.RenderVertText(element, ref ctp, WpfTextRenderer.GetText(element), rotate, placement);
                }
                else
                {
                    this.RenderVertTextRun(element, ref ctp, WpfTextRenderer.GetText(element), rotate, placement);
                }
            }
            else
            {
                if (isSingleLine)
                {
                    this.RenderHorzText(element, ref ctp, WpfTextRenderer.GetText(element), rotate, placement);
                }
                else
                {
                    this.RenderHorzTextRun(element, ref ctp, WpfTextRenderer.GetText(element), rotate, placement);
                }
            }

            PopTextRotationScope(hasRotationScope);
        }

        private void AddTextContentElementRun(SvgTextContentElement element, ref Point ctp,
            bool isVertical, bool isSingleLine)
        {
            var nodeList = element.ChildNodes;
            int nodeCount = nodeList.Count;
            if (nodeCount == 0)
            {
                return;
            }

            _textContext.PositioningElement = element;
            _textContext.PositioningStart   = new Point(ctp.X, ctp.Y);

            WpfTextPlacement placement = null;
            double rotate = 0;

            SvgTextPositioningElement positioningElement = element as SvgTextPositioningElement;
            if (positioningElement != null)
            {
                placement = WpfTextPlacement.Create(positioningElement, ctp);
                ctp = placement.Location;
                rotate = placement.Rotation;
                if (!placement.HasPositions)
                {
                    placement = null; // render it useless
                }
            }
            bool hasRotationScope = PushTextRotationScope(element);

            _textContext.PositioningEnd = new Point(ctp.X, ctp.Y);

            var comparer = StringComparison.OrdinalIgnoreCase;

            string sBaselineShift = element.GetPropertyValue("baseline-shift").Trim();
            double shiftBy = 0;

            if (sBaselineShift.Length > 0)
            {
                double textFontSize = WpfTextRenderer.GetComputedFontSize(_textElement);
                if (sBaselineShift.EndsWith("%", comparer))
                {
                    shiftBy = SvgNumber.TryParseNumber(sBaselineShift.Substring(0,
                        sBaselineShift.Length - 1), shiftBy) / 100f * textFontSize;
                }
                else if (string.Equals(sBaselineShift, "sub", comparer))
                {
                    shiftBy = -0.8F * textFontSize;
                }
                else if (string.Equals(sBaselineShift, "super", comparer))
                {
                    shiftBy = (isVertical ? 1.2F : 0.6F) * textFontSize;
                }
                else if (string.Equals(sBaselineShift, CssConstants.ValBaseline, comparer))
                {
                    shiftBy = 0;
                }
                else
                {
                    shiftBy = SvgNumber.TryParseNumber(sBaselineShift, shiftBy);
                }
            }

            for (int i = 0; i < nodeCount; i++)
            {
                XmlNode child = nodeList[i];
                if (child.NodeType == XmlNodeType.Text
                    || child.NodeType == XmlNodeType.Whitespace
                    || child.NodeType == XmlNodeType.SignificantWhitespace)
                {
                    // Detect if this text node is whitespace-only before trimming
                    bool isWhitespaceOnly = string.IsNullOrWhiteSpace(child.Value);

                    // For whitespace-only nodes, use the original value to preserve spacing.
                    // For normal nodes, use GetText which applies proper whitespace normalization.
                    string textToRender;
                    if (isWhitespaceOnly)
                    {
                        bool isSeparator = HasTextContentOnBothSides(nodeList, i) ||
                            (nodeCount == 1 && HasTextContentAroundElement(element));
                        textToRender = element.XmlSpace == "preserve" || isVertical
                            ? child.Value
                            : isSeparator ? Whitespace : string.Empty;
                    }
                    else
                    {
                        textToRender = GetTextWithNeighborSpacing(element, child, nodeList, i);
                    }

                    if (isVertical)
                    {
                        ctp.X += shiftBy;
                        if (isSingleLine)
                        {
                            RenderVertText(element, ref ctp,
                                textToRender, rotate, placement, isWhitespaceOnly);
                        }
                        else
                        {
                            RenderVertTextRun(element, ref ctp,
                                textToRender, rotate, placement, isWhitespaceOnly);
                        }
                        ctp.X -= shiftBy;
                    }
                    else
                    {
                        ctp.Y -= shiftBy;
                        if (isSingleLine)
                        {
                            RenderHorzText(element, ref ctp,
                                textToRender, rotate, placement, isWhitespaceOnly);
                        }
                        else
                        {
                            RenderHorzTextRun(element, ref ctp,
                                textToRender, rotate, placement, isWhitespaceOnly);
                        }
                        ctp.Y += shiftBy;
                    }
                }
                else if (child.NodeType == XmlNodeType.Element)
                {
                    string childName = child.Name;
                    if (string.Equals(childName, "tspan", comparer) ||
                        string.Equals(childName, "a", comparer))
                    {
                        SvgTextContentElement childText = child as SvgTextContentElement;
                        if (childText != null)
                        {
                            AddTextContentElementRun(childText, ref ctp, isVertical, false);
                        }
                    }
                    else if (string.Equals(childName, "tref", comparer))
                    {
                        SvgTRefElement trefElement = child as SvgTRefElement;
                        if (trefElement != null)
                        {
                            AddTRefElementRun(trefElement, ref ctp, isVertical, false);
                        }
                    }
                    else if (string.Equals(childName, "textPath", comparer))
                    {
                        SvgTextPathElement textPath = child as SvgTextPathElement;
                        if (textPath != null)
                        {
                            RenderTextPath(textPath, ref ctp, rotate, placement);
                        }
                    }
                    else if (string.Equals(childName, "altGlyph", comparer))
                    {
                        SvgAltGlyphElement altGlyph = child as SvgAltGlyphElement;
                        if (altGlyph != null)
                        {
                            AddAltGlyphElementRun(altGlyph, ref ctp, isVertical, false);
                        }
                    }
                }
            }

            PopTextRotationScope(hasRotationScope);
        }

        private static bool HasTextContentOnBothSides(XmlNodeList nodes, int index)
        {
            XmlNode node = index >= 0 && index < nodes.Count ? nodes[index] : null;
            bool isWhitespaceNode = node != null &&
                (node.NodeType == XmlNodeType.Text || node.NodeType == XmlNodeType.Whitespace ||
                 node.NodeType == XmlNodeType.SignificantWhitespace) &&
                string.IsNullOrWhiteSpace(node.Value);
            if (isWhitespaceNode && index > 0 && index < nodes.Count - 1 &&
                IsAltGlyphElement(nodes[index - 1]) && IsAltGlyphElement(nodes[index + 1]))
            {
                return false;
            }

            return HasTextContentBefore(nodes, index) && HasTextContentAfter(nodes, index);
        }

        private static bool IsAltGlyphElement(XmlNode node)
        {
            return node.NodeType == XmlNodeType.Element &&
                string.Equals(node.LocalName, "altGlyph", StringComparison.OrdinalIgnoreCase);
        }

        private static bool HasTextContentBefore(XmlNodeList nodes, int index)
        {
            for (int i = 0; i < index; i++)
            {
                if (HasNonWhitespaceText(nodes[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasTextContentAroundElement(XmlNode element)
        {
            XmlNode parent = element.ParentNode;
            if (parent == null)
            {
                return false;
            }

            XmlNodeList siblings = parent.ChildNodes;
            for (int i = 0; i < siblings.Count; i++)
            {
                if (ReferenceEquals(siblings[i], element))
                {
                    return HasTextContentOnBothSides(siblings, i) &&
                        !HasAdjacentWhitespaceNode(siblings, i, -1) &&
                        !HasAdjacentWhitespaceNode(siblings, i, 1);
                }
            }

            return false;
        }

        private static bool HasTextContentAfter(XmlNodeList nodes, int index)
        {
            for (int i = index + 1; i < nodes.Count; i++)
            {
                if (HasNonWhitespaceText(nodes[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static string GetTextWithNeighborSpacing(SvgTextContentElement element, XmlNode child,
            XmlNodeList nodes, int index)
        {
            string text = WpfTextRenderer.GetText(element, child);
            string source = child.Value;
            if (element.XmlSpace == "preserve" || string.IsNullOrEmpty(source) ||
                string.IsNullOrEmpty(text))
            {
                return text;
            }

            bool hasLeadingWhitespace = char.IsWhiteSpace(source[0]) || char.IsWhiteSpace(text[0]);
            bool hasTrailingWhitespace = char.IsWhiteSpace(source[source.Length - 1]) ||
                char.IsWhiteSpace(text[text.Length - 1]);
            bool hasTextAroundElement = element.ParentNode is SvgTextContentElement &&
                HasTextContentAroundElement(element);
            text = text.Trim();
            if (text.Length == 0)
            {
                return string.Empty;
            }

            bool hasTextContentBefore = HasTextContentBefore(nodes, index) ||
                (index == 0 && hasTextAroundElement);
            bool hasTextContentAfter = HasTextContentAfter(nodes, index) ||
                (index == nodes.Count - 1 && hasTextAroundElement);

            if (hasLeadingWhitespace && hasTextContentBefore &&
                !HasAdjacentWhitespaceNode(nodes, index, -1) &&
                !char.IsWhiteSpace(text[0]))
            {
                text = Whitespace + text;
            }
            if (hasTrailingWhitespace && hasTextContentAfter &&
                !HasAdjacentWhitespaceNode(nodes, index, 1) &&
                !char.IsWhiteSpace(text[text.Length - 1]))
            {
                text += Whitespace;
            }

            return text;
        }

        private static bool HasAdjacentWhitespaceNode(XmlNodeList nodes, int index, int direction)
        {
            for (int i = index + direction; i >= 0 && i < nodes.Count; i += direction)
            {
                XmlNode node = nodes[i];
                if (node.NodeType == XmlNodeType.Comment || node.NodeType == XmlNodeType.ProcessingInstruction)
                {
                    continue;
                }

                return (node.NodeType == XmlNodeType.Whitespace ||
                    node.NodeType == XmlNodeType.SignificantWhitespace ||
                    (node.NodeType == XmlNodeType.Text && string.IsNullOrWhiteSpace(node.Value)));
            }

            return false;
        }

        private static bool HasNonWhitespaceText(XmlNode node)
        {
            SvgTRefElement trefElement = node as SvgTRefElement;
            if (trefElement != null)
            {
                return !string.IsNullOrWhiteSpace(WpfTextRenderer.GetText(trefElement));
            }

            if (node.NodeType == XmlNodeType.Text || node.NodeType == XmlNodeType.CDATA ||
                node.NodeType == XmlNodeType.Whitespace ||
                node.NodeType == XmlNodeType.SignificantWhitespace)
            {
                return !string.IsNullOrWhiteSpace(node.Value);
            }

            for (int i = 0; i < node.ChildNodes.Count; i++)
            {
                if (HasNonWhitespaceText(node.ChildNodes[i]))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #endregion
    }
}
