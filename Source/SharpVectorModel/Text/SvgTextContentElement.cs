using System;
using System.Collections.Generic;
using System.Xml;

namespace SharpVectors.Dom.Svg
{
    public enum SvgLengthAdjust
    {
        Unknown          = 0,
        Spacing          = 1,
        SpacingAndGlyphs = 2
    }

    /// <summary>
    /// Summary description for SvgTextContentElement.
    /// </summary>
    public abstract class SvgTextContentElement : SvgTransformableElement, ISvgTextContentElement
    {
        #region Private Fields

        private SvgTests _svgTests;
        private SvgExternalResourcesRequired _externalResourcesRequired;

        #endregion

        #region Constructors and Destructor

        protected SvgTextContentElement(string prefix, string localname, string ns, SvgDocument doc)
            : base(prefix, localname, ns, doc)
        {
            _svgTests                  = new SvgTests(this);
            _externalResourcesRequired = new SvgExternalResourcesRequired(this);
        }

        #endregion

        #region ISvgElement Members

        /// <summary>
        /// Gets a value providing a hint on the rendering defined by this element.
        /// </summary>
        /// <value>
        /// An enumeration of the <see cref="SvgRenderingHint"/> specifying the rendering hint.
        /// This will always return <see cref="SvgRenderingHint.Text"/>
        /// </value>
        public override SvgRenderingHint RenderingHint
        {
            get {
                return SvgRenderingHint.Text;
            }
        }

        #endregion

        #region ISvgExternalResourcesRequired Members

        public ISvgAnimatedBoolean ExternalResourcesRequired
        {
            get {
                return _externalResourcesRequired.ExternalResourcesRequired;
            }
        }
        #endregion

        #region ISvgTests Members

        public ISvgStringList RequiredFeatures
        {
            get { return _svgTests.RequiredFeatures; }
        }

        public ISvgStringList RequiredExtensions
        {
            get { return _svgTests.RequiredExtensions; }
        }

        public ISvgStringList SystemLanguage
        {
            get { return _svgTests.SystemLanguage; }
        }

        public bool HasExtension(string extension)
        {
            return _svgTests.HasExtension(extension);
        }

        #endregion

        #region ISvgTextContentElement Members

        public virtual ISvgAnimatedLength LetterSpacing
        {
            get { throw new NotImplementedException(); }
        }

        public virtual ISvgAnimatedLength TextLength
        {
            get {
                return new SvgAnimatedLength(this, "textLength", SvgLengthDirection.Horizontal,
                    SvgConstants.ValZero);
            }
        }

        public virtual ISvgAnimatedEnumeration LengthAdjust
        {
            get {
                string value = GetAttribute("lengthAdjust");
                SvgLengthAdjust lengthAdjust = string.Equals(value, "spacingAndGlyphs",
                    StringComparison.OrdinalIgnoreCase) ? SvgLengthAdjust.SpacingAndGlyphs :
                    SvgLengthAdjust.Spacing;
                return new SvgAnimatedEnumeration((ushort)lengthAdjust);
            }
        }

        protected SvgTextBaseElement OwnerTextElement
        {
            get {
                XmlNode node = this;
                while (node != null)
                {
                    SvgTextBaseElement text = node as SvgTextBaseElement;
                    if (text != null)
                    {
                        return text;
                    }

                    node = node.ParentNode;
                }

                return null;
            }
        }

        #endregion

        #region Update handling

        public void Invalidate()
        {
        }

        public override void HandleAttributeChange(XmlAttribute attribute)
        {
            if (attribute.NamespaceURI.Length == 0)
            {
                // This list may be too long to be useful...
                switch (attribute.LocalName)
                {
                    // Additional attributes
                    case "x":
                    case "y":
                    case "dx":
                    case "dy":
                    case "rotate":
                    case "textLength":
                    case "lengthAdjust":
                    // Text.attrib
                    case "writing-mode":
                    // TextContent.attrib
                    case "alignment-baseline":
                    case "baseline-shift":
                    case "direction":
                    case "dominant-baseline":
                    case "glyph-orientation-horizontal":
                    case "glyph-orientation-vertical":
                    case "kerning":
                    case "letter-spacing":
                    case "text-anchor":
                    case "text-decoration":
                    case "unicode-bidi":
                    case "word-spacing":
                    // Font.attrib
                    case "font-family":
                    case "font-size":
                    case "font-size-adjust":
                    case "font-stretch":
                    case "font-style":
                    case "font-variant":
                    case "font-weight":
                    // textPath
                    case "startOffset":
                    case "method":
                    case "spacing":
                    // Color.attrib, Paint.attrib 
                    case CssConstants.PropColor:
                    case "fill":
                    case "fill-rule":
                    case "stroke":
                    case "stroke-dasharray":
                    case "stroke-dashoffset":
                    case "stroke-linecap":
                    case "stroke-linejoin":
                    case "stroke-miterlimit":
                    case "stroke-width":
                    // Opacity.attrib
                    case "opacity":
                    case "stroke-opacity":
                    case "fill-opacity":
                    // Graphics.attrib
                    case CssConstants.PropDisplay:
                    case "image-rendering":
                    case "shape-rendering":
                    case "text-rendering":
                    case CssConstants.PropVisibility:
                        Invalidate();
                        return;
                    case "transform":
                        Invalidate();
                        break;
                }

                base.HandleAttributeChange(attribute);
            }
            else if (attribute.Name == "xml:preserve" || attribute.Name == "xlink:href")
            {
                // xml:preserve and xlink:href changes may affect the actual text content
                Invalidate();
            }
        }

        public override void ElementChange(object src, XmlNodeChangedEventArgs args)
        {
            Invalidate();

            base.ElementChange(src, args);
        }

        #endregion

        #region Public Methods

        public long GetNumberOfChars()
        {
            return this.InnerText.Length;
        }

        public float GetComputedTextLength()
        {
            throw new NotImplementedException();
        }

        public float GetSubStringLength(long charnum, long nchars)
        {
            if (charnum < 0 || nchars < 0)
            {
                throw new DomException(DomExceptionType.IndexSizeErr);
            }

            string text = this.InnerText;
            if (charnum > text.Length)
            {
                throw new DomException(DomExceptionType.IndexSizeErr);
            }
            if (nchars == 0)
            {
                return 0;
            }

            SvgFontElement font = GetSvgFont();
            if (font == null)
            {
                throw new NotSupportedException("Text substring length requires rendered text metrics or an SVG font.");
            }

            int start = (int)charnum;
            int end = start + (int)Math.Min(nchars, text.Length - start);
            double fontSize = new SvgLength(CssConstants.PropFontSize, this,
                SvgLengthDirection.Viewport, "10px").Value;
            SvgFontFaceElement fontFace = font.FontFace;
            double unitsPerEm = fontFace == null ? 1000 : fontFace.UnitsPerEm;
            if (unitsPerEm <= 0)
            {
                throw new InvalidOperationException("The SVG font must have a positive units-per-em value.");
            }

            double advance = 0;
            for (int index = 0; index < text.Length;)
            {
                SvgGlyphElement glyph = null;
                int glyphLength = 0;
                foreach (SvgGlyphElement candidate in font.Glyphs)
                {
                    string unicode = candidate.Unicode;
                    if (!string.IsNullOrEmpty(unicode) && unicode.Length > glyphLength &&
                        index + unicode.Length <= text.Length &&
                        string.Compare(text, index, unicode, 0, unicode.Length, StringComparison.Ordinal) == 0)
                    {
                        glyph = candidate;
                        glyphLength = unicode.Length;
                    }
                }

                if (glyph == null)
                {
                    glyphLength = char.IsHighSurrogate(text[index]) && index + 1 < text.Length &&
                        char.IsLowSurrogate(text[index + 1]) ? 2 : 1;
                }

                if (index < end && index + glyphLength > start)
                {
                    float glyphAdvance = glyph != null ? glyph.HorizAdvX :
                        font.MissingGlyph != null ? font.MissingGlyph.HorizAdvX : font.HorizAdvX;
                    advance += glyphAdvance * fontSize / unitsPerEm;
                }

                index += glyphLength;
            }

            return (float)advance;
        }

        private SvgFontElement GetSvgFont()
        {
            SvgDocument document = this.OwnerDocument as SvgDocument;
            string fontFamily = GetPropertyValue(CssConstants.PropFontFamily);
            if (document == null || string.IsNullOrWhiteSpace(fontFamily))
            {
                return null;
            }

            string[] fontFamilies = fontFamily.Split(',');
            foreach (string familyValue in fontFamilies)
            {
                string family = familyValue.Trim().Trim('\'', '"');
                IList<SvgFontElement> fonts = document.GetFonts(family);
                if (fonts.Count > 0)
                {
                    return fonts[0];
                }
            }

            return null;
        }

        public ISvgPoint GetStartPositionOfChar(long charnum)
        {
            throw new NotImplementedException();
        }

        public ISvgPoint GetEndPositionOfChar(long charnum)
        {
            throw new NotImplementedException();
        }

        public ISvgRect GetExtentOfChar(long charnum)
        {
            throw new NotImplementedException();
        }

        public float GetRotationOfChar(long charnum)
        {
            throw new NotImplementedException();
        }

        public long GetCharNumAtPosition(ISvgPoint point)
        {
            throw new NotImplementedException();
        }

        public void SelectSubString(long charnum, long nchars)
        {
            throw new NotImplementedException();
        }

        #endregion
    }
}
