using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace SharpVectors.Dom.Css
{
    /// <summary>
    /// Validates and analyzes CSS selectors to provide diagnostics feedback
    /// and detect modern selectors that may not be fully supported.
    /// </summary>
    public sealed class CssSelectorValidator
    {
        #region Static Fields

        // Pattern for modern CSS selectors not yet supported
        private static readonly Regex _modernSelectorPattern = new Regex(
            @":(is|where|has|has-slotted)\s*\(",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Pattern for pseudo-classes
        private static readonly Regex _pseudoClassPattern = new Regex(
            @":(link|visited|active|hover|focus|target|enabled|disabled|checked|" +
            @"default|valid|invalid|in-range|out-of-range|required|optional|" +
            @"read-only|read-write|placeholder-shown|blank|user-valid|" +
            @"first-child|last-child|only-child|nth-child|nth-last-child|" +
            @"first-of-type|last-of-type|only-of-type|nth-of-type|nth-last-of-type|" +
            @"empty|root|scope|current|past|future|playing|paused|" +
            @"seeking|stalled|buffering|stalled|muted|volume-locked|" +
            @"fullscreen|modal|local-link|target-within|focus-visible|focus-within|" +
            @"autofill|not|is|where|has|dir|lang)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Pattern for pseudo-elements
        private static readonly Regex _pseudoElementPattern = new Regex(
            @"::(before|after|first-line|first-letter|selection|backdrop|" +
            @"placeholder|marker|cue|cue-region|grammar-error|spelling-error|" +
            @"slotted|part|view-transition|view-transition-image-pair|" +
            @"view-transition-old|view-transition-new)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Pattern for combinators
        private static readonly Regex _combinatorPattern = new Regex(
            @"\s*([>+~]|\s+)\s*",
            RegexOptions.Compiled);

        // Pattern for attribute selectors
        private static readonly Regex _attributePattern = new Regex(
            @"\[\s*[^\]]+\s*\]",
            RegexOptions.Compiled);

        // Pattern for class selectors
        private static readonly Regex _classPattern = new Regex(
            @"\.[A-Za-z_\-][A-Za-z0-9_\-]*",
            RegexOptions.Compiled);

        // Pattern for ID selectors
        private static readonly Regex _idPattern = new Regex(
            @"#[A-Za-z_\-][A-Za-z0-9_\-]*",
            RegexOptions.Compiled);

        // Pattern for type selectors
        private static readonly Regex _typePattern = new Regex(
            @"^([A-Za-z_\-]|[A-Za-z_\-][A-Za-z0-9_\-]*|\*)",
            RegexOptions.Compiled);

        #endregion

        #region Public Classes

        /// <summary>
        /// Represents the analysis results of a CSS selector.
        /// </summary>
        public sealed class SelectorAnalysis
        {
            public string Selector { get; set; }
            public bool IsValid { get; set; }
            public int Complexity { get; set; }
            public List<string> PseudoClasses { get; set; }
            public List<string> PseudoElements { get; set; }
            public List<string> ModernFeatures { get; set; }
            public List<string> Issues { get; set; }
            public SelectorSupportLevel SupportLevel { get; set; }

            public SelectorAnalysis()
            {
                PseudoClasses = new List<string>();
                PseudoElements = new List<string>();
                ModernFeatures = new List<string>();
                Issues = new List<string>();
                SupportLevel = SelectorSupportLevel.Supported;
            }
        }

        #endregion

        #region Public Enums

        /// <summary>
        /// Indicates the level of selector support.
        /// </summary>
        public enum SelectorSupportLevel
        {
            /// <summary>Selector is fully supported</summary>
            Supported,

            /// <summary>Selector uses advanced but supported features</summary>
            Advanced,

            /// <summary>Selector uses modern CSS features with limited support</summary>
            Modern,

            /// <summary>Selector uses unsupported features or has syntax errors</summary>
            Unsupported,

            /// <summary>Selector has parsing errors</summary>
            Error
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Analyzes a single CSS selector for features and issues.
        /// </summary>
        public static SelectorAnalysis Analyze(string selector)
        {
            if (string.IsNullOrWhiteSpace(selector))
            {
                return new SelectorAnalysis
                {
                    Selector = selector,
                    IsValid = false,
                    Issues = new List<string> { "Selector is empty" },
                    SupportLevel = SelectorSupportLevel.Error
                };
            }

            var analysis = new SelectorAnalysis
            {
                Selector = selector.Trim(),
                IsValid = true
            };

            try
            {
                // Extract modern selector features
                var modernMatches = _modernSelectorPattern.Matches(analysis.Selector);
                foreach (Match match in modernMatches)
                {
                    var featureName = match.Groups[1].Value.ToLowerInvariant();
                    analysis.ModernFeatures.Add(featureName);
                    analysis.Issues.Add($"Modern selector :{featureName}() has limited support");
                }

                // Extract pseudo-classes
                var pseudoClassMatches = _pseudoClassPattern.Matches(analysis.Selector);
                foreach (Match match in pseudoClassMatches)
                {
                    analysis.PseudoClasses.Add(match.Value.ToLowerInvariant());
                }

                // Extract pseudo-elements
                var pseudoElementMatches = _pseudoElementPattern.Matches(analysis.Selector);
                foreach (Match match in pseudoElementMatches)
                {
                    analysis.PseudoElements.Add(match.Value.ToLowerInvariant());
                }

                // Calculate complexity
                analysis.Complexity = CalculateComplexity(analysis.Selector);

                // Determine support level
                if (analysis.ModernFeatures.Count > 0)
                {
                    analysis.SupportLevel = SelectorSupportLevel.Modern;
                }
                else if (analysis.PseudoClasses.Count > 3 || analysis.Complexity > 20)
                {
                    analysis.SupportLevel = SelectorSupportLevel.Advanced;
                }
                else
                {
                    analysis.SupportLevel = SelectorSupportLevel.Supported;
                }

                // Validate syntax
                var syntaxIssues = new List<string>();
                if (!ValidateSelectorSyntax(analysis.Selector, syntaxIssues))
                {
                    analysis.IsValid = false;
                    analysis.SupportLevel = SelectorSupportLevel.Error;

                    foreach (string issue in syntaxIssues)
                    {
                        analysis.Issues.Add(issue);
                    }

                    analysis.Issues.Add("Selector has invalid syntax");
                }
            }
            catch (Exception ex)
            {
                analysis.IsValid = false;
                analysis.SupportLevel = SelectorSupportLevel.Error;
                analysis.Issues.Add($"Error analyzing selector: {ex.Message}");
            }

            return analysis;
        }

        /// <summary>
        /// Analyzes multiple comma-separated selectors.
        /// </summary>
        public static List<SelectorAnalysis> AnalyzeSelectors(string selectorText)
        {
            var results = new List<SelectorAnalysis>();

            if (string.IsNullOrWhiteSpace(selectorText))
            {
                return results;
            }

            // Split by comma but be careful of commas inside :not() etc.
            var selectors = SplitSelectors(selectorText);

            foreach (var selector in selectors)
            {
                results.Add(Analyze(selector));
            }

            return results;
        }

        /// <summary>
        /// Gets diagnostic information for a selector to report via CssParsingContext.
        /// </summary>
        public static List<string> GetDiagnostics(string selector, CssWarningLevel minLevel = CssWarningLevel.Info)
        {
            var diagnostics = new List<string>();
            var analysis = Analyze(selector);

            if (!analysis.IsValid)
            {
                diagnostics.Add($"Invalid selector: {string.Join("; ", analysis.Issues)}");
                return diagnostics;
            }

            if (analysis.SupportLevel == SelectorSupportLevel.Modern)
            {
                foreach (var issue in analysis.Issues)
                {
                    diagnostics.Add(issue);
                }
            }

            if (analysis.Complexity > 15 && minLevel <= CssWarningLevel.Low)
            {
                diagnostics.Add($"Selector complexity is high ({analysis.Complexity}), may impact performance");
            }

            return diagnostics;
        }

        /// <summary>
        /// Gets a human-readable representation of a selector's features.
        /// </summary>
        public static string GetSelectorDescription(string selector)
        {
            var analysis = Analyze(selector);
            var parts = new List<string>();

            if (analysis.PseudoClasses.Count > 0)
                parts.Add($"pseudo-classes: {string.Join(", ", analysis.PseudoClasses)}");

            if (analysis.PseudoElements.Count > 0)
                parts.Add($"pseudo-elements: {string.Join(", ", analysis.PseudoElements)}");

            if (analysis.ModernFeatures.Count > 0)
                parts.Add($"modern features: {string.Join(", ", analysis.ModernFeatures)}");

            if (parts.Count == 0)
                return "Basic selector";

            return string.Join("; ", parts);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Splits comma-separated selectors, respecting nesting in pseudo-class functions.
        /// </summary>
        private static List<string> SplitSelectors(string selectorText)
        {
            return CssSelectorTokenizer.SplitTopLevelSelectors(selectorText);
        }

        /// <summary>
        /// Calculates selector complexity based on various factors.
        /// Score: Simple = 1-5, Moderate = 6-15, Complex = 16+
        /// </summary>
        private static int CalculateComplexity(string selector)
        {
            int score = 1;

            // Count combinators
            var combinators = _combinatorPattern.Matches(selector);
            score += combinators.Count;

            // Count selectors (roughly)
            var typeMatches = Regex.Matches(selector, @"[A-Za-z_][A-Za-z0-9_-]*");
            score += Math.Max(0, typeMatches.Count - 1);

            // Count pseudo-classes and pseudo-elements
            var pseudoMatches = Regex.Matches(selector, @":(:[a-z-]+|[a-z-]+)", RegexOptions.IgnoreCase);
            score += pseudoMatches.Count * 2;

            // Count attribute selectors
            var attrMatches = _attributePattern.Matches(selector);
            score += attrMatches.Count * 2;

            // Count class and ID selectors
            var classMatches = _classPattern.Matches(selector);
            score += classMatches.Count;

            var idMatches = _idPattern.Matches(selector);
            score += idMatches.Count * 2;

            return score;
        }

        /// <summary>
        /// Basic validation of selector syntax.
        /// </summary>
        private static bool ValidateSelectorSyntax(string selector, List<string> issues)
        {
            bool isValid = true;

            if (string.IsNullOrWhiteSpace(selector))
            {
                issues.Add("Selector is empty");
                return false;
            }

            string trimmedSelector = selector.Trim();
            if (trimmedSelector.Length == 0)
            {
                issues.Add("Selector is empty");
                return false;
            }

            // Check for obvious issues
            if (selector.IndexOf('{') >= 0 || selector.IndexOf('}') >= 0)
            {
                issues.Add("Selector contains invalid '{' or '}' characters");
                isValid = false;
            }

            if (selector.IndexOf(';') >= 0)
            {
                issues.Add("Selector contains invalid ';' character");
                isValid = false;
            }

            // Check balanced brackets
            if (!CssSelectorTokenizer.HasBalancedBrackets(selector))
            {
                issues.Add("Selector has unbalanced square brackets");
                isValid = false;
            }

            // Check balanced parentheses
            if (!CssSelectorTokenizer.HasBalancedParentheses(selector))
            {
                issues.Add("Selector has unbalanced parentheses");
                isValid = false;
            }

            // Check dangling combinators
            char first = trimmedSelector[0];
            if (first == '>' || first == '+' || first == '~')
            {
                issues.Add("Selector starts with an invalid combinator");
                isValid = false;
            }

            char last = trimmedSelector[trimmedSelector.Length - 1];
            if (last == '>' || last == '+' || last == '~')
            {
                issues.Add("Selector ends with an invalid combinator");
                isValid = false;
            }

            if (!isValid)
            {
                return false;
            }

            List<CssSelectorTokenizer.PseudoClassToken> pseudoClasses = CssSelectorTokenizer.GetPseudoClasses(selector);

            foreach (CssSelectorTokenizer.PseudoClassToken pseudoClass in pseudoClasses)
            {
                bool isNot = string.Equals(pseudoClass.Name, "not", StringComparison.OrdinalIgnoreCase);
                bool isIs = string.Equals(pseudoClass.Name, "is", StringComparison.OrdinalIgnoreCase);
                bool isWhere = string.Equals(pseudoClass.Name, "where", StringComparison.OrdinalIgnoreCase);
                bool isHas = string.Equals(pseudoClass.Name, "has", StringComparison.OrdinalIgnoreCase);

                if ((isNot || isIs || isWhere || isHas) && pseudoClass.Argument == null)
                {
                    issues.Add($":{pseudoClass.Name.ToLowerInvariant()}() requires an argument");
                    return false;
                }

                if (!(isNot || isIs || isWhere || isHas) || pseudoClass.Argument == null)
                {
                    continue;
                }

                string functionName = pseudoClass.Name.ToLowerInvariant();
                string functionArgument = pseudoClass.Argument.Trim();

                if (string.IsNullOrWhiteSpace(functionArgument))
                {
                    issues.Add($":{functionName}() argument cannot be empty");
                    return false;
                }

                List<string> argumentSelectors = CssSelectorTokenizer.SplitTopLevelSelectors(functionArgument);
                if (argumentSelectors.Count == 0)
                {
                    issues.Add($":{functionName}() argument cannot be empty");
                    return false;
                }

                foreach (string argumentSelector in argumentSelectors)
                {
                    string trimmedArgumentSelector = argumentSelector.Trim();
                    if (string.IsNullOrWhiteSpace(trimmedArgumentSelector))
                    {
                        issues.Add($":{functionName}() argument cannot be empty");
                        return false;
                    }

                    char selectorFirst = trimmedArgumentSelector[0];
                    string selectorForValidation = trimmedArgumentSelector;
                    if (isHas && (selectorFirst == '>' || selectorFirst == '+' || selectorFirst == '~'))
                    {
                        selectorForValidation = trimmedArgumentSelector.Substring(1).TrimStart();
                        if (selectorForValidation.Length == 0)
                        {
                            issues.Add(":has() argument cannot be empty");
                            return false;
                        }
                    }

                    if (!isHas && (selectorFirst == '>' || selectorFirst == '+' || selectorFirst == '~'))
                    {
                        issues.Add($":{functionName}() argument cannot start with a combinator");
                        return false;
                    }

                    List<CssSelectorTokenizer.SelectorPartToken> argumentSelectorParts = CssSelectorTokenizer.SplitSelectorParts(selectorForValidation);
                    if (argumentSelectorParts.Count == 0)
                    {
                        issues.Add("Selector contains invalid or unsupported tokens");
                        return false;
                    }

                    if (!isHas && (argumentSelectorParts.Count != 1 || !string.IsNullOrEmpty(argumentSelectorParts[0].Separator)))
                    {
                        issues.Add($":{functionName}() arguments with combinators are not supported");
                        return false;
                    }

                    foreach (CssSelectorTokenizer.SelectorPartToken selectorPart in argumentSelectorParts)
                    {
                        CssSelectorTokenizer.SimpleSelectorToken simpleToken = CssSelectorTokenizer.ParseSimpleSelector(selectorPart.Selector);
                        if (!simpleToken.IsValid)
                        {
                            issues.Add("Selector contains invalid or unsupported tokens");
                            return false;
                        }
                    }

                    if (isNot)
                    {
                        List<CssSelectorTokenizer.PseudoClassToken> nestedPseudoClasses = CssSelectorTokenizer.GetPseudoClasses(trimmedArgumentSelector);
                        foreach (CssSelectorTokenizer.PseudoClassToken nestedPseudoClass in nestedPseudoClasses)
                        {
                            if (string.Equals(nestedPseudoClass.Name, "not", StringComparison.OrdinalIgnoreCase)
                                && nestedPseudoClass.Argument != null)
                            {
                                issues.Add("Nested :not() is not supported");
                                return false;
                            }
                        }
                    }
                }
            }

            List<CssSelectorTokenizer.SelectorPartToken> selectorParts = CssSelectorTokenizer.SplitSelectorParts(selector);
            if (selectorParts.Count == 0)
            {
                issues.Add("Selector does not contain a valid selector component");
                return false;
            }

            bool foundSelectorComponent = false;
            foreach (CssSelectorTokenizer.SelectorPartToken selectorPart in selectorParts)
            {
                CssSelectorTokenizer.SimpleSelectorToken simpleToken = CssSelectorTokenizer.ParseSimpleSelector(selectorPart.Selector);
                if (!simpleToken.IsValid)
                {
                    issues.Add("Selector contains invalid or unsupported tokens");
                    return false;
                }

                bool hasSelectorComponent =
                    simpleToken.HasNamespace
                    || !string.IsNullOrEmpty(simpleToken.Type)
                    || !string.IsNullOrEmpty(simpleToken.Id)
                    || simpleToken.Classes.Count > 0
                    || simpleToken.Predicates.Count > 0
                    || CssSelectorTokenizer.GetPseudoClasses(selectorPart.Selector).Count > 0;

                if (hasSelectorComponent)
                {
                    foundSelectorComponent = true;
                }
            }

            if (!foundSelectorComponent)
            {
                issues.Add("Selector does not contain a valid selector component");
                return false;
            }

            return true;
        }

        #endregion
    }
}
