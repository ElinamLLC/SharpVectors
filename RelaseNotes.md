### Unreleased
    * Fixed: Creating SVG documents and request creators no longer changes the host application's TLS protocol settings. Applications on older .NET Framework versions that relied on the previous behavior must configure their TLS policy at startup. The existing `DataSecurityProtocols.Initialize()` method remains available as an explicit legacy opt-in; it changes the process-wide policy and may exclude newer protocols.
    * Improved: Document-referenced font caching uses generated content-based names. Explicit UNC font paths are disabled by default; `WpfDrawingSettings` and `SvgWindow` provide independent controls for referenced font loading, local font files, cache writes, and UNC paths. See the FAQ for defaults and limitations.
    * Improved: Image loading has separate controls for image elements, local file references, explicit UNC paths, and built-in image serialization writes. Explicit UNC image paths are disabled by default. See the FAQ for details and limitations.
    * Improved: CSS selector handling is more robust and consistent, including case-insensitive pseudo-class parsing (for example `:not`/`:NOT` and `nth-*` `odd`/`even` forms), safer functional pseudo-class argument handling, stricter selector validation, and clearer diagnostics for invalid `:not(...)` usage.
    * Fixed: CSS selector matching for `<use>` rendering now evaluates imported/cloned content against the original referenced elements, preventing incorrect selector leakage from the live `<use>` subtree while preserving intended inherited styling.
    * Fixed: Repeated `<image>` references to the same external SVG now render reliably in all instances (while still preventing recursive URL loops), and preserveAspectRatio/viewBox fitting uses the referenced SVG's intrinsic bounds.
    * Fixed: WPF root and nested SVG viewports now clip in viewBox coordinates after fitting, and nested SVG viewports no longer apply duplicate inner clipping. Negative content outside an active root viewBox no longer shifts the viewport position.
    * Fixed: SVG symbols with visible/inherited overflow no longer receive an unconditional `<use>` viewport clip, so overflow content such as Issue-284 musical note glyphs renders fully.
    * Fixed: `SvgDrawingCanvas` now normalizes positive and negative drawing origins consistently, so negative-coordinate viewBox samples remain visible and zoom to their displayed bounds.
    * Fixed: `Issue243.svg` now explicitly allows overflow beyond its narrow viewBox, keeping the viewBox transform while displaying all four traffic-light groups.
    * Fixed: `WpfSvgTestBox` viewport zoom now normalizes non-zero source bounds offsets, so SVG Tiny/viewBox-origin samples (for example `struct-frag-02-t.svg` and `struct-frag-03-t.svg`) stay visible after load.
    * Fixed: `WpfW3cSvgTestSuite` converted-image preview now normalizes non-zero drawing origins before creating `DrawingImage`, preventing blank-looking output for SVG Tiny/viewBox-origin tests.
    * Fixed: WPF text run whitespace handling now preserves significant trailing spaces on the first text node in mixed text/`<tspan>` content, restoring expected output for `styling-css-05-b.svg` (`Bon avant-midi!`).
    * Fixed: WPF text rendering now preserves whitespace-only nodes inside `<tspan>` runs (including explicit separator spans like `<tspan> </tspan>`), addressing spacing regressions such as `Issue307_failing_tspan.svg`.
    * Fixed: WPF text rendering skips runs with a computed font size of zero, avoiding `FormattedText` exceptions while allowing nested spans with positive font sizes to render.
    * Fixed: Unsupported/dynamic pseudo-classes no longer degrade to match-all during static CSS selector evaluation; they now safely evaluate to non-matching, preventing unintended broad styling (for example green viewport overlays in `styling-css-06-b.svg`).
    * Fixed: Anchor-wrapped text inside SVG `<text>` (for example `<text><a>...</a></text>`) now renders correctly in WPF text flow, restoring labels such as "Visited", "Unvisited", and "Hover me" in `styling-css-06-b.svg`.
    * Fixed: WPF vertical text now renders explicit 90-degree `glyph-orientation-vertical` values (including `90deg`) for direct text and nested `<tspan>` content instead of throwing.
    * Fixed: WPF vertical text now centers automatically rotated Latin runs on the vertical baseline and avoids an extra trailing half-advance before following CJK runs.
    * Fixed: WPF `baseline-shift="sub"` and `baseline-shift="super"` use distinct, reference-matched offsets, improving vertical text alignment in `text-align-06-b.svg`.
    * Fixed: WPF system and document font lookup now preserves camel-case font-name normalization, allowing names such as `LucidaSansUnicode` to resolve to their installed family.
    * Fixed: WPF text rendering now safely ignores foreign-namespace/non-SVG elements that share text-content names (such as `<a>`), preventing invalid cast exceptions in cases like `struct-frag-05-t.svg` while preserving valid SVG anchor rendering.
    * Fixed: WPF path rendering now handles immediate backtracking line joins more robustly (including `paths-data-18-f.svg`) by avoiding spurious stroke spikes and using manual path geometry for affected optimized-path cases to preserve expected visual line extents.
    * Fixed: WPF path rendering now treats SVG arcs with negligible curvature as lines, preventing stray strokes from extremely large arc radii such as those in the Issue-162 volleyball.
    * Fixed: WPF stroke dashing now follows SVG dash-list and offset semantics more closely by duplicating odd-length `stroke-dasharray` lists and normalizing `stroke-dashoffset` for WPF dash units, restoring expected alternating overlay colors in `painting-control-02-f.svg`.
    * Fixed: WPF mask rendering now uses linear luminance-derived alpha consistently for mask drawing colors (including objectBoundingBox content), improving expected lightness for masked output in cases like `masking-intro-01-f.svg`.
    * Fixed: WPF `clip` property handling now applies to `<image>` elements (including `clip: rect(...)` inset clipping with `overflow="hidden"`), restoring expected raster and embedded-SVG image clipping in `masking-path-06-b.svg`.
    * Fixed: WPF clipping now applies `clip-path` consistently to `<use>` elements and supports clipPath composition semantics (child `clip-path` clipping and clipPath-level `clip-path` intersection), improving `masking-path-07-b.svg` rendering and preventing red leak-through.
    * Fixed: Empty/hidden clipPath results are now preserved as an explicit empty clipping geometry (instead of being treated as no clipping), restoring all-green subtests in `masking-path-08-b.svg`.
    * Improved: User-space mask brushes now support composed luminance-to-alpha raster conversion, preserving expected text cutouts in masks such as `masking-path-11-b.svg` (while retaining existing objectBoundingBox mask mapping behavior).
    * Improved: CSS `:not(...)` now supports selector lists (for example `:not(.disabled, .archived)`) with case-insensitive pseudo-class parsing (`:not`/`:NOT`) and stable specificity behavior based on the most specific argument; unsupported combinators inside `:not(...)` continue to be explicitly diagnosed.
    * Improved: CSS functional selector matching now also supports practical selector-list handling for `:is(...)` and `:where(...)` (including case-insensitive pseudo-class names), and attribute value selectors now accept CSS4 case flags (`[attr=value i]` / `[attr=value s]`) for case-insensitive/case-sensitive matching.
    * Improved: CSS selector diagnostics now explicitly report malformed or unsupported `:is(...)`/`:where(...)` forms (missing/empty arguments and combinator-containing arguments), and selector specificity edge-cases for `:not(...)`/`:is(...)`/`:where(...)` are regression-tested for consistent cascade behavior.
    * Improved: Static CSS selector matching now supports practical `:has(...)` simple selector-lists (including case-insensitive pseudo-class names), and functional pseudo-class selector-list matching (`:not/:is/:where`) now handles compound selector arguments more robustly.
    * Improved: `:has(...)` now supports controlled combinator arguments in static matching, including descendant (`.a .b`), child (`.a > .b`), adjacent sibling (`.a + .b`), and general sibling (`.a ~ .b`) forms.
    * Improved: `:has(...)` now accepts controlled leading relative forms in static matching (`:has(> .child)`, `:has(+ .child)`, `:has(~ .child)`).
    * Fixed: User-space composed mask opacity now avoids over-attenuating semi-transparent layers while preserving subtractive cutouts, improving visual parity for `masking-mask-01-b.svg` and retaining prior `masking-path-11-b.svg` behavior.
    * Improved: `SvgDocument` URI node resolution now caches repeated absolute-URI lookups (including misses) and clears lookup caches on reload, reducing repeated DOM traversal and external-reference re-resolution overhead.
    * Improved: CSS computed-style collection now checks an element's actual attributes for presentation properties instead of probing every known CSS property, reducing work on large SVG DOMs.
    * Improved: CSS property resolution avoids redundant dictionary lookups and repeated CSS-variable scans.
    * Improved: CSS selector matching reuses one XPath navigator throughout each stylesheet's rule tree instead of creating one per style rule.
    * Improved: CSS cascade collection avoids allocating property records for declarations that do not win precedence.
    * Improved: WPF miter-join spike detection now skips converting primitive geometries that cannot contain backtracking joins, avoiding unnecessary path-geometry allocations during rendering.
    * Improved: WPF stroke setup skips stroke-width parsing when the computed stroke is `none`, reducing per-shape work for fill-only SVGs.
    * Improved: WPF paint construction bypasses CSS-variable resolution for literal paint values, avoiding resolver allocations while preserving whitespace normalization.
    * Fixed: WPF marker renderers remain unavailable for cache reuse while rendering all marker positions, preventing shared renderer state from crossing worker threads.
    * Fixed: `WpfTestSvgSample` asynchronous loading now avoids `XamlReader.Load` round-tripping for freezable drawings, preventing `WriteableBitmap` constructor parse exceptions on samples such as `Issue149-label.svg`.
    * Fixed: SVG path parsing now restores the current point to the closed subpath's actual start (including paths beginning with relative `m`), preventing relative segments after `z` from producing long spikes toward the origin.

### Release 1.8.6
    * Improved: Hit-test implementations (contributed by @bluelightcsy).
    * Improved: Design-mode implementations.
    * Improved: Viewport support.
    * Improved: Masking and Clipping support.
    * Improved: Documentations.
    * Fixed: Style declaration ending bracket missing.
    * Fixed: Fontweight resolution and fallback.
    * Fixed: Color conversion exception.
    * Added: Support for .NET 10.0.
    * Added: Paint Order support.
    * Added: A converter, SvgToBitmapValueConverter, as alternative to image source.
    * Added: Unit testing project, made styling declaration directly testable.

### Release 1.7.6
    * WPF: Font Family support improvements
    * WPF: Fallback use of AppDomain.Current.BaseDirectory instead of Assembly.Location (by @MihailsKuzminsDG)
    * Several bug fixes and code improvements

### Release 1.7.5
    * Several bug fixes and code improvements

### Release 1.7.1
    * Fixed DPI bug causing the controls to throw exceptions.

### Release 1.7.0
    * Updated requiredFeatures support, fixed nested URI and circular references
    * Add support for CSS font shorthand properties
    * Support for embedded SVG contents in controls
    * Fixed issues related to hit-test
    * Added error and alert handling events
    * Improved DPI support
    * Fixed error when font-family name is a color name (by LucaPassarella)
    * Considered SvgTransformList and not single transform (by LucaPassarella)
    * Adding support for .NET 5.0
    * Several bug fixes and code improvements

### Release 1.6.0
    * Multi-frameworks support: .NET4.0 ~ .NET4.8, .NETCORE3.1
    * More Tiny Specs support: solidColor, viewport-fill
    * Private fonts supports and system font caching
    * Initial support for web fonts (woff and woff2)
    * Replaced the embedded modular DTD files with single DTD to reduce the size
    * Fixed radial gradient issues: pservers-grad-21-b.svg, pservers-grad-20-b.svg
    * WPF Rendering: Reworked pattern paint rendering
    * Added filter effects classes
    * Added Scripting interfaces and classes
    * Added IoC container, from on Microsoft MinIoC
    * Fixed performance degradation issue introduced in previous version.
    * Initial support for CSS Custom Properties
    * Several bug fixes and code improvements

### Release 1.5.0
    * Improved CSS support
    * WPF Rendering: Reworked text-path rendering
        - Support for SVG Fonts
        - Support for letter-spacing, textLength, startOffset etc
        - For simplicity, characters are rendered as path geometry
    * WPF Rendering: Improved SVG Fonts supports
        - Text decorations: Underline, Overline and strike-through features
    * Issue #115: WPF Rendering: Thread safety fixes
    * Several bug fixes and code improvements

### Release 1.4.0
    * Design time update to SvgImage and SvgImageConverter.
    * Adding support for href in addition to the xlink:href (as in SVG 2)
    * Improvements in the WPF runtime library
        - ZoomPanControl is updated to the latest version
        - SvgImage renamed to SvgImageNameScope (not SvgImageExtension in converter library)
    * GDI+ Rendering: Resumed the developments of this renderer
        - Code Refactoring, improvements and bug fixes
        - Improvements in the SvgPictureBox control
    * WPF Rendering: Initial support for SVG fonts
    * New Points and Path Parsers (based on Batik path parsing)
        - Introduced new points and paths parser for better error handling
        - Removed the fallback for the WPF PathGeometry parser
    * Introduced WpfDrawingDocument to manage drawing information
        - This will simply the search for ID and provide hit-testing
        - This preserves the format of the SVG ID, x:Name must comply to variable naming
    * Introduced EmbeddedImageSerializerVisitor to serialize embedded images to file, where required
    * Improved color syntax support
        - Support for all color syntaxes: rgb, rgba, hsl, hsla
        - Fixed the reported issues #99, #112
    * Issue #111: Trim for quotes to ResolveUri methods (fixed by @mmatriccino)
    * Several bug fixes and code improvements

### Release 1.3.0
    * Support for fallback paint server.
    * Issue #81: Mouse Click on DOM Element. 
    * Issue #82: Please add Databinding. Added new image source with binding support.
    * Issue #83: Show no Image when Path is not pointing to an existing file.
    * Issue #84: Transfrom parsing with floating numbers (submitted by @grayed).
    * Issue #87: SvgViewbox doesn't show ToolTip.
    * Issue #88: Make SvgDrawingCanvas Drawings public.
    * Issue #95: Wrong rect displaying.
    * Issue #96: Problem with SVG logo. Rework of the use element WPF rendering.

### Release 1.2.0
    * Improvements in marker support, including marker in curves.
    * Improvements in color, color-profile, coordinates, transforms and aspect ratios. 
    * Support for slice alignment.
    * Support for SVG element visitor interfaces.
    * Removed the default size of 640x480 in WPF rendering.
    * Issue #53. Binding support in controls.
    * Issue #79. Fixed clipping bug.
    * Issue #64. WPF path rendering improvements, gradient stop fix.

### Release 1.1.0
    * Moved from the .NET Client Profile to the full .NET Framework.
    * Cleanup the .NET framework dependencies.
    * Changed the converter assembly name; SharpVectors.Converters.dll to SharpVectors.Converters.Wpf.dll
    * Changed the converter assembly name; SharpVectors.Runtime.dll to SharpVectors.Runtime.Wpf.dll
    * Resolved various reported parsing and number handling issues. 
    * Resolved various reported rendering issues, especially opacity and gradient fills. 
    * Added marker support.
