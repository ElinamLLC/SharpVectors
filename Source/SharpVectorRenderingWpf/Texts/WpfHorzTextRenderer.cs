using System;
using System.Collections.Generic;
using System.IO;

using System.Windows;
using System.Windows.Media;

using SharpVectors.Dom.Svg;
using SharpVectors.Renderers.Wpf;

namespace SharpVectors.Renderers.Texts
{
    public sealed class WpfHorzTextRenderer : WpfTextRenderer
    {
        #region Private Fields

        private const double IdeographicBaselineOffsetRatio = 0.25;
        private static readonly Dictionary<string, double> HangingBaselineRatioCache =
            new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        private static readonly object HangingBaselineRatioCacheLock = new object();

        #endregion

        #region Constructors and Destructor

        public WpfHorzTextRenderer(SvgTextBaseElement textElement, WpfTextRendering textRendering)
            : base(textElement, textRendering)
        {
        }

        #endregion

        #region Public Methods

        public override void RenderText(SvgTextContentElement element, ref Point ctp,
            string text, double rotate, WpfTextPlacement placement)
        {
            // Allow single space or whitespace-only text (which represents spacing between words)
            // But reject completely empty strings
            if (string.IsNullOrEmpty(text))
                return;

            double emSize      = GetComputedFontSize(element);
            if (emSize <= 0)
                return;

            var fontFamilyInfo = GetTextFontFamilyInfo(element);

            WpfTextStringFormat stringFormat = GetTextStringFormat(element);
            string unicodeBidi = element.GetPropertyValue("unicode-bidi");
            bool hasGlyphPositions = placement != null && placement.HasPositions;
            bool hasCharacterSpacing = !string.IsNullOrWhiteSpace(element.GetAttribute("letter-spacing")) ||
                !string.IsNullOrWhiteSpace(element.GetAttribute("word-spacing"));
            bool useGlyphTextBuilderForBidiOverride =
                string.Equals(unicodeBidi, "bidi-override", StringComparison.OrdinalIgnoreCase) &&
                WpfBidiText.ContainsHebrew(text) && !hasGlyphPositions && !hasCharacterSpacing;

            if (fontFamilyInfo.FontFamilyType == WpfFontFamilyType.Svg ||
                fontFamilyInfo.FontFamilyType == WpfFontFamilyType.Private ||
                useGlyphTextBuilderForBidiOverride)
            {
                WpfTextTuple textInfo = new WpfTextTuple(fontFamilyInfo, emSize, stringFormat, element);
                this.RenderText(textInfo, ref ctp, text, rotate, placement);
                return;
            }

            FontFamily fontFamily   = fontFamilyInfo.Family;
            FontStyle fontStyle     = fontFamilyInfo.Style;
            FontWeight fontWeight   = fontFamilyInfo.Weight;
            FontStretch fontStretch = fontFamilyInfo.Stretch;

            // Fix the use of Postscript fonts...
            WpfFontFamilyVisitor fontFamilyVisitor = _context.FontFamilyVisitor;
            if (!string.IsNullOrWhiteSpace(_actualFontName) && fontFamilyVisitor != null)
            {
                WpfFontFamilyInfo familyInfo = fontFamilyVisitor.Visit(_actualFontName,
                    fontFamilyInfo, _context);
                if (familyInfo != null && !familyInfo.IsEmpty)
                {
                    fontFamily  = familyInfo.Family;
                    fontWeight  = familyInfo.Weight;
                    fontStyle   = familyInfo.Style;
                    fontStretch = familyInfo.Stretch;
                }
            }

            WpfSvgPaint fillPaint   = new WpfSvgPaint(_context, element, "fill");
            Brush textBrush = fillPaint.GetBrush();

            WpfSvgPaint strokePaint = new WpfSvgPaint(_context, element, "stroke");
            Pen textPen = strokePaint.GetPen();

            if (textBrush == null && textPen == null)
            {
                return;
            }
            bool isForcedPathMode = false; 
            if (textBrush == null)
            {
                // If here, then the pen is not null, and so the fill cannot be null.
                // We set this to transparent for stroke only text path...
                textBrush = Brushes.Transparent;
            }
            else
            {
                // WPF gradient fill does not work well on text, use geometry to render it
                isForcedPathMode = (fillPaint.FillType == WpfFillType.Gradient);
            }
            if (textPen != null)
            {
                textPen.LineJoin = PenLineJoin.Round; // Better for text rendering
                isForcedPathMode = true;
            }

            TextDecorationCollection textDecors = GetTextDecoration(element);
            TextAlignment alignment = GetWpfTextAlignment(stringFormat);

            bool hasWordSpacing  = false;
            string wordSpaceText = element.GetAttribute("word-spacing");
            double wordSpacing   = 0;
            if (!string.IsNullOrWhiteSpace(wordSpaceText) &&
                double.TryParse(wordSpaceText, out wordSpacing) && !wordSpacing.Equals(0))
            {
                hasWordSpacing = true;
            }

            bool hasLetterSpacing = false;
            string letterSpaceText = element.GetAttribute("letter-spacing");
            double letterSpacing = 0;
            if (!string.IsNullOrWhiteSpace(letterSpaceText) && 
                double.TryParse(letterSpaceText, out letterSpacing) && !letterSpacing.Equals(0))
            {
                hasLetterSpacing = true;
            }

            IList<WpfTextPosition> textPositions = null;
            int textPosCount = 0;
            if ((placement != null && placement.HasPositions))
            {
                textPositions   = placement.Positions;
                textPosCount    = textPositions.Count;
            }

            var typeFace = new Typeface(fontFamily, fontStyle, fontWeight, fontStretch);

            if ((hasLetterSpacing || hasWordSpacing || textPositions != null) &&
                !HasMultiplePositionedChunks(textPositions) &&
                alignment != TextAlignment.Left)
            {
#if DOTNET40 || DOTNET45 || DOTNET46
                FormattedText measuredText = new FormattedText(text, _context.CultureInfo,
                    stringFormat.Direction, typeFace, emSize, textBrush);
#else
                FormattedText measuredText = new FormattedText(text, _context.CultureInfo,
                    stringFormat.Direction, typeFace, emSize, textBrush, _context.PixelsPerDip);
#endif
                AdjustAnchorForCharacterSpacing(ref ctp, ref alignment,
                    measuredText.WidthIncludingTrailingWhitespace, text,
                    hasLetterSpacing, letterSpacing, hasWordSpacing, wordSpacing, textPositions);
            }

            //bool isRightToLeft = false;
            //var xmlLang = _textElement.XmlLang;
            //if (!string.IsNullOrWhiteSpace(xmlLang))
            //{
            //    if (string.Equals(xmlLang, "ar", StringComparison.OrdinalIgnoreCase)      // Arabic language
            //        || string.Equals(xmlLang, "he", StringComparison.OrdinalIgnoreCase))  // Hebrew language
            //    {
            //        isRightToLeft = true;
            //    }
            //}

            if (hasLetterSpacing || hasWordSpacing || textPositions != null)
            {
                for (int i = 0; i < text.Length; i++)
                {
                    var nextText = new string(text[i], 1);

#if DOTNET40 || DOTNET45 || DOTNET46
                    FormattedText formattedText = new FormattedText(nextText, 
                        _context.CultureInfo, stringFormat.Direction, typeFace, emSize, textBrush);
#else
                    FormattedText formattedText = new FormattedText(nextText, _context.CultureInfo,
                        stringFormat.Direction, typeFace, emSize, textBrush, _context.PixelsPerDip);
#endif

//                    formattedText.FlowDirection = isRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
                    formattedText.TextAlignment = alignment;
                    formattedText.Trimming      = stringFormat.Trimming;

                    if (textDecors != null && textDecors.Count != 0)
                    {
                        formattedText.SetTextDecorations(textDecors);
                    }

                    WpfTextPosition? textPosition = null;
                    if (textPositions != null && i < textPosCount)
                    {
                        textPosition = textPositions[i];
                    }

                    //float xCorrection = 0;
                    //if (alignment == TextAlignment.Left)
                    //    xCorrection = emSize * 1f / 6f;
                    //else if (alignment == TextAlignment.Right)
                    //    xCorrection = -emSize * 1f / 6f;

                    double yCorrection = formattedText.Baseline;

                    float rotateAngle = (float)rotate;
                    if (textPosition != null)
                    {
                        textPosition.Value.ApplyTo(ref ctp, ref rotateAngle);
                    }
                    Point textStart = ctp;

                    RotateTransform rotateAt = null;
                    if (!rotateAngle.Equals(0))
                    {
                        rotateAt = new RotateTransform(rotateAngle, textStart.X, textStart.Y);
                        _drawContext.PushTransform(rotateAt);
                    }

                    Point textPoint = new Point(textStart.X, textStart.Y - yCorrection);

                    if (_context.TextAsGeometry || isForcedPathMode)
                    {
                        //Geometry textGeometry = formattedText.BuildGeometry(textPoint);
                        Geometry textGeometry = null;
                        if (stringFormat.Dominant != DominantBaseline.Auto
                            && stringFormat.Dominant != DominantBaseline.Alphabetic)
                        {
                            textGeometry = this.BuildGeometryWithDominant(formattedText, textPoint, typeFace, emSize, stringFormat.Dominant);
                        }
                        else
                        {
                            textGeometry = ContainsBaselineAdjustedScript(text)
                                ? this.BuildGeometryWithScriptBaselineAdjustments(formattedText, textPoint,
                                    element, emSize)
                                : formattedText.BuildGeometry(textPoint);
                        }

                        if (textGeometry != null && !textGeometry.IsEmpty())
                        {
                            // Use paint-order aware drawing for stroke-first rendering support
                            this.DrawGeometryWithPaintOrder(element, textBrush, textPen, ExtractTextPathGeometry(textGeometry));

                            this.IsTextPath = true;
                        }
                        else
                        {
                            if (stringFormat.Dominant != DominantBaseline.Auto
                                && stringFormat.Dominant != DominantBaseline.Alphabetic)
                            {
                                this.RenderTextWithBaseline(_drawContext, formattedText, textPoint,
                                    typeFace, emSize, stringFormat.Dominant);
                            }
                            else
                            {
                                this.DrawTextWithScriptBaselineAdjustments(_drawContext, formattedText,
                                    textPoint, element, text, emSize);
                            }
                        }
                    }
                    else
                    {
                        if (stringFormat.Dominant != DominantBaseline.Auto
                            && stringFormat.Dominant != DominantBaseline.Alphabetic)
                        {
                            this.RenderTextWithBaseline(_drawContext, formattedText, textPoint,
                                typeFace, emSize, stringFormat.Dominant);
                        }
                        else
                        {
                            this.DrawTextWithScriptBaselineAdjustments(_drawContext, formattedText,
                                textPoint, element, text, emSize);
                        }
                    }

                    //float bboxWidth = (float)formattedText.Width;
                    double bboxWidth = formattedText.WidthIncludingTrailingWhitespace;
                    if (alignment == TextAlignment.Center)
                        bboxWidth /= 2f;
                    else if (alignment == TextAlignment.Right)
                        bboxWidth = 0;

                    //ctp.X += bboxWidth + emSize / 4 + spacing;
                    if (hasLetterSpacing)
                    {
                        ctp.X += bboxWidth + letterSpacing;
                    }
                    if (hasWordSpacing && char.IsWhiteSpace(text[i]))
                    {
                        if (hasLetterSpacing)
                        {
                            ctp.X += wordSpacing;
                        }
                        else
                        {
                            ctp.X += bboxWidth + wordSpacing;
                        }
                    }
                    else
                    {
                        if (!hasLetterSpacing)
                        {
                            ctp.X += bboxWidth;
                        }
                    }

                    if (rotateAt != null)
                    {
                        _drawContext.Pop();
                    }
                }
            }
            else
            {
#if DOTNET40 || DOTNET45 || DOTNET46
                FormattedText formattedText = new FormattedText(text, _context.CultureInfo,
                    stringFormat.Direction, typeFace, emSize, textBrush);
#else
                FormattedText formattedText = new FormattedText(text, _context.CultureInfo,
                    stringFormat.Direction, typeFace, emSize, textBrush, _context.PixelsPerDip);
#endif

                formattedText.TextAlignment = alignment;
                formattedText.Trimming      = stringFormat.Trimming;

//                formattedText.FlowDirection = isRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

                if (textDecors != null && textDecors.Count != 0)
                {
                    formattedText.SetTextDecorations(textDecors);
                }

                //float xCorrection = 0;
                //if (alignment == TextAlignment.Left)
                //    xCorrection = emSize * 1f / 6f;
                //else if (alignment == TextAlignment.Right)
                //    xCorrection = -emSize * 1f / 6f;

                double yCorrection = formattedText.Baseline;

                float rotateAngle = (float)rotate;
                Point textPoint = new Point(ctp.X, ctp.Y - yCorrection);

                RotateTransform rotateAt = null;
                if (!rotateAngle.Equals(0))
                {
                    rotateAt = new RotateTransform(rotateAngle, ctp.X, ctp.Y);
                    _drawContext.PushTransform(rotateAt);
                }

                if (_context.TextAsGeometry || isForcedPathMode)
                {
                    // Geometry textGeometry = formattedText.BuildGeometry(textPoint);
                    Geometry textGeometry = null;
                    if (stringFormat.Dominant != DominantBaseline.Auto
                        && stringFormat.Dominant != DominantBaseline.Alphabetic)
                    {
                        textGeometry = this.BuildGeometryWithDominant(formattedText, textPoint, typeFace, emSize, stringFormat.Dominant);
                    }
                    else
                    {
                        textGeometry = ContainsBaselineAdjustedScript(text)
                            ? this.BuildGeometryWithScriptBaselineAdjustments(formattedText, textPoint,
                                element, emSize)
                            : formattedText.BuildGeometry(textPoint);
                    }

                    if (textGeometry != null && !textGeometry.IsEmpty())
                    {
                        // Use paint-order aware drawing for stroke-first rendering support
                        this.DrawGeometryWithPaintOrder(element, textBrush, textPen, 
                            ExtractTextPathGeometry(textGeometry));

                        this.IsTextPath = true;
                    }
                    else
                    {
                        if (stringFormat.Dominant != DominantBaseline.Auto
                            && stringFormat.Dominant != DominantBaseline.Alphabetic)
                        {
                            this.RenderTextWithBaseline(_drawContext, formattedText, textPoint,
                                typeFace, emSize, stringFormat.Dominant);
                        }
                        else
                        {
                                this.DrawTextWithScriptBaselineAdjustments(_drawContext, formattedText,
                                textPoint, element, text, emSize);
                        }
                    }
                }
                else
                {
                    if (stringFormat.Dominant != DominantBaseline.Auto
                        && stringFormat.Dominant != DominantBaseline.Alphabetic)
                    {
                        this.RenderTextWithBaseline(_drawContext, formattedText, textPoint,
                            typeFace, emSize, stringFormat.Dominant);
                    }
                    else
                    {
                        this.DrawTextWithScriptBaselineAdjustments(_drawContext, formattedText,
                            textPoint, element, text, emSize);
                    }
                }

                //float bboxWidth = (float)formattedText.Width;
                double bboxWidth = formattedText.WidthIncludingTrailingWhitespace;
                if (alignment == TextAlignment.Center)
                {
                    bboxWidth /= 2f;
                }
                else if (alignment == TextAlignment.Right)
                {
                    bboxWidth = 0;
                }

                //ctp.X += bboxWidth + emSize / 4;
                ctp.X += bboxWidth;

                if (rotateAt != null)
                {
                    _drawContext.Pop();
                }
            }
        }

        public override void RenderTextRun(SvgTextContentElement element, ref Point ctp,
            string text, double rotate, WpfTextPlacement placement)
        {
            // Allow single space or whitespace-only text (which represents spacing between words)
            // But reject completely empty strings
            if (string.IsNullOrEmpty(text))
                return;

            double emSize      = GetComputedFontSize(element);
            if (emSize <= 0)
                return;

            var fontFamilyInfo = GetTextFontFamilyInfo(element);

            WpfTextStringFormat stringFormat = GetTextStringFormat(element);

            if (fontFamilyInfo.FontFamilyType == WpfFontFamilyType.Svg)
            {
                WpfTextTuple textInfo = new WpfTextTuple(fontFamilyInfo, emSize, stringFormat, element);
                this.RenderTextRun(textInfo, ref ctp, text, rotate, placement);
                return;
            }

            FontFamily fontFamily   = fontFamilyInfo.Family;
            FontStyle fontStyle     = fontFamilyInfo.Style;
            FontWeight fontWeight   = fontFamilyInfo.Weight;
            FontStretch fontStretch = fontFamilyInfo.Stretch;

            // Fix the use of Postscript fonts...
            WpfFontFamilyVisitor fontFamilyVisitor = _context.FontFamilyVisitor;
            if (!string.IsNullOrWhiteSpace(_actualFontName) && fontFamilyVisitor != null)
            {
                WpfFontFamilyInfo familyInfo = fontFamilyVisitor.Visit(_actualFontName,
                    fontFamilyInfo, _context);
                if (familyInfo != null && !familyInfo.IsEmpty)
                {
                    fontFamily  = familyInfo.Family;
                    fontWeight  = familyInfo.Weight;
                    fontStyle   = familyInfo.Style;
                    fontStretch = familyInfo.Stretch;
                }
            }

            WpfSvgPaint fillPaint = new WpfSvgPaint(_context, element, "fill");
            Brush textBrush = fillPaint.GetBrush();

            WpfSvgPaint strokePaint = new WpfSvgPaint(_context, element, "stroke");
            Pen textPen = strokePaint.GetPen();

            if (textBrush == null && textPen == null)
            {
                return;
            }
            bool isForcedPathMode = false;
            if (textBrush == null)
            {
                // If here, then the pen is not null, and so the fill cannot be null.
                // We set this to transparent for stroke only text path...
                textBrush = Brushes.Transparent;
            }
            else
            {
                // WPF gradient fill does not work well on text, use geometry to render it
                isForcedPathMode = (fillPaint.FillType == WpfFillType.Gradient);
            }
            if (textPen != null)
            {
                textPen.LineJoin = PenLineJoin.Round; // Better for text rendering
                isForcedPathMode = true;
            }

            TextDecorationCollection textDecors = GetTextDecoration(element);
            if (textDecors == null)
            {
                SvgTextBaseElement textElement = element.ParentNode as SvgTextBaseElement;

                if (textElement != null)
                {
                    textDecors = GetTextDecoration(textElement);
                }
            }

            TextAlignment alignment = GetWpfTextAlignment(stringFormat);

            bool hasWordSpacing  = false;
            string wordSpaceText = element.GetAttribute("word-spacing");
            double wordSpacing   = 0;
            if (!string.IsNullOrWhiteSpace(wordSpaceText) &&
                double.TryParse(wordSpaceText, out wordSpacing) && !wordSpacing.Equals(0))
            {
                hasWordSpacing = true;
            }

            bool hasLetterSpacing  = false;
            string letterSpaceText = element.GetAttribute("letter-spacing");
            double letterSpacing   = 0;
            if (!string.IsNullOrWhiteSpace(letterSpaceText) &&
                double.TryParse(letterSpaceText, out letterSpacing) && !letterSpacing.Equals(0))
            {
                hasLetterSpacing = true;
            }

            IList<WpfTextPosition> textPositions = null;
            int textPosCount = 0;
            if ((placement != null && placement.HasPositions))
            {
                textPositions   = placement.Positions;
                textPosCount    = textPositions.Count;
            }

            var typeFace = new Typeface(fontFamily, fontStyle, fontWeight, fontStretch);

            if (textPositions != null && textPositions.Count != 0)
            {
                if (textPositions.Count == text.Trim().Length) //TODO: Best way to handle this...
                {
                    text = text.Trim();
                }
            }

            if (hasLetterSpacing || hasWordSpacing || textPositions != null)
            {
                double spacing = Convert.ToDouble(letterSpacing);

                int startSpaces = 0;
                for (int i = 0; i < text.Length; i++)
                {
                    if (char.IsWhiteSpace(text[i]))
                    {
                        startSpaces++;
                    }
                    else
                    {
                        break;
                    }
                }

                int j = 0;

                string inputText = string.Empty;
                for (int i = 0; i < text.Length; i++)
                {
                    // Avoid rendering only spaces at the start of text run...
                    if (i == 0 && startSpaces != 0 && textPositions == null)
                    {
                        inputText = text.Substring(0, startSpaces + 1);
                        i += startSpaces;
                    }
                    else
                    {
                        inputText = new string(text[i], 1);
                    }

#if DOTNET40 || DOTNET45 || DOTNET46
                    FormattedText formattedText = new FormattedText(inputText,  _context.CultureInfo, 
                        stringFormat.Direction, typeFace, emSize, textBrush);
#else
                    FormattedText formattedText = new FormattedText(inputText, _context.CultureInfo,
                        stringFormat.Direction, typeFace, emSize, textBrush, _context.PixelsPerDip);
#endif

                    if (this.IsMeasuring)
                    {
                        this.AddTextWidth(ctp, formattedText.WidthIncludingTrailingWhitespace); 
                        continue;
                    }

                    formattedText.Trimming      = stringFormat.Trimming;
                    formattedText.TextAlignment = alignment;

                    if (textDecors != null && textDecors.Count != 0)
                    {
                        formattedText.SetTextDecorations(textDecors);
                    }

                    WpfTextPosition? textPosition = null;
                    if (textPositions != null && j < textPosCount)
                    {
                        textPosition = textPositions[j];
                    }

                    //float xCorrection = 0;
                    //if (alignment == TextAlignment.Left)
                    //    xCorrection = emSize * 1f / 6f;
                    //else if (alignment == TextAlignment.Right)
                    //    xCorrection = -emSize * 1f / 6f;

                    double yCorrection = formattedText.Baseline;

                    float rotateAngle = (float)rotate;
                    if (textPosition != null)
                    {
                        textPosition.Value.ApplyTo(ref ctp, ref rotateAngle);
                    }
                    Point textStart = ctp;

                    RotateTransform rotateAt = null;
                    if (!rotateAngle.Equals(0))
                    {
                        rotateAt = new RotateTransform(rotateAngle, textStart.X, textStart.Y);
                        _drawContext.PushTransform(rotateAt);
                    }

                    Point textPoint = new Point(ctp.X, ctp.Y - yCorrection);

                    if (isForcedPathMode || _context.TextAsGeometry)
                    {
                        //Geometry textGeometry = formattedText.BuildGeometry(textPoint);
                        Geometry textGeometry = null;
                        if (stringFormat.Dominant != DominantBaseline.Auto
                            && stringFormat.Dominant != DominantBaseline.Alphabetic)
                        {
                            textGeometry = this.BuildGeometryWithDominant(formattedText, textPoint, typeFace, emSize, stringFormat.Dominant);
                        }
                        else
                        {
                            textGeometry = ContainsBaselineAdjustedScript(text)
                                ? this.BuildGeometryWithScriptBaselineAdjustments(formattedText, textPoint,
                                    element, emSize)
                                : formattedText.BuildGeometry(textPoint);
                        }

                        if (textGeometry != null && !textGeometry.IsEmpty())
                        {
                            // Use paint-order aware drawing for stroke-first rendering support
                            this.DrawGeometryWithPaintOrder(element, textBrush, textPen,
                                ExtractTextPathGeometry(textGeometry));

                            this.IsTextPath = true;
                        }
                        else
                        {
                            if (stringFormat.Dominant != DominantBaseline.Auto
                                && stringFormat.Dominant != DominantBaseline.Alphabetic)
                            {
                                this.RenderTextWithBaseline(_drawContext, formattedText, textPoint,
                                    typeFace, emSize, stringFormat.Dominant);
                            }
                            else
                            {
                                this.DrawTextWithScriptBaselineAdjustments(_drawContext, formattedText,
                                    textPoint, element, text, emSize);
                            }
                        }
                    }
                    else
                    {
                        if (stringFormat.Dominant != DominantBaseline.Auto
                            && stringFormat.Dominant != DominantBaseline.Alphabetic)
                        {
                            this.RenderTextWithBaseline(_drawContext, formattedText, textPoint,
                                typeFace, emSize, stringFormat.Dominant);
                        }
                        else
                        {
                            this.DrawTextWithScriptBaselineAdjustments(_drawContext, formattedText,
                                textPoint, element, text, emSize);
                        }
                    }

                    //float bboxWidth = (float)formattedText.Width;
                    double bboxWidth = formattedText.WidthIncludingTrailingWhitespace;
                    if (alignment == TextAlignment.Center)
                        bboxWidth /= 2f;
                    else if (alignment == TextAlignment.Right)
                        bboxWidth = 0;

                    //ctp.X += bboxWidth + emSize / 4 + spacing;
                    if (hasLetterSpacing)
                    {
                        ctp.X += bboxWidth + letterSpacing;
                    }
                    if (hasWordSpacing && char.IsWhiteSpace(text[i]))
                    {
                        if (hasLetterSpacing)
                        {
                            ctp.X += wordSpacing;
                        }
                        else
                        {
                            ctp.X += bboxWidth + wordSpacing;
                        }
                    }
                    else
                    {
                        if (!hasLetterSpacing)
                        {
                            ctp.X += bboxWidth;
                        }
                    }

                    if (rotateAt != null)
                    {
                        _drawContext.Pop();
                    }
                    j++;
                }
            }
            else
            {
#if DOTNET40 || DOTNET45 || DOTNET46
                FormattedText formattedText = new FormattedText(text, _context.CultureInfo,
                    stringFormat.Direction, typeFace,  emSize, textBrush);
#else
                FormattedText formattedText = new FormattedText(text, _context.CultureInfo,
                    stringFormat.Direction, typeFace, emSize, textBrush, _context.PixelsPerDip);
#endif

                if (this.IsMeasuring)
                {
                    this.AddTextWidth(ctp, formattedText.WidthIncludingTrailingWhitespace);  
                    return;
                }

                var textContext = this.TextContext;
                if (textContext != null && textContext.IsPositionChanged(element) == false)
                {
                    if (alignment == TextAlignment.Center && this.TextWidth > 0)
                    {
                        alignment = TextAlignment.Left;
                    }
                }

                formattedText.TextAlignment = alignment;
                formattedText.Trimming      = stringFormat.Trimming;

                if (textDecors != null && textDecors.Count != 0)
                {
                    formattedText.SetTextDecorations(textDecors);
                }

                //float xCorrection = 0;
                //if (alignment == TextAlignment.Left)
                //    xCorrection = emSize * 1f / 6f;
                //else if (alignment == TextAlignment.Right)
                //    xCorrection = -emSize * 1f / 6f;

                double yCorrection = formattedText.Baseline;

                float rotateAngle  = (float)rotate;
                Point textPoint    = new Point(ctp.X, ctp.Y - yCorrection);

                RotateTransform rotateAt = null;
                if (!rotateAngle.Equals(0))
                {
                    rotateAt = new RotateTransform(rotateAngle, ctp.X, ctp.Y);
                    _drawContext.PushTransform(rotateAt);
                }

                if (isForcedPathMode || _context.TextAsGeometry)
                {
                    // Geometry textGeometry = formattedText.BuildGeometry(textPoint);
                    Geometry textGeometry = null;
                    if (stringFormat.Dominant != DominantBaseline.Auto
                        && stringFormat.Dominant != DominantBaseline.Alphabetic)
                    {
                        textGeometry = this.BuildGeometryWithDominant(formattedText, textPoint, typeFace, emSize, stringFormat.Dominant);
                    }
                    else
                    {
                        textGeometry = ContainsBaselineAdjustedScript(text)
                            ? this.BuildGeometryWithScriptBaselineAdjustments(formattedText, textPoint,
                                element, emSize)
                            : formattedText.BuildGeometry(textPoint);
                    }

                    if (textGeometry != null && !textGeometry.IsEmpty())
                    {
                        // Use paint-order aware drawing for stroke-first rendering support
                        this.DrawGeometryWithPaintOrder(element, textBrush, textPen,
                            ExtractTextPathGeometry(textGeometry));

                        this.IsTextPath = true;
                    }
                    else
                    {
                        if (stringFormat.Dominant != DominantBaseline.Auto
                            && stringFormat.Dominant != DominantBaseline.Alphabetic)
                        {
                            this.RenderTextWithBaseline(_drawContext, formattedText, textPoint,
                                typeFace, emSize, stringFormat.Dominant);
                        }
                        else
                        {
                                this.DrawTextWithScriptBaselineAdjustments(_drawContext, formattedText,
                                textPoint, element, text, emSize);
                        }
                    }
                }
                else
                {
                    if (stringFormat.Dominant != DominantBaseline.Auto
                        && stringFormat.Dominant != DominantBaseline.Alphabetic)
                    {
                        this.RenderTextWithBaseline(_drawContext, formattedText, textPoint,
                            typeFace, emSize, stringFormat.Dominant);
                    }
                    else
                    {
                        this.DrawTextWithScriptBaselineAdjustments(_drawContext, formattedText,
                            textPoint, element, text, emSize);
                    }
                }

                //float bboxWidth = (float)formattedText.Width;
                double bboxWidth = formattedText.WidthIncludingTrailingWhitespace;
                if (alignment == TextAlignment.Center)
                    bboxWidth /= 2f;
                else if (alignment == TextAlignment.Right)
                    bboxWidth = 0;

                //ctp.X += bboxWidth + emSize / 4;
                ctp.X += bboxWidth;

                if (rotateAt != null)
                {
                    _drawContext.Pop();
                }
            }
        }

        public double GetTextLengthScale(SvgTextContentElement element, string text)
        {
            if (element == null || string.IsNullOrEmpty(text) ||
                element.LengthAdjust.AnimVal != (ushort)SvgLengthAdjust.SpacingAndGlyphs)
            {
                return 1;
            }

            ISvgAnimatedLength textLength = element.TextLength;
            if (textLength == null || textLength.AnimVal == null || textLength.AnimVal.Value <= 0)
            {
                return 1;
            }

            double fontSize = GetComputedFontSize(element);
            if (fontSize <= 0)
            {
                return 1;
            }

            WpfTextBuilder textBuilder = WpfTextBuilder.Create(
                GetTextFontFamilyInfo(element), this.TextCulture, fontSize);
            double naturalLength = textBuilder.MeasureText(element, text).Width;
            if (naturalLength <= 0 || double.IsNaN(naturalLength) || double.IsInfinity(naturalLength))
            {
                return 1;
            }

            double scale = textLength.AnimVal.Value / naturalLength;
            return double.IsNaN(scale) || double.IsInfinity(scale) || scale <= 0 ? 1 : scale;
        }

        public double GetTextLengthSpacing(SvgTextContentElement element, string text)
        {
            if (element == null || string.IsNullOrEmpty(text) || text.Length < 2 ||
                element.LengthAdjust.AnimVal == (ushort)SvgLengthAdjust.SpacingAndGlyphs)
            {
                return 0;
            }

            ISvgAnimatedLength textLength = element.TextLength;
            if (textLength == null || textLength.AnimVal == null || textLength.AnimVal.Value <= 0)
            {
                return 0;
            }

            double fontSize = GetComputedFontSize(element);
            if (fontSize <= 0)
            {
                return 0;
            }

            WpfTextBuilder textBuilder = WpfTextBuilder.Create(
                GetTextFontFamilyInfo(element), this.TextCulture, fontSize);
            double naturalLength = textBuilder.MeasureText(element, text).Width;
            if (naturalLength <= 0 || double.IsNaN(naturalLength) || double.IsInfinity(naturalLength))
            {
                return 0;
            }

            double spacing = (textLength.AnimVal.Value - naturalLength) / (text.Length - 1);
            return double.IsNaN(spacing) || double.IsInfinity(spacing) ? 0 : spacing;
        }

        private static bool HasMultiplePositionedChunks(IList<WpfTextPosition> positions)
        {
            if (positions == null)
            {
                return false;
            }

            for (int i = 1; i < positions.Count; i++)
            {
                if (positions[i].HasX || positions[i].HasY)
                {
                    return true;
                }
            }

            return false;
        }

        private static TextAlignment GetWpfTextAlignment(WpfTextStringFormat stringFormat)
        {
            TextAlignment alignment = stringFormat.Alignment;
            if (stringFormat.Direction == FlowDirection.RightToLeft)
            {
                if (alignment == TextAlignment.Left)
                {
                    return TextAlignment.Right;
                }
                if (alignment == TextAlignment.Right)
                {
                    return TextAlignment.Left;
                }
            }

            return alignment;
        }

        private static void AdjustAnchorForCharacterSpacing(ref Point ctp,
            ref TextAlignment alignment, double textWidth, string text,
            bool hasLetterSpacing, double letterSpacing, bool hasWordSpacing, double wordSpacing,
            IList<WpfTextPosition> positions)
        {
            if (string.IsNullOrEmpty(text) || alignment == TextAlignment.Left)
            {
                return;
            }

            if (hasLetterSpacing)
            {
                textWidth += Math.Max(0, text.Length - 1) * letterSpacing;
            }
            if (hasWordSpacing)
            {
                for (int i = 0; i < text.Length; i++)
                {
                    if (char.IsWhiteSpace(text[i]))
                    {
                        textWidth += wordSpacing;
                    }
                }
            }
            if (double.IsNaN(textWidth) || double.IsInfinity(textWidth))
            {
                return;
            }

            double offset;
            if (alignment == TextAlignment.Center)
            {
                offset = textWidth / 2;
            }
            else
            {
                offset = textWidth;
            }

            if (positions != null && positions.Count > 0 && positions[0].HasX)
            {
                WpfTextPosition firstPosition = positions[0];
                Point location = firstPosition.Location;
                location.X -= offset;
                firstPosition.Location = location;
                positions[0] = firstPosition;
            }
            else
            {
                ctp.X -= offset;
            }

            alignment = TextAlignment.Left;
        }

        #endregion

        #region Private Methods

        private void DrawTextWithScriptBaselineAdjustments(DrawingContext drawingContext,
            FormattedText formattedText, Point origin, SvgTextContentElement element, string text,
            double fontSize)
        {
            if (!ContainsBaselineAdjustedScript(text))
            {
                drawingContext.DrawText(formattedText, origin);
                return;
            }

            var drawing = new DrawingGroup();
            using (DrawingContext textContext = drawing.Open())
            {
                textContext.DrawText(formattedText, origin);
            }

            double referenceFontSize = GetBaselineReferenceFontSize(element, fontSize);
            double alphabeticBaseline = origin.Y + formattedText.Baseline;
            ApplyScriptBaselineAdjustments(drawing, alphabeticBaseline, referenceFontSize);
            drawingContext.DrawDrawing(drawing);
        }

        private Geometry BuildGeometryWithScriptBaselineAdjustments(FormattedText formattedText, Point origin,
            SvgTextContentElement element, double fontSize)
        {
            var drawing = new DrawingGroup();
            using (DrawingContext textContext = drawing.Open())
            {
                textContext.DrawText(formattedText, origin);
            }

            double referenceFontSize = GetBaselineReferenceFontSize(element, fontSize);
            double alphabeticBaseline = origin.Y + formattedText.Baseline;
            var geometry = new GeometryGroup();
            AddScriptBaselineGeometry(drawing, geometry, alphabeticBaseline, referenceFontSize);

            return geometry.Children.Count == 0 ? formattedText.BuildGeometry(origin) : geometry;
        }

        private static void AddScriptBaselineGeometry(Drawing drawing, GeometryGroup geometry,
            double alphabeticBaseline, double referenceFontSize)
        {
            GlyphRunDrawing glyphDrawing = drawing as GlyphRunDrawing;
            if (glyphDrawing != null)
            {
                GlyphRun glyphRun = glyphDrawing.GlyphRun;
                Geometry glyphGeometry = glyphRun.BuildGeometry();
                Rect geometryBounds = glyphGeometry.Bounds;
                if (!geometryBounds.IsEmpty)
                {
                    double targetBaseline = 0;
                    double glyphAnchor = 0;
                    bool adjustGeometry = false;
                    if (IsDevanagariRun(glyphRun))
                    {
                        targetBaseline = alphabeticBaseline -
                            GetHangingBaselineRatio(glyphRun.GlyphTypeface) * referenceFontSize;
                        glyphAnchor = geometryBounds.Top;
                        adjustGeometry = true;
                    }
                    else if (IsIdeographicRun(glyphRun) && HasUnavailableBaselineMetrics(glyphRun.GlyphTypeface))
                    {
                        targetBaseline = alphabeticBaseline +
                            IdeographicBaselineOffsetRatio * referenceFontSize;
                        glyphAnchor = geometryBounds.Bottom;
                        adjustGeometry = true;
                    }
                    else if (IsLatinRun(glyphRun) && HasUnavailableBaselineMetrics(glyphRun.GlyphTypeface) &&
                        geometryBounds.Bottom < alphabeticBaseline)
                    {
                        targetBaseline = alphabeticBaseline;
                        glyphAnchor = geometryBounds.Bottom;
                        adjustGeometry = true;
                    }

                    if (adjustGeometry)
                    {
                        glyphGeometry = new GeometryGroup
                        {
                            Transform = new TranslateTransform(0, targetBaseline - glyphAnchor),
                            Children = { glyphGeometry }
                        };
                    }
                }

                geometry.Children.Add(glyphGeometry);
                return;
            }

            DrawingGroup drawingGroup = drawing as DrawingGroup;
            if (drawingGroup != null)
            {
                var nestedGeometry = new GeometryGroup();
                foreach (Drawing child in drawingGroup.Children)
                {
                    AddScriptBaselineGeometry(child, nestedGeometry, alphabeticBaseline,
                        referenceFontSize);
                }

                if (nestedGeometry.Children.Count > 0)
                {
                    nestedGeometry.Transform = drawingGroup.Transform;
                    geometry.Children.Add(nestedGeometry);
                }
            }
        }

        private static double GetBaselineReferenceFontSize(SvgTextContentElement element,
            double fallbackFontSize)
        {
            SvgTextContentElement textElement = element;
            while (textElement != null && !string.Equals(textElement.LocalName, "text",
                StringComparison.OrdinalIgnoreCase))
            {
                textElement = textElement.ParentNode as SvgTextContentElement;
            }

            return textElement == null ? fallbackFontSize : GetComputedFontSize(textElement);
        }

        private static void ApplyScriptBaselineAdjustments(DrawingGroup drawing, double alphabeticBaseline,
            double referenceFontSize)
        {
            for (int i = 0; i < drawing.Children.Count; i++)
            {
                Drawing child = drawing.Children[i];
                GlyphRunDrawing glyphDrawing = child as GlyphRunDrawing;
                if (glyphDrawing != null)
                {
                    GlyphRun glyphRun = glyphDrawing.GlyphRun;
                    Rect inkBounds = glyphRun.ComputeInkBoundingBox();
                    if (!inkBounds.IsEmpty)
                    {
                        double targetBaseline;
                        double glyphAnchor;
                        if (IsDevanagariRun(glyphRun))
                        {
                            targetBaseline = alphabeticBaseline -
                                GetHangingBaselineRatio(glyphRun.GlyphTypeface) * referenceFontSize;
                            glyphAnchor = glyphRun.BaselineOrigin.Y + inkBounds.Top;
                        }
                        else if (IsIdeographicRun(glyphRun) && HasUnavailableBaselineMetrics(glyphRun.GlyphTypeface))
                        {
                            targetBaseline = alphabeticBaseline +
                                IdeographicBaselineOffsetRatio * referenceFontSize;
                            glyphAnchor = glyphRun.BaselineOrigin.Y + inkBounds.Bottom;
                        }
                        else if (IsLatinRun(glyphRun) && HasUnavailableBaselineMetrics(glyphRun.GlyphTypeface) &&
                            glyphRun.BaselineOrigin.Y + inkBounds.Bottom < alphabeticBaseline)
                        {
                            targetBaseline = alphabeticBaseline;
                            glyphAnchor = glyphRun.BaselineOrigin.Y + inkBounds.Bottom;
                        }
                        else
                        {
                            continue;
                        }

                        double verticalShift = targetBaseline - glyphAnchor;
                        if (Math.Abs(verticalShift) > 0.01)
                        {
                            var shiftedDrawing = new DrawingGroup
                            {
                                Transform = new TranslateTransform(0, verticalShift)
                            };
                            shiftedDrawing.Children.Add(child);
                            drawing.Children[i] = shiftedDrawing;
                        }
                    }
                }
                else
                {
                    DrawingGroup nestedGroup = child as DrawingGroup;
                    if (nestedGroup != null)
                    {
                        ApplyScriptBaselineAdjustments(nestedGroup, alphabeticBaseline, referenceFontSize);
                    }
                }
            }
        }

        private static bool ContainsBaselineAdjustedScript(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            for (int i = 0; i < text.Length; i++)
            {
                int codePoint = text[i];
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    codePoint = char.ConvertToUtf32(text[i], text[++i]);
                }

                if ((codePoint >= 0x0900 && codePoint <= 0x097F) || IsIdeographicCodePoint(codePoint))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsLatinRun(GlyphRun glyphRun)
        {
            IList<char> characters = glyphRun.Characters;
            if (characters == null || characters.Count == 0)
            {
                return false;
            }

            bool hasLatinLetter = false;
            for (int i = 0; i < characters.Count; i++)
            {
                char character = characters[i];
                if (char.IsHighSurrogate(character) && i + 1 < characters.Count &&
                    char.IsLowSurrogate(characters[i + 1]))
                {
                    return false;
                }

                if (char.IsLetter(character))
                {
                    if (character > '\u024F')
                    {
                        return false;
                    }
                    hasLatinLetter = true;
                }
                else if (!char.IsPunctuation(character) && !char.IsDigit(character) &&
                    !char.IsWhiteSpace(character))
                {
                    return false;
                }
            }

            return hasLatinLetter;
        }

        private static bool IsDevanagariRun(GlyphRun glyphRun)
        {
            IList<char> characters = glyphRun.Characters;
            if (characters == null || characters.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < characters.Count; i++)
            {
                char character = characters[i];
                if (character == '\u200C' || character == '\u200D' ||
                    (character >= '\uFE00' && character <= '\uFE0F'))
                {
                    continue;
                }
                if (character < '\u0900' || character > '\u097F')
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsIdeographicRun(GlyphRun glyphRun)
        {
            IList<char> characters = glyphRun.Characters;
            if (characters == null || characters.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < characters.Count; i++)
            {
                int codePoint = characters[i];
                if (char.IsHighSurrogate(characters[i]) && i + 1 < characters.Count &&
                    char.IsLowSurrogate(characters[i + 1]))
                {
                    codePoint = char.ConvertToUtf32(characters[i], characters[++i]);
                }

                if (codePoint == 0x200C || codePoint == 0x200D ||
                    (codePoint >= 0xFE00 && codePoint <= 0xFE0F) ||
                    (codePoint >= 0xE0100 && codePoint <= 0xE01EF))
                {
                    continue;
                }
                if (!IsIdeographicCodePoint(codePoint))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsIdeographicCodePoint(int codePoint)
        {
            return (codePoint >= 0x2E80 && codePoint <= 0x2FFF) ||
                (codePoint >= 0x3000 && codePoint <= 0x303F) ||
                (codePoint >= 0x3400 && codePoint <= 0x4DBF) ||
                (codePoint >= 0x4E00 && codePoint <= 0x9FFF) ||
                (codePoint >= 0xF900 && codePoint <= 0xFAFF) ||
                (codePoint >= 0x20000 && codePoint <= 0x2FA1F) ||
                (codePoint >= 0x30000 && codePoint <= 0x3134F);
        }

        private static bool HasUnavailableBaselineMetrics(GlyphTypeface glyphTypeface)
        {
            return glyphTypeface.Baseline.Equals(1.0) && glyphTypeface.Height.Equals(1.0);
        }

        private static double GetHangingBaselineRatio(GlyphTypeface glyphTypeface)
        {
            string fontUri = glyphTypeface.FontUri == null ? string.Empty :
                glyphTypeface.FontUri.AbsoluteUri;
            lock (HangingBaselineRatioCacheLock)
            {
                double cachedRatio;
                if (HangingBaselineRatioCache.TryGetValue(fontUri, out cachedRatio))
                {
                    return cachedRatio;
                }
            }

            double ratio;
            if (!TryReadOpenTypeHangingBaselineRatio(glyphTypeface, out ratio))
            {
                ratio = (glyphTypeface.XHeight + glyphTypeface.CapsHeight) / 2.0;
                if (double.IsNaN(ratio) || double.IsInfinity(ratio) || ratio <= 0 || ratio >= 1.5)
                {
                    ratio = 0.6;
                }
            }

            lock (HangingBaselineRatioCacheLock)
            {
                HangingBaselineRatioCache[fontUri] = ratio;
            }

            return ratio;
        }

        private static bool TryReadOpenTypeHangingBaselineRatio(GlyphTypeface glyphTypeface,
            out double ratio)
        {
            ratio = 0;
            Uri fontUri = glyphTypeface.FontUri;
            if (fontUri == null || !fontUri.IsFile ||
                !glyphTypeface.Baseline.Equals(1.0) || !glyphTypeface.Height.Equals(1.0))
            {
                return false;
            }

            string fontPath = fontUri.LocalPath;
            if (!string.Equals(Path.GetExtension(fontPath), ".otf", StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(fontPath))
            {
                return false;
            }

            try
            {
                using (var stream = new FileStream(fontPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new BinaryReader(stream))
                {
                    if (stream.Length < 12)
                    {
                        return false;
                    }

                    uint signature = ReadUInt32BigEndian(reader);
                    if (signature != 0x00010000 && signature != 0x4F54544F)
                    {
                        return false;
                    }

                    stream.Position = 4;
                    ushort tableCount = ReadUInt16BigEndian(reader);
                    if (tableCount == 0 || tableCount > 4096)
                    {
                        return false;
                    }

                    stream.Position = 12;
                    long os2Offset = -1;
                    uint os2Length = 0;
                    long headOffset = -1;
                    uint headLength = 0;
                    for (int i = 0; i < tableCount; i++)
                    {
                        uint tag = ReadUInt32BigEndian(reader);
                        ReadUInt32BigEndian(reader);
                        uint tableOffset = ReadUInt32BigEndian(reader);
                        uint tableLength = ReadUInt32BigEndian(reader);
                        if (tag == 0x4F532F32)
                        {
                            os2Offset = tableOffset;
                            os2Length = tableLength;
                        }
                        else if (tag == 0x68656164)
                        {
                            headOffset = tableOffset;
                            headLength = tableLength;
                        }
                    }

                    if (os2Offset < 0 || os2Length < 74 || os2Offset + os2Length > stream.Length ||
                        headOffset < 0 || headLength < 20 || headOffset + headLength > stream.Length)
                    {
                        return false;
                    }

                    stream.Position = headOffset + 18;
                    ushort unitsPerEm = ReadUInt16BigEndian(reader);
                    if (unitsPerEm == 0)
                    {
                        return false;
                    }

                    stream.Position = os2Offset + 68;
                    short ascender = ReadInt16BigEndian(reader);
                    ReadInt16BigEndian(reader);
                    short lineGap = ReadInt16BigEndian(reader);

                    ratio = (ascender + lineGap) / (double)unitsPerEm;
                    return ratio > 0 && ratio < 1.5;
                }
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static ushort ReadUInt16BigEndian(BinaryReader reader)
        {
            return (ushort)((reader.ReadByte() << 8) | reader.ReadByte());
        }

        private static short ReadInt16BigEndian(BinaryReader reader)
        {
            return unchecked((short)ReadUInt16BigEndian(reader));
        }

        private static uint ReadUInt32BigEndian(BinaryReader reader)
        {
            return ((uint)reader.ReadByte() << 24) | ((uint)reader.ReadByte() << 16) |
                ((uint)reader.ReadByte() << 8) | reader.ReadByte();
        }

        /// <summary>
        /// Draws a FormattedText object at a specified point, with a calculated
        /// vertical offset to simulate CSS dominant-baseline behavior.
        /// </summary>
        private void RenderTextWithBaseline(DrawingContext drawingContext, FormattedText formattedText,
            Point origin, Typeface typeface, double fontSize, DominantBaseline baseline)
        {
            double yOffset = 0;

            // CORRECTED: Access metrics from the Typeface.FontFamily properties.
            // These are ratios, so we multiply by font size.
            double baselineRatio = typeface.FontFamily.Baseline;
            double lineSpacingRatio = typeface.FontFamily.LineSpacing;

            double ascent = baselineRatio * fontSize;
            double descent = (lineSpacingRatio - baselineRatio) * fontSize;
            double lineSpacing = lineSpacingRatio * fontSize;

            switch (baseline)
            {
                case DominantBaseline.Auto:
                case DominantBaseline.Alphabetic:
                    yOffset = 0;
                    break;
                case DominantBaseline.Middle:
                    yOffset = ascent - (lineSpacing / 2.0);
                    break;
                case DominantBaseline.Central:
                    yOffset = (ascent - descent) / 2.0;
                    break;
                case DominantBaseline.Hanging:
                    yOffset = ascent;
                    break;
                case DominantBaseline.Ideographic:
                    yOffset = 0;
                    break;
                case DominantBaseline.Mathematical:
                    yOffset = (ascent - descent) / 2.0;
                    break;
                case DominantBaseline.TextBeforeEdge:
                    yOffset = ascent;
                    break;
                case DominantBaseline.TextAfterEdge:
                    yOffset = -descent;
                    break;
                default:
                    yOffset = 0;
                    break;
            }

            drawingContext.PushTransform(new TranslateTransform(origin.X, origin.Y + yOffset));
            drawingContext.DrawText(formattedText, new Point(0, 0));
            drawingContext.Pop();
        }

        /// <summary>
        /// Builds the Geometry for a FormattedText object and transforms it to its
        /// final position, including dominant-baseline adjustments.
        /// </summary>
        /// <param name="formattedText">The FormattedText object to build the geometry for.</param>
        /// <param name="origin">The desired origin (x,y) of the text.</param>
        /// <param name="typeface">The Typeface of the formatted text.</param>
        /// <param name="fontSize">The font size of the formatted text.</param>
        /// <param name="baseline">The dominant-baseline for the text alignment.</param>
        /// <returns>A Geometry object representing the text, correctly positioned.</returns>
        private Geometry BuildGeometryWithDominant(FormattedText formattedText, Point origin,
            Typeface typeface, double fontSize, DominantBaseline baseline)
        {
            // First, get the y-offset for the dominant-baseline.
            double yOffset = CalculateBaselineOffset(typeface, fontSize, baseline);

            // Now, build the geometry using the text's natural origin (0,0).
            // This is the geometry of the un-positioned text block.
            Geometry textGeometry = formattedText.BuildGeometry(new Point(0, 0));

            // Since FormattedText.BuildGeometry() returns a frozen geometry, we cannot
            // directly set its Transform property. Instead, we use a GeometryGroup
            // to wrap the geometry and apply the transform to the group.
            GeometryGroup group = new GeometryGroup();
            group.Children.Add(textGeometry);

            // Apply the translation transform for positioning and baseline adjustment.
            group.Transform = new TranslateTransform(origin.X, origin.Y + yOffset);

            return group;
        }

        /// <summary>
        /// Helper to calculate the y-offset for a given dominant-baseline.
        /// </summary>
        private static double CalculateBaselineOffset(Typeface typeface, double fontSize, DominantBaseline baseline)
        {
            double yOffset = 0;

            double baselineRatio = typeface.FontFamily.Baseline;
            double lineSpacingRatio = typeface.FontFamily.LineSpacing;

            double ascent = baselineRatio * fontSize;
            double descent = (lineSpacingRatio - baselineRatio) * fontSize;
            double lineSpacing = lineSpacingRatio * fontSize;

            switch (baseline)
            {
                case DominantBaseline.Auto:
                case DominantBaseline.Alphabetic:
                    yOffset = 0;
                    break;
                case DominantBaseline.Middle:
                    yOffset = ascent - (lineSpacing / 2.0);
                    break;
                case DominantBaseline.Central:
                    yOffset = (ascent - descent) / 2.0;
                    break;
                case DominantBaseline.Hanging:
                    yOffset = ascent;
                    break;
                case DominantBaseline.Ideographic:
                    yOffset = 0;
                    break;
                case DominantBaseline.Mathematical:
                    yOffset = (ascent - descent) / 2.0;
                    break;
                case DominantBaseline.TextBeforeEdge:
                    yOffset = ascent;
                    break;
                case DominantBaseline.TextAfterEdge:
                    yOffset = -descent;
                    break;
                default:
                    yOffset = 0;
                    break;
            }

            return yOffset;
        }


        private void RenderText(WpfTextTuple textInfo, ref Point ctp, string text, double rotate, WpfTextPlacement placement)
        {
            if (string.IsNullOrEmpty(text))
                return;

            WpfFontFamilyInfo familyInfo     = textInfo.Item1;
            double emSize                    = textInfo.Item2;
            WpfTextStringFormat stringFormat = textInfo.Item3;
            SvgTextContentElement element    = textInfo.Item4;

            FontFamily fontFamily  = familyInfo.Family;
            FontWeight   fontWeight = familyInfo.Weight;
            FontStyle fontStyle     = familyInfo.Style;
            FontStretch fontStretch = familyInfo.Stretch;

            WpfSvgPaint fillPaint   = new WpfSvgPaint(_context, element, "fill");
            Brush textBrush = fillPaint.GetBrush();

            WpfSvgPaint strokePaint = new WpfSvgPaint(_context, element, "stroke");
            Pen textPen = strokePaint.GetPen();

            if (textBrush == null && textPen == null)
            {
                return;
            }
            if (textBrush == null)
            {
                // If here, then the pen is not null, and so the fill cannot be null.
                // We set this to transparent for stroke only text path...
                textBrush = Brushes.Transparent;
            }
            if (textPen != null)
            {
                textPen.LineJoin   = PenLineJoin.Miter; // Better for text rendering
                textPen.MiterLimit = 1;
            }

            TextDecorationCollection textDecors = GetTextDecoration(element);
            TextAlignment alignment = stringFormat.Alignment;

            bool hasWordSpacing  = false;
            string wordSpaceText = element.GetAttribute("word-spacing");
            double wordSpacing   = 0;
            if (!string.IsNullOrWhiteSpace(wordSpaceText) &&
                double.TryParse(wordSpaceText, out wordSpacing) && !wordSpacing.Equals(0))
            {
                hasWordSpacing = true;
            }

            bool hasLetterSpacing = false;
            string letterSpaceText = element.GetAttribute("letter-spacing");
            double letterSpacing = 0;
            if (!string.IsNullOrWhiteSpace(letterSpaceText) && 
                double.TryParse(letterSpaceText, out letterSpacing) && !letterSpacing.Equals(0))
            {
                hasLetterSpacing = true;
            }

            IList<WpfTextPosition> textPositions = null;
            int textPosCount = 0;
            if ((placement != null && placement.HasPositions))
            {
                textPositions   = placement.Positions;
                textPosCount    = textPositions.Count;
            }

            WpfTextBuilder textBuilder = WpfTextBuilder.Create(familyInfo, this.TextCulture, emSize);
            this.IsTextPath = true;

            if (hasLetterSpacing || hasWordSpacing || textPositions != null)
            {
                if (!HasMultiplePositionedChunks(textPositions) && alignment != TextAlignment.Left)
                {
                    textBuilder.TextAlignment = TextAlignment.Left;
                    double textWidth = textBuilder.MeasureText(element, text).Width;
                    AdjustAnchorForCharacterSpacing(ref ctp, ref alignment, textWidth, text,
                        hasLetterSpacing, letterSpacing, hasWordSpacing, wordSpacing, textPositions);
                }

                for (int i = 0; i < text.Length; i++)
                {
                    var nextText = new string(text[i], 1);

                    textBuilder.TextAlignment = alignment;
                    textBuilder.Trimming      = stringFormat.Trimming;

                    if (textDecors != null && textDecors.Count != 0)
                    {
                        textBuilder.TextDecorations = textDecors;
                    }

                    WpfTextPosition? textPosition = null;
                    if (textPositions != null && i < textPosCount)
                    {
                        textPosition = textPositions[i];
                    }

                    //float xCorrection = 0;
                    //if (alignment == TextAlignment.Left)
                    //    xCorrection = emSize * 1f / 6f;
                    //else if (alignment == TextAlignment.Right)
                    //    xCorrection = -emSize * 1f / 6f;

                    double yCorrection = textBuilder.Baseline;

                    float rotateAngle = (float)rotate;
                    if (textPosition != null)
                    {
                        textPosition.Value.ApplyTo(ref ctp, ref rotateAngle);
                    }
                    Point textStart = ctp;

                    RotateTransform rotateAt = null;
                    if (!rotateAngle.Equals(0))
                    {
                        rotateAt = new RotateTransform(rotateAngle, textStart.X, textStart.Y);
                        _drawContext.PushTransform(rotateAt);
                    }

                    Point textPoint = new Point(textStart.X, textStart.Y - yCorrection);

                    Geometry textGeometry = textBuilder.Build(element, nextText, textPoint.X, textPoint.Y);
                    if (textGeometry != null && !textGeometry.IsEmpty())
                    {
                        // Use paint-order aware drawing for stroke-first rendering support
                        this.DrawGeometryWithPaintOrder(element, textBrush, textPen, textGeometry);
                    }

                    //float bboxWidth = (float)formattedText.Width;
                    double bboxWidth = textBuilder.Width;
                    if (alignment == TextAlignment.Center)
                        bboxWidth /= 2f;
                    else if (alignment == TextAlignment.Right)
                        bboxWidth = 0;

                    //ctp.X += bboxWidth + emSize / 4 + spacing;
                    if (hasLetterSpacing)
                    {
                        ctp.X += bboxWidth + letterSpacing;
                    }
                    if (hasWordSpacing && char.IsWhiteSpace(text[i]))
                    {
                        if (hasLetterSpacing)
                        {
                            ctp.X += wordSpacing;
                        }
                        else
                        {
                            ctp.X += bboxWidth + wordSpacing;
                        }
                    }
                    else
                    {
                        if (!hasLetterSpacing)
                        {
                            ctp.X += bboxWidth;
                        }
                    }

                    if (rotateAt != null)
                    {
                        _drawContext.Pop();
                    }
                }
            }
            else
            {   
                textBuilder.TextAlignment = stringFormat.Alignment;
                textBuilder.Trimming      = stringFormat.Trimming;

                if (textDecors != null && textDecors.Count != 0)
                {
                    textBuilder.TextDecorations = textDecors;
                }

                //float xCorrection = 0;
                //if (alignment == TextAlignment.Left)
                //    xCorrection = emSize * 1f / 6f;
                //else if (alignment == TextAlignment.Right)
                //    xCorrection = -emSize * 1f / 6f;

                double yCorrection = textBuilder.Baseline;

                float rotateAngle = (float)rotate;
                Point textPoint = new Point(ctp.X, ctp.Y - yCorrection);

                RotateTransform rotateAt = null;
                if (!rotateAngle.Equals(0))
                {
                    rotateAt = new RotateTransform(rotateAngle, ctp.X, ctp.Y);
                    _drawContext.PushTransform(rotateAt);
                }

                Geometry textGeometry = textBuilder.Build(element, text, textPoint.X, textPoint.Y);
                if (textGeometry != null && !textGeometry.IsEmpty())
                {
                    // Use paint-order aware drawing for stroke-first rendering support
                    this.DrawGeometryWithPaintOrder(element, textBrush, textPen, textGeometry);
                }

                //float bboxWidth = (float)formattedText.Width;
//                double bboxWidth = textGeometry.Bounds.Width;
                double bboxWidth = textBuilder.Width;
                if (alignment == TextAlignment.Center)
                    bboxWidth /= 2f;
                else if (alignment == TextAlignment.Right)
                    bboxWidth = 0;

                //ctp.X += bboxWidth + emSize / 4;
                ctp.X += bboxWidth;

                if (rotateAt != null)
                {
                    _drawContext.Pop();
                }
            }
        }

        private void RenderTextRun(WpfTextTuple textInfo, ref Point ctp,
            string text, double rotate, WpfTextPlacement placement)
        {
            if (string.IsNullOrEmpty(text))
                return;

            WpfFontFamilyInfo familyInfo     = textInfo.Item1;
            double emSize                    = textInfo.Item2;
            WpfTextStringFormat stringFormat = textInfo.Item3;
            SvgTextContentElement element    = textInfo.Item4;

            FontFamily  fontFamily  = familyInfo.Family;
            FontWeight   fontWeight = familyInfo.Weight;
            FontStyle fontStyle     = familyInfo.Style;
            FontStretch fontStretch = familyInfo.Stretch;

            WpfSvgPaint fillPaint = new WpfSvgPaint(_context, element, "fill");
            Brush textBrush = fillPaint.GetBrush();

            WpfSvgPaint strokePaint = new WpfSvgPaint(_context, element, "stroke");
            Pen textPen = strokePaint.GetPen();

            if (textBrush == null && textPen == null)
            {
                return;
            }
            if (textBrush == null)
            {
                // If here, then the pen is not null, and so the fill cannot be null.
                // We set this to transparent for stroke only text path...
                textBrush = Brushes.Transparent;
            }
            if (textPen != null)
            {
                textPen.LineJoin = PenLineJoin.Miter; // Better for text rendering
                textPen.MiterLimit = 1;
            }

            TextDecorationCollection textDecors = GetTextDecoration(element);
            if (textDecors == null)
            {
                SvgTextBaseElement textElement = element.ParentNode as SvgTextBaseElement;

                if (textElement != null)
                {
                    textDecors = GetTextDecoration(textElement);
                }
            }

            TextAlignment alignment = stringFormat.Alignment;

            bool hasWordSpacing  = false;
            string wordSpaceText = element.GetAttribute("word-spacing");
            double wordSpacing   = 0;
            if (!string.IsNullOrWhiteSpace(wordSpaceText) &&
                double.TryParse(wordSpaceText, out wordSpacing) && !wordSpacing.Equals(0))
            {
                hasWordSpacing = true;
            }

            bool hasLetterSpacing  = false;
            string letterSpaceText = element.GetAttribute("letter-spacing");
            double letterSpacing   = 0;
            if (!string.IsNullOrWhiteSpace(letterSpaceText) &&
                double.TryParse(letterSpaceText, out letterSpacing) && !letterSpacing.Equals(0))
            {
                hasLetterSpacing = true;
            }

            IList<WpfTextPosition> textPositions = null;
            int textPosCount = 0;
            if ((placement != null && placement.HasPositions))
            {
                textPositions   = placement.Positions;
                textPosCount    = textPositions.Count;
            }

            WpfTextBuilder textBuilder = WpfTextBuilder.Create(familyInfo, this.TextCulture, emSize);
            this.IsTextPath = true;

            if (textPositions != null && textPositions.Count != 0)
            {
                if (textPositions.Count == text.Trim().Length) //TODO: Best way to handle this...
                {
                    text = text.Trim();
                }
            }

            if (hasLetterSpacing || hasWordSpacing || textPositions != null)
            {
                double spacing = Convert.ToDouble(letterSpacing);

                int startSpaces = 0;
                for (int i = 0; i < text.Length; i++)
                {
                    if (char.IsWhiteSpace(text[i]))
                    {
                        startSpaces++;
                    }
                    else
                    {
                        break;
                    }
                }

                int j = 0;

                string inputText = string.Empty;
                for (int i = 0; i < text.Length; i++)
                {
                    // Avoid rendering only spaces at the start of text run...
                    if (i == 0 && startSpaces != 0 && textPositions == null)
                    {
                        inputText = text.Substring(0, startSpaces + 1);
                        i += startSpaces;
                    }
                    else
                    {
                        inputText = new string(text[i], 1);
                    }

                    if (this.IsMeasuring)
                    {
                        var textSize = textBuilder.MeasureText(element, inputText);
                        this.AddTextWidth(ctp, textSize.Width); 
                        continue;
                    }

                    textBuilder.Trimming      = stringFormat.Trimming;
                    textBuilder.TextAlignment = alignment;

                    if (textDecors != null && textDecors.Count != 0)
                    {
                        textBuilder.TextDecorations = textDecors;
                    }

                    WpfTextPosition? textPosition = null;
                    if (textPositions != null && j < textPosCount)
                    {
                        textPosition = textPositions[j];
                    }

                    //float xCorrection = 0;
                    //if (alignment == TextAlignment.Left)
                    //    xCorrection = emSize * 1f / 6f;
                    //else if (alignment == TextAlignment.Right)
                    //    xCorrection = -emSize * 1f / 6f;

                    double yCorrection = textBuilder.Baseline;

                    float rotateAngle = (float)rotate;
                    if (textPosition != null)
                    {
                        textPosition.Value.ApplyTo(ref ctp, ref rotateAngle);
                    }
                    Point textStart = ctp;

                    RotateTransform rotateAt = null;
                    if (!rotateAngle.Equals(0))
                    {
                        rotateAt = new RotateTransform(rotateAngle, textStart.X, textStart.Y);
                        _drawContext.PushTransform(rotateAt);
                    }

                    Point textPoint = new Point(ctp.X, ctp.Y - yCorrection);

                    Geometry textGeometry = textBuilder.Build(element, inputText, textPoint.X, textPoint.Y);
                    if (textGeometry != null && !textGeometry.IsEmpty())
                    {
                        // Use paint-order aware drawing for stroke-first rendering support
                        this.DrawGeometryWithPaintOrder(element, textBrush, textPen, textGeometry);
                    }

                    //float bboxWidth = (float)formattedText.Width;
                    double bboxWidth = textBuilder.Width;
                    if (alignment == TextAlignment.Center)
                        bboxWidth /= 2f;
                    else if (alignment == TextAlignment.Right)
                        bboxWidth = 0;

                    //ctp.X += bboxWidth + emSize / 4 + spacing;
                    if (hasLetterSpacing)
                    {
                        ctp.X += bboxWidth + letterSpacing;
                    }
                    if (hasWordSpacing && char.IsWhiteSpace(text[i]))
                    {
                        if (hasLetterSpacing)
                        {
                            ctp.X += wordSpacing;
                        }
                        else
                        {
                            ctp.X += bboxWidth + wordSpacing;
                        }
                    }
                    else
                    {
                        if (!hasLetterSpacing)
                        {
                            ctp.X += bboxWidth;
                        }
                    }

                    if (rotateAt != null)
                    {
                        _drawContext.Pop();
                    }
                    j++;
                }
            }
            else
            {   
                if (this.IsMeasuring)
                {
                    var textSize = textBuilder.MeasureText(element, text);
                    this.AddTextWidth(ctp, textSize.Width);
                    return;
                }

                var textContext = this.TextContext;
                if (textContext != null && textContext.IsPositionChanged(element) == false)
                {
                    if (alignment == TextAlignment.Center && this.TextWidth > 0)
                    {
                        alignment = TextAlignment.Left;
                    }
                }

                textBuilder.TextAlignment = alignment;
                textBuilder.Trimming      = stringFormat.Trimming;

                if (textDecors != null && textDecors.Count != 0)
                {
                    textBuilder.TextDecorations = textDecors;
                }

                //float xCorrection = 0;
                //if (alignment == TextAlignment.Left)
                //    xCorrection = emSize * 1f / 6f;
                //else if (alignment == TextAlignment.Right)
                //    xCorrection = -emSize * 1f / 6f;

                double yCorrection = textBuilder.Baseline;

                float rotateAngle  = (float)rotate;
                Point textPoint    = new Point(ctp.X, ctp.Y - yCorrection);

                RotateTransform rotateAt = null;
                if (!rotateAngle.Equals(0))
                {
                    rotateAt = new RotateTransform(rotateAngle, ctp.X, ctp.Y);
                    _drawContext.PushTransform(rotateAt);
                }

                Geometry textGeometry = textBuilder.Build(element, text, textPoint.X, textPoint.Y);
                if (textGeometry != null && !textGeometry.IsEmpty())
                {
                    // Use paint-order aware drawing for stroke-first rendering support
                    this.DrawGeometryWithPaintOrder(element, textBrush, textPen, textGeometry);
                }

                //float bboxWidth = (float)formattedText.Width;
                //                double bboxWidth = textGeometry.Bounds.Width;
                double bboxWidth = textBuilder.Width;

                if (alignment == TextAlignment.Center)
                    bboxWidth /= 2f;
                else if (alignment == TextAlignment.Right)
                    bboxWidth = 0;

                //ctp.X += bboxWidth + emSize / 4;
                ctp.X += bboxWidth;

                if (rotateAt != null)
                {
                    _drawContext.Pop();
                }
            }
        }

        #endregion

        #region Private Classes

        private sealed class WpfTextTuple : Tuple<WpfFontFamilyInfo, double, WpfTextStringFormat, SvgTextContentElement>
        {
            public WpfTextTuple(WpfFontFamilyInfo familyInfo, double emSize,
                WpfTextStringFormat stringFormat, SvgTextContentElement element)
                : base(familyInfo, emSize, stringFormat, element)
            {
            }
        }

        #endregion
    }
}
