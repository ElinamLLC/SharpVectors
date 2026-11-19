using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

using SharpVectors.Dom;
using SharpVectors.Dom.Svg;
using SharpVectors.Runtime;

namespace SharpVectors.Renderers.Wpf
{
    public sealed class WpfPathRendering : WpfRendering
    {
        #region Private Fields

        private bool _setBrushOpacity;
        private bool _isLineSegment;
        private DrawingGroup _drawGroup;

        #endregion

        #region Constructors and Destructor

        public WpfPathRendering(SvgElement element)
            : base(element)
        {
        }

        #endregion

        #region Public Methods

        public override void BeforeRender(WpfDrawingRenderer renderer)
        {
            base.BeforeRender(renderer);

            if (renderer == null)
            {
                return;
            }

            _isLineSegment   = false;         
            _setBrushOpacity = true;

            WpfDrawingContext context = renderer.Context;

            //SetQuality(context);
            //SetTransform(context);
            //SetMask(context);

//            _drawGroup = new DrawingGroup();

            SvgStyleableElement styleElm = (SvgStyleableElement)_svgElement;

            float opacityValue = -1;
            bool isStyleOpacity = false;

            string opacity = styleElm.GetAttribute(CssConstants.PropOpacity);
            if (string.IsNullOrWhiteSpace(opacity))
            {
                opacity = styleElm.GetPropertyValue(CssConstants.PropOpacity);
                if (!string.IsNullOrWhiteSpace(opacity))
                {
                    isStyleOpacity = true;
                }
            }
            if (!string.IsNullOrWhiteSpace(opacity))
            {
                opacityValue = (float)SvgNumber.ParseNumber(opacity);
                opacityValue = Math.Min(opacityValue, 1);
                opacityValue = Math.Max(opacityValue, 0);
                if (isStyleOpacity && (opacityValue >= 0 && opacityValue < 1))
                {
                    _setBrushOpacity = false;
                    if (styleElm.HasAttribute(CssConstants.PropFillOpacity) || (styleElm.HasAttribute(SvgConstants.TagStyle) 
                        && styleElm.GetAttribute(SvgConstants.TagStyle).Contains(CssConstants.PropFillOpacity)))
                    {
                        _setBrushOpacity = true;
                    }
                    if (styleElm.HasAttribute(CssConstants.PropStrokeOpacity) || (styleElm.HasAttribute(SvgConstants.TagStyle) 
                        && styleElm.GetAttribute(SvgConstants.TagStyle).Contains(CssConstants.PropStrokeOpacity)))
                    {
                        _setBrushOpacity = true;
                    }
                }
            } 
            //string eVisibility = _svgElement.GetAttribute(CssConstants.PropVisibility);
            //string eDisplay    = _svgElement.GetAttribute(CssConstants.PropDisplay);
            //if (string.Equals(eVisibility, CssConstants.ValHidden) || string.Equals(eDisplay, CssConstants.ValNone))
            //{
            //    opacityValue = 0;
            //}
            //else
            //{
            //    string sVisibility = styleElm.GetPropertyValue(CssConstants.PropVisibility);
            //    string sDisplay = styleElm.GetPropertyValue(CssConstants.PropDisplay);
            //    if (string.Equals(sVisibility, CssConstants.ValHidden) || string.Equals(sDisplay, CssConstants.ValNone))
            //    {
            //        opacityValue = 0;
            //    }
            //} 
            string sVisibility = styleElm.GetPropertyValue(CssConstants.PropVisibility);
            if (string.IsNullOrWhiteSpace(sVisibility))
            {
                sVisibility = _svgElement.GetAttribute(CssConstants.PropVisibility);
            }
            string sDisplay = styleElm.GetPropertyValue(CssConstants.PropDisplay);
            if (string.IsNullOrWhiteSpace(sDisplay))
            {
                sDisplay = _svgElement.GetAttribute(CssConstants.PropDisplay);
            }
            if (string.Equals(sVisibility, CssConstants.ValHidden) || string.Equals(sDisplay, CssConstants.ValNone))
            {
                opacityValue = 0;
            }
            
            Transform pathTransform = this.Transform;
            if (pathTransform != null && !pathTransform.Value.IsIdentity)
            {
                if (_drawGroup == null)
                {
                    _drawGroup = new DrawingGroup();
                }
                _drawGroup.Transform = pathTransform;
            }
            else
            {
                pathTransform = null; // render any identity transform useless...
            }

            Geometry pathClip = this.ClipGeometry;
            if (pathClip != null && !pathClip.IsEmpty())
            {
                if (_drawGroup == null)
                {
                    _drawGroup = new DrawingGroup();
                }
                _drawGroup.ClipGeometry = pathClip;
            }
            else
            {
                pathClip = null; // render any empty geometry useless...
            }
            Brush pathMask = this.Masking;
            if (pathMask != null)
            {
                if (_drawGroup == null)
                {
                    _drawGroup = new DrawingGroup();
                }
                _drawGroup.OpacityMask = pathMask;
                //if (pathMask == Brushes.Transparent)
                //{
                //    _drawGroup.Opacity = 0;
                //}
            }

            if (context.InteractiveMode != SvgInteractiveModes.None)
            {
                if (_drawGroup == null)
                {
                    _drawGroup = new DrawingGroup();
                }
            }

            if (pathTransform != null || pathClip != null || pathMask != null || (opacityValue >= 0 && opacityValue < 1))
            {
                if (_drawGroup == null)
                {
                    _drawGroup = new DrawingGroup();
                }
                if ((opacityValue >= 0 && opacityValue < 1))
                {
                    _drawGroup.Opacity = Math.Round(opacityValue, 4);
                    _setBrushOpacity = false;
                }

                DrawingGroup curGroup = _context.Peek();
                Debug.Assert(curGroup != null);
                if (curGroup != null)
                {
                    curGroup.Children.Add(_drawGroup);
                    context.Push(_drawGroup);
                }
            }
            else
            {
                if (context.InteractiveMode == SvgInteractiveModes.None)
                {
                    _drawGroup = null;
                }
                else
                {
                    DrawingGroup curGroup = _context.Peek();
                    Debug.Assert(curGroup != null);
                    if (curGroup != null)
                    {
                        curGroup.Children.Add(_drawGroup);
                        context.Push(_drawGroup);
                    }
                }
            }

            if (_drawGroup != null)
            {
                string elementClass = this.GetElementClass();
                if (!string.IsNullOrWhiteSpace(elementClass) && context.IncludeRuntime)
                {
                    SvgObject.SetClass(_drawGroup, elementClass);
                }

                string elementId = this.GetElementName();
                if (!string.IsNullOrWhiteSpace(elementId) && !context.IsRegisteredId(elementId))
                {
                    //SvgObject.SetName(_drawGroup, elementId);

                    context.RegisterId(elementId);

                    if (context.IncludeRuntime)
                    {
                        SvgObject.SetId(_drawGroup, elementId);
                    }
                }
            }
        }

        public override void Render(WpfDrawingRenderer renderer)
        {
            base.Render(renderer);

            if (_drawGroup != null)
            {
                this.RenderGroup(renderer);
            }
            else
            {
                this.RenderPath(renderer);
            }
        }

        private void RenderGroup(WpfDrawingRenderer renderer)
        {
            WpfDrawingContext context = renderer.Context;

            SvgRenderingHint hint = _svgElement.RenderingHint;
            if (hint != SvgRenderingHint.Shape || hint == SvgRenderingHint.Clipping)
            {
                return;
            }
            var parentNode = _svgElement.ParentNode;
            // We do not directly render the contents of the clip-path, unless specifically requested...
            if (string.Equals(parentNode.LocalName, SvgConstants.TagClipPath) &&
                !context.RenderingClipRegion)
            {
                return;
            }

            SvgStyleableElement styleElm = (SvgStyleableElement)_svgElement;

            //string sVisibility = styleElm.GetPropertyValue(CssConstants.PropVisibility);
            //string sDisplay    = styleElm.GetPropertyValue(CssConstants.PropDisplay);
            //if (string.Equals(sVisibility, CssConstants.ValHidden) || string.Equals(sDisplay, CssConstants.ValNone))
            //{
            //    return;
            //}

            DrawingGroup drawGroup = context.Peek();
            Debug.Assert(drawGroup != null);

            Geometry geometry = CreateGeometry(_svgElement, context.OptimizePath);

            if (geometry == null || geometry.IsEmpty())
            {
                return;
            }

            var bounds = geometry.Bounds;
            if (string.Equals(_svgElement.LocalName, SvgConstants.TagLine, StringComparison.Ordinal))
            {
                _isLineSegment = true;
            }
            else if (string.Equals(_svgElement.LocalName, SvgConstants.TagRect, StringComparison.Ordinal))
            {
                _isLineSegment = bounds.Width.Equals(0) || bounds.Height.Equals(0);
            }
            else if (string.Equals(_svgElement.LocalName, SvgConstants.TagPath, StringComparison.Ordinal))
            {
                _isLineSegment = bounds.Width.Equals(0) || bounds.Height.Equals(0);
            }

            context.UpdateBounds(bounds);

//                SetClip(context);

            WpfSvgPaint fillPaint = new WpfSvgPaint(context, styleElm, CssConstants.PropFill);

//            string fileValue = styleElm.GetAttribute(CssConstants.PropFill);

            Brush brush = fillPaint.GetBrush(geometry, _setBrushOpacity);
            if (brush == null)
            {
                WpfSvgPaint fallbackPaint = fillPaint.WpfFallback;
                if (fallbackPaint != null)
                {
                    brush = fallbackPaint.GetBrush(geometry, _setBrushOpacity);
                }
            }
            bool isFillTransmable = fillPaint.IsFillTransformable;

            WpfSvgPaint strokePaint = new WpfSvgPaint(context, styleElm, CssConstants.PropStroke);
            Pen pen = strokePaint.GetPen(geometry, _setBrushOpacity);
            if (pen != null && pen.LineJoin == PenLineJoin.Miter && HasImmediateBacktracking(geometry))
            {
                pen.LineJoin = PenLineJoin.Bevel;
            }

            // By the SVG Specifications:
            // Keyword 'objectBoundingBox' should not be used when the geometry of the applicable 
            // element has no width or no height, such as the case of a horizontal or vertical line, 
            // even when the line has actual thickness when viewed due to having a non-zero stroke 
            // width since stroke width is ignored for bounding box calculations. When the geometry
            // of the applicable element has no width or height and 'objectBoundingBox' is specified, 
            // then the given effect (e.g., a gradient) will be ignored.
            if (pen != null && _isLineSegment && strokePaint.FillType == WpfFillType.Gradient)
            {
                WpfGradientFill gradientFill = (WpfGradientFill)strokePaint.PaintServer;
                if (gradientFill.IsUserSpace == false)
                {
                    bool invalidGrad = false;
                    if (string.Equals(_svgElement.LocalName, SvgConstants.TagLine, StringComparison.Ordinal))
                    {
                        LineGeometry lineGeometry = geometry as LineGeometry;
                        if (lineGeometry != null)
                        {
                            invalidGrad = SvgObject.IsEqual(lineGeometry.EndPoint.X, lineGeometry.StartPoint.X)
                                || SvgObject.IsEqual(lineGeometry.EndPoint.Y, lineGeometry.StartPoint.Y);
                        }
                    }
                    else
                    {
                        invalidGrad = true;
                    }

                    if (invalidGrad)
                    {
                        // Brush is not likely inherited, we need to support fallback too
                        WpfSvgPaint fallbackPaint = strokePaint.WpfFallback;
                        if (fallbackPaint != null)
                        {
                            pen.Brush = fallbackPaint.GetBrush(geometry, _setBrushOpacity);
                        }
                        else
                        {
                            var scopePaint = strokePaint.GetScopeStroke();
                            if (scopePaint != null)
                            {
                                if (scopePaint != strokePaint)
                                {
                                    pen.Brush = scopePaint.GetBrush(geometry, _setBrushOpacity);
                                }
                                else
                                {
                                    pen.Brush = null;
                                }
                            }
                            else
                            {
                                pen.Brush = null;
                            }
                        }
                    }
                }
            }

            if (_paintContext != null)
            {
                _paintContext.Fill   = fillPaint;
                _paintContext.Stroke = strokePaint;
                _paintContext.Tag    = geometry;
            }
            
            if (brush == null && pen == null)
            {
                WpfDrawingSettings settings = context.Settings;
                pen   = (Pen)settings[WpfDrawingSettings.PropertyNonePen];
                brush = (Brush)settings[WpfDrawingSettings.PropertyNoneBrush];
            }

            if (brush != null || pen != null)
            {
                Transform transform = this.Transform;

                // Handle paint-order CSS property for stroke-first rendering
                string paintOrderValue = styleElm.GetAttribute(CssConstants.PropPaintOrder);
                if (string.IsNullOrWhiteSpace(paintOrderValue))
                {
                    paintOrderValue = styleElm.GetPropertyValue(CssConstants.PropPaintOrder);
                }

                WpfPaintOrder paintOrder = WpfPaintOrderHelper.Parse(paintOrderValue);

                Drawing drawing;

                // Phase 1: Support stroke-first rendering by creating separate drawings
                if (paintOrder == WpfPaintOrder.Stroke && pen != null && brush != null)
                {
                    // Stroke-first: render stroke geometry first, then fill on top
                    DrawingGroup paintOrderGroup = new DrawingGroup();

                    // Add stroke drawing first (will be underneath)
                    GeometryDrawing strokeDrawing = new GeometryDrawing(null, pen, geometry);
                    paintOrderGroup.Children.Add(strokeDrawing);

                    // Add fill drawing second (will be on top)
                    GeometryDrawing fillDrawing = new GeometryDrawing(brush, null, geometry);
                    paintOrderGroup.Children.Add(fillDrawing);

                    drawing = paintOrderGroup;
                }
                else
                {
                    // Default/Normal: combined fill and stroke (fill underneath, stroke on top)
                    drawing = new GeometryDrawing(brush, pen, geometry);
                }

                Brush maskBrush = this.Masking;
                Geometry clipGeom = this.ClipGeometry;
                if (clipGeom != null || maskBrush != null)
                {
                    //Geometry clipped = Geometry.Combine(geometry, clipGeom,
                    //    GeometryCombineMode.Exclude, null);

                    //if (clipped != null && !clipped.IsEmpty())
                    //{
                    //    geometry = clipped;
                    //}
                    DrawingGroup clipMaskGroup = new DrawingGroup();

                    Rect geometryBounds = geometry.Bounds;

                    if (clipGeom != null)
                    {   
                        clipMaskGroup.ClipGeometry = clipGeom;

                        SvgUnitType clipUnits = this.ClipUnits;
                        if (clipUnits == SvgUnitType.ObjectBoundingBox)
                        {
                            Rect drawingBounds = geometryBounds;

                            if (transform != null)
                            {
                                drawingBounds = transform.TransformBounds(drawingBounds);
                            }

                            TransformGroup transformGroup = new TransformGroup();

                            // Scale the clip region (at (0, 0)) and translate to the top-left corner of the target.
                            transformGroup.Children.Add(new ScaleTransform(drawingBounds.Width, drawingBounds.Height)); 
                            transformGroup.Children.Add(new TranslateTransform(drawingBounds.X, drawingBounds.Y));

                            clipGeom.Transform = transformGroup;
                        }
                        else
                        {   
                            if (transform != null)
                            {    
                                clipGeom.Transform = transform;

                                // For element transform, we prefer applying the transform to the
                                // element instead of the group, if the clipping region is also transformed.
                                if (drawGroup == _drawGroup && drawGroup.Transform == transform)
                                {
                                    if (IsNullOrIdentity(geometry.Transform))
                                    {
                                        geometry.Transform = transform;
                                        drawGroup.Transform = null;
                                    }
                                }
                            }
                        }
                    }
                    if (maskBrush != null)
                    {
                        DrawingBrush drawingBrush = maskBrush as DrawingBrush;
                        if (drawingBrush != null)
                        {
                            ConvertMaskDrawingColors(drawingBrush.Drawing);

                            SvgUnitType maskUnits = this.MaskUnits;
                            SvgUnitType maskContentUnits = this.MaskContentUnits;
                            if (maskUnits == SvgUnitType.ObjectBoundingBox)
                            {
                                Rect drawingBounds = geometryBounds;

                                if (transform != null)
                                {
                                    drawingBounds = transform.TransformBounds(drawingBounds);
                                }
                                if (maskContentUnits == SvgUnitType.ObjectBoundingBox)
                                {
                                    drawingBrush.Viewbox = new Rect(0, 0, 1, 1);
                                    drawingBrush.ViewboxUnits = BrushMappingMode.Absolute;

                                    drawingBrush.Viewport = drawingBounds;
                                    drawingBrush.ViewportUnits = BrushMappingMode.Absolute;

                                    drawingBrush.Stretch = Stretch.Fill;
                                    maskBrush.Transform = null;
                                }
                                else
                                {
                                    drawingBrush.Viewbox = drawingBounds;
                                    drawingBrush.ViewboxUnits = BrushMappingMode.Absolute;

                                    drawingBrush.Stretch = Stretch.Uniform;

                                    drawingBrush.Viewport = drawingBounds;
                                    drawingBrush.ViewportUnits = BrushMappingMode.Absolute;
                                }
                            }
                            else
                            {
                                if (transform != null)
                                {
                                    maskBrush.Transform = transform;
                                }
                            }

                            clipMaskGroup.OpacityMask = maskBrush;
                        }
                        else
                        {
                            clipMaskGroup.OpacityMask = maskBrush;
                        }
                    }

                    clipMaskGroup.Children.Add(drawing);
                    drawGroup.Children.Add(clipMaskGroup);
                }
                else
                {
                    drawGroup.Children.Add(drawing);
                }  
            }
            // If this is not the child of a "marker", then try rendering a marker...
            if (!string.Equals(parentNode.LocalName, SvgConstants.TagMarker))
            {
                RenderMarkers(renderer, styleElm, context);
            }

            // Register this drawing with the Drawing-Document...
            this.Rendered(drawGroup);
        }

        private void RenderPath(WpfDrawingRenderer renderer)
        {
            WpfDrawingContext context = renderer.Context;

            SvgRenderingHint hint = _svgElement.RenderingHint;
            if (hint != SvgRenderingHint.Shape || hint == SvgRenderingHint.Clipping)
            {
                return;
            }
            var parentNode = _svgElement.ParentNode;
            // We do not directly render the contents of the clip-path, unless specifically requested...
            if (string.Equals(parentNode.LocalName, SvgConstants.TagClipPath) &&
                !context.RenderingClipRegion)
            {
                return;
            }

            SvgStyleableElement styleElm = (SvgStyleableElement)_svgElement;

            //string sVisibility = styleElm.GetPropertyValue(CssConstants.PropVisibility);
            //string sDisplay    = styleElm.GetPropertyValue(CssConstants.PropDisplay);
            //if (string.Equals(sVisibility, CssConstants.ValHidden) || string.Equals(sDisplay, CssConstants.ValNone))
            //{
            //    return;
            //}

            DrawingGroup drawGroup = context.Peek();
            Debug.Assert(drawGroup != null);

            Geometry geometry = CreateGeometry(_svgElement, context.OptimizePath);

            string elementId = this.GetElementName();
            string elementClass = this.GetElementClass();

            GeometryDrawing drawing = null;

            if (geometry == null || geometry.IsEmpty())
            {
                return;
            }

            var bounds = geometry.Bounds;
            if (string.Equals(_svgElement.LocalName, SvgConstants.TagLine, StringComparison.Ordinal))
            {
                _isLineSegment = true;
            }
            else if (string.Equals(_svgElement.LocalName, SvgConstants.TagRect, StringComparison.Ordinal))
            {
                _isLineSegment = bounds.Width.Equals(0) || bounds.Height.Equals(0);
            }
            else if (string.Equals(_svgElement.LocalName, SvgConstants.TagPath, StringComparison.Ordinal))
            {
                _isLineSegment = bounds.Width.Equals(0) || bounds.Height.Equals(0);
            }

            context.UpdateBounds(geometry.Bounds);

//                SetClip(context);

            WpfSvgPaint fillPaint = new WpfSvgPaint(context, styleElm, CssConstants.PropFill);

//            string fileValue = styleElm.GetAttribute(CssConstants.PropFill);

            Brush brush = fillPaint.GetBrush(geometry, _setBrushOpacity);
            if (brush == null)
            {
                WpfSvgPaint fallbackPaint = fillPaint.WpfFallback;
                if (fallbackPaint != null)
                {
                    brush = fallbackPaint.GetBrush(geometry, _setBrushOpacity);
                }
            }
            bool isFillTransmable = fillPaint.IsFillTransformable;

            WpfSvgPaint strokePaint = new WpfSvgPaint(context, styleElm, CssConstants.PropStroke);
            Pen pen = strokePaint.GetPen(geometry, _setBrushOpacity);
            if (pen != null && pen.LineJoin == PenLineJoin.Miter && HasImmediateBacktracking(geometry))
            {
                pen.LineJoin = PenLineJoin.Bevel;
            }

            // By the SVG Specifications:
            // Keyword 'objectBoundingBox' should not be used when the geometry of the applicable 
            // element has no width or no height, such as the case of a horizontal or vertical line, 
            // even when the line has actual thickness when viewed due to having a non-zero stroke 
            // width since stroke width is ignored for bounding box calculations. When the geometry
            // of the applicable element has no width or height and 'objectBoundingBox' is specified, 
            // then the given effect (e.g., a gradient) will be ignored.
            if (pen != null && _isLineSegment && strokePaint.FillType == WpfFillType.Gradient)
            {
                WpfGradientFill gradientFill = (WpfGradientFill)strokePaint.PaintServer;
                if (gradientFill.IsUserSpace == false)
                {
                    bool invalidGrad = false;
                    if (string.Equals(_svgElement.LocalName, SvgConstants.TagLine, StringComparison.Ordinal))
                    {
                        LineGeometry lineGeometry = geometry as LineGeometry;
                        if (lineGeometry != null)
                        {
                            invalidGrad = SvgObject.IsEqual(lineGeometry.EndPoint.X, lineGeometry.StartPoint.X)
                                || SvgObject.IsEqual(lineGeometry.EndPoint.Y, lineGeometry.StartPoint.Y);
                        }
                    }
                    else
                    {
                        invalidGrad = true;
                    }
                    if (invalidGrad)
                    {
                        // Brush is not likely inherited, we need to support fallback too
                        WpfSvgPaint fallbackPaint = strokePaint.WpfFallback;
                        if (fallbackPaint != null)
                        {
                            pen.Brush = fallbackPaint.GetBrush(geometry, _setBrushOpacity);
                        }
                        else
                        {
                            var scopePaint = strokePaint.GetScopeStroke();
                            if (scopePaint != null)
                            {
                                if (scopePaint != strokePaint)
                                {
                                    pen.Brush = scopePaint.GetBrush(geometry, _setBrushOpacity);
                                }
                                else
                                {
                                    pen.Brush = null;
                                }
                            }
                            else
                            {
                                pen.Brush = null;
                            }
                        }
                    }
                }
            }

            if (_paintContext != null)
            {
                _paintContext.Fill   = fillPaint;
                _paintContext.Stroke = strokePaint;
                _paintContext.Tag    = geometry;
            }

            if (brush == null && pen == null)
            {
                WpfDrawingSettings settings = context.Settings;
                pen   = (Pen)settings[WpfDrawingSettings.PropertyNonePen];
                brush = (Brush)settings[WpfDrawingSettings.PropertyNoneBrush];
            }

            if (brush != null || pen != null)
            {
                Transform transform = this.Transform;
                if (transform != null && !transform.Value.IsIdentity)
                {
                    geometry.Transform = transform;
                    if (brush != null && isFillTransmable)
                    {
                        Transform brushTransform = brush.Transform;
                        if (brushTransform == null || brushTransform == Transform.Identity)
                        {
                            brush.Transform = transform;
                        }
                        else
                        {
                            TransformGroup groupTransform = new TransformGroup();
                            groupTransform.Children.Add(brushTransform);
                            groupTransform.Children.Add(transform);
                            brush.Transform = groupTransform;
                        }
                    }
                    if (pen != null && pen.Brush != null)
                    {
                        Transform brushTransform = pen.Brush.Transform;
                        if (brushTransform == null || brushTransform == Transform.Identity)
                        {
                            pen.Brush.Transform = transform;
                        }
                        else
                        {
                            TransformGroup groupTransform = new TransformGroup();
                            groupTransform.Children.Add(brushTransform);
                            groupTransform.Children.Add(transform);
                            pen.Brush.Transform = groupTransform;
                        }
                    }
                }
                else
                {
                    transform = null; // render any identity transform useless...
                }

                drawing = new GeometryDrawing(brush, pen, geometry);

                if (!string.IsNullOrWhiteSpace(elementId) && !context.IsRegisteredId(elementId))
                {
                    //SvgObject.SetName(drawing, elementId);

                    context.RegisterId(elementId);

                    if (context.IncludeRuntime)
                    {
                        SvgObject.SetId(drawing, elementId);
                    }
                }

                if (!string.IsNullOrWhiteSpace(elementClass) && context.IncludeRuntime)
                {
                    SvgObject.SetClass(drawing, elementClass);
                }

                Brush maskBrush   = this.Masking;
                Geometry clipGeom = this.ClipGeometry;
                if (clipGeom != null || maskBrush != null)
                {
                    //Geometry clipped = Geometry.Combine(geometry, clipGeom,
                    //    GeometryCombineMode.Exclude, null);

                    //if (clipped != null && !clipped.IsEmpty())
                    //{
                    //    geometry = clipped;
                    //}
                    DrawingGroup clipMaskGroup = new DrawingGroup();

                    Rect geometryBounds = geometry.Bounds;

                    if (clipGeom != null)
                    {   
                        clipMaskGroup.ClipGeometry = clipGeom;

                        SvgUnitType clipUnits = this.ClipUnits;
                        if (clipUnits == SvgUnitType.ObjectBoundingBox)
                        {
                            Rect drawingBounds = geometryBounds;

                            if (transform != null)
                            {
                                drawingBounds = transform.TransformBounds(drawingBounds);
                            }

                            TransformGroup transformGroup = new TransformGroup();

                            // Scale the clip region (at (0, 0)) and translate to the top-left corner of the target.
                            transformGroup.Children.Add(new ScaleTransform(drawingBounds.Width, drawingBounds.Height)); 
                            transformGroup.Children.Add(new TranslateTransform(drawingBounds.X, drawingBounds.Y));

                            clipGeom.Transform = transformGroup;
                        }
                        else
                        {   
                            if (transform != null)
                            {    
                                clipGeom.Transform = transform;
                            }
                        }
                    }
                    if (maskBrush != null)
                    {
                        DrawingBrush drawingBrush = maskBrush as DrawingBrush;
                        if (drawingBrush != null)
                        {
                            ConvertMaskDrawingColors(drawingBrush.Drawing);

                            SvgUnitType maskUnits = this.MaskUnits;
                            SvgUnitType maskContentUnits = this.MaskContentUnits;
                            if (maskUnits == SvgUnitType.ObjectBoundingBox)
                            {
                                Rect drawingBounds = geometryBounds;

                                if (transform != null)
                                {
                                    drawingBounds = transform.TransformBounds(drawingBounds);
                                }
                                if (maskContentUnits == SvgUnitType.ObjectBoundingBox)
                                {
                                    drawingBrush.Viewbox = new Rect(0, 0, 1, 1);
                                    drawingBrush.ViewboxUnits = BrushMappingMode.Absolute;

                                    drawingBrush.Viewport = drawingBounds;
                                    drawingBrush.ViewportUnits = BrushMappingMode.Absolute;

                                    drawingBrush.Stretch = Stretch.Fill;
                                    maskBrush.Transform = null;
                                }
                                else
                                {
                                    drawingBrush.Viewbox = drawingBounds;
                                    drawingBrush.ViewboxUnits = BrushMappingMode.Absolute;

                                    drawingBrush.Stretch = Stretch.Uniform;

                                    drawingBrush.Viewport = drawingBounds;
                                    drawingBrush.ViewportUnits = BrushMappingMode.Absolute;
                                }
                            }
                            else
                            {
                                if (transform != null)
                                {
                                    maskBrush.Transform = transform;
                                }
                            }

                            clipMaskGroup.OpacityMask = maskBrush;
                        }
                        //else
                        //{
                        //    clipMaskGroup.Opacity = 0;
                        //}
                    }

                    clipMaskGroup.Children.Add(drawing);
                    drawGroup.Children.Add(clipMaskGroup);
                }
                else
                {
                    drawGroup.Children.Add(drawing);
                }  
            }
            // If this is not the child of a "marker", then try rendering a marker...
            if (!string.Equals(parentNode.LocalName, SvgConstants.TagMarker))
            {
                RenderMarkers(renderer, styleElm, context);
            }

            // Register this drawing with the Drawing-Document...
            if (drawing != null)
            {
                this.Rendered(drawing);
            }
        }

        public override void AfterRender(WpfDrawingRenderer renderer)
        {
            WpfDrawingContext context = renderer.Context;
            if (_drawGroup != null)
            {
                context.Pop();

                if (_drawGroup.Children.Count == 0)
                {
                    DrawingGroup curGroup = _context.Peek();
                    if (curGroup != null)
                    {
                        curGroup.Children.Remove(_drawGroup);
                    }
                }
            }

            base.AfterRender(renderer);
        }

        //==========================================================================
        private static float AlphaComposition(Color color)
        {
            float luminance = (float)((0.2126 * color.ScR) + (0.7152 * color.ScG) + (0.0722 * color.ScB));
            if (luminance < 0f)
            {
                luminance = 0f;
            }
            else if (luminance > 1f)
            {
                luminance = 1f;
            }

            float perceptualLuminance = (float)Math.Pow(luminance, (1.0 / 2.2));
            float balancedLuminance = (float)((0.50 * luminance) + (0.50 * perceptualLuminance));

            float alpha = color.ScA * balancedLuminance;
            if (alpha < 0f)
            {
                alpha = 0f;
            }
            else if (alpha > 1f)
            {
                alpha = 1f;
            }

            return alpha;
        }

        private static float AlphaFromOpacity(Color color)
        {
            float alpha = color.ScA;
            if (alpha < 0f)
            {
                alpha = 0f;
            }
            else if (alpha > 1f)
            {
                alpha = 1f;
            }
            return alpha;
        }

        //==========================================================================
        private static float AlphaComposition(Brush brush)
        {
            float alphaValue = 1.0f;

            if (brush != null)
            {  
                if (brush is SolidColorBrush)
                {
                    float nextValue = AlphaComposition((brush as SolidColorBrush).Color);
                    if (nextValue > 0 && nextValue < 1)
                    {
                        alphaValue = nextValue;
                    }
                }
                else if (brush is GradientBrush)
                {
                    foreach (GradientStop gradient_stop in (brush as GradientBrush).GradientStops)
                    {
                        float nextValue = AlphaComposition(gradient_stop.Color);
                        if (nextValue > 0 && nextValue < 1)
                        {
                            alphaValue = nextValue;
                        }
                    }
                }
                //else if (brush is DrawingBrush)
                //{
                //    ConvertColors((brush as DrawingBrush).Drawing);
                //}
                else
                {
                    throw new NotSupportedException();
                }
            }

            return alphaValue;
        }

        //==========================================================================
        private static Color ConvertColor(Color color, bool useLuminanceAlpha)
        {
            float alpha = useLuminanceAlpha ? AlphaComposition(color) : AlphaFromOpacity(color);
            return Color.FromScRgb(alpha, color.ScR, color.ScG, color.ScB);
        }

        //==========================================================================
        private static void ConvertColors(Brush brush, bool useLuminanceAlpha)
        {
            if (brush != null)
            {
                SolidColorBrush solidBrush = null;
                GradientBrush gradientBrush = null;

                if (DynamicCast.Cast(brush, out solidBrush))
                {  
                    solidBrush.Color = ConvertColor(solidBrush.Color, useLuminanceAlpha);
                }
                else if (DynamicCast.Cast(brush, out gradientBrush))
                {
                    GradientStopCollection stopColl = gradientBrush.GradientStops;

                    foreach (GradientStop stop in stopColl)
                    {
                        stop.Color = ConvertColor(stop.Color, useLuminanceAlpha);
                    }
                }
                //else if (brush is DrawingBrush)
                //{
                //    ConvertColors((brush as DrawingBrush).Drawing);
                //}
                else
                {
                    throw new NotSupportedException();
                }
            }
        }

        private static void ConvertMaskDrawingColors(Drawing drawing)
        {
            if (drawing == null)
            {
                return;
            }

            DrawingGroup drawingGroup = drawing as DrawingGroup;
            if (drawingGroup != null)
            {
                DrawingCollection children = drawingGroup.Children;
                for (int i = 0; i < children.Count; i++)
                {
                    ConvertMaskDrawingColors(children[i]);
                }
                return;
            }

            GeometryDrawing geometryDrawing = drawing as GeometryDrawing;
            if (geometryDrawing != null)
            {
                if (geometryDrawing.Brush != null)
                {
                    ConvertColors(geometryDrawing.Brush, true);
                }
                if (geometryDrawing.Pen != null)
                {
                    ConvertColors(geometryDrawing.Pen.Brush, true);
                }
            }
        }

        private static bool HasImmediateBacktracking(Geometry geometry)
        {
            if (geometry == null)
            {
                return false;
            }

            PathGeometry pathGeometry = geometry as PathGeometry;
            if (pathGeometry == null)
            {
                pathGeometry = PathGeometry.CreateFromGeometry(geometry);
            }
            if (pathGeometry == null || pathGeometry.Figures == null || pathGeometry.Figures.Count == 0)
            {
                return false;
            }

            foreach (PathFigure figure in pathGeometry.Figures)
            {
                Point previousPoint = figure.StartPoint;
                Vector previousVector = new Vector();
                bool hasPreviousVector = false;

                foreach (PathSegment segment in figure.Segments)
                {
                    if (segment == null || !segment.IsStroked)
                    {
                        continue;
                    }

                    if (segment is LineSegment lineSegment)
                    {
                        Vector currentVector = lineSegment.Point - previousPoint;
                        if (IsImmediateBacktracking(previousVector, currentVector, hasPreviousVector))
                        {
                            return true;
                        }

                        hasPreviousVector = currentVector.LengthSquared > 1e-12;
                        previousVector = currentVector;
                        previousPoint = lineSegment.Point;
                    }
                    else if (segment is PolyLineSegment polyLineSegment)
                    {
                        foreach (Point currentPoint in polyLineSegment.Points)
                        {
                            Vector currentVector = currentPoint - previousPoint;
                            if (IsImmediateBacktracking(previousVector, currentVector, hasPreviousVector))
                            {
                                return true;
                            }

                            hasPreviousVector = currentVector.LengthSquared > 1e-12;
                            previousVector = currentVector;
                            previousPoint = currentPoint;
                        }
                    }
                    else if (segment is BezierSegment bezier)
                    {
                        Vector currentVector = bezier.Point3 - previousPoint;
                        hasPreviousVector = currentVector.LengthSquared > 1e-12;
                        previousVector = currentVector;
                        previousPoint = bezier.Point3;
                    }
                    else if (segment is QuadraticBezierSegment quadraticBezier)
                    {
                        Vector currentVector = quadraticBezier.Point2 - previousPoint;
                        hasPreviousVector = currentVector.LengthSquared > 1e-12;
                        previousVector = currentVector;
                        previousPoint = quadraticBezier.Point2;
                    }
                    else if (segment is ArcSegment arc)
                    {
                        Vector currentVector = arc.Point - previousPoint;
                        hasPreviousVector = currentVector.LengthSquared > 1e-12;
                        previousVector = currentVector;
                        previousPoint = arc.Point;
                    }
                }
            }

            return false;
        }

        private static bool IsImmediateBacktracking(Vector previousVector, Vector currentVector, bool hasPreviousVector)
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

        #endregion

        #region Protected Methods

        protected override void Initialize(SvgElement element)
        {
            base.Initialize(element);

            _drawGroup       = null;
            _isLineSegment   = false;
            _setBrushOpacity = false;
        }

        #endregion
    }
}
