using System;
using System.Xml;
using System.Xml.XPath;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace SharpVectors.Dom.Css
{
    internal enum XPathSelectorStatus
    {
        Start,
        Parsed,
        Compiled,
        Error
    }

    /// <summary>
    /// Matches CSS selectors against a static XML document; hover state is not tracked.
    /// </summary>
    public sealed class CssXPathSelector
    {
        #region Static Fields

        private static readonly Regex _reAttributeValueCheck = new Regex("^" + CssStyleRule.AttributeValueCheck + "?$");

        private static readonly Regex _reLang = new Regex(@"^lang\(([A-Za-z\-]+)\)$", RegexOptions.IgnoreCase);
        private static readonly Regex _reContains = new Regex("^contains\\((\"|\')?(?<stringvalue>.*?)(\"|\')?\\)$", RegexOptions.IgnoreCase);
        private static readonly string _asciiUpper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private static readonly string _asciiLower = "abcdefghijklmnopqrstuvwxyz";

        private static readonly string Nth = @"^(?<type>(nth-child)|(nth-last-child)|(nth-of-type)|(nth-last-of-type))\(\s*"
            + @"(?<exp>(odd)|(even)|(((?<a>[\+-]?\d*)n)?(?<b>[\+-]?\d+)?))" + @"\s*\)$";

        private static readonly Regex _reNth = new Regex(Nth, RegexOptions.IgnoreCase);

        #endregion

        #region Internal Fields

        private XPathSelectorStatus _status;
        private string _cssSelector;

        private int _specificity;
        private string _sXpath;
        private XPathExpression _xpath;
        private IDictionary<string, string> _nsTable;

        #endregion

        #region Constructors and Destructor

        private CssXPathSelector()
        {
            _status = XPathSelectorStatus.Start;
        }

        public CssXPathSelector(string selector)
            : this(selector, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase))
        {
        }

        public CssXPathSelector(string selector, IDictionary<string, string> namespaceTable)
            : this()
        {
            _cssSelector = selector.Trim();
            _nsTable = namespaceTable;
        }

        #endregion

        #region Public Properties

        public string CssSelector
        {
            get {
                return _cssSelector;
            }
        }

        /// <summary>
        /// Only used for testing!
        /// </summary>
        public string XPath
        {
            get {
                if (_status == XPathSelectorStatus.Start)
                {
                    GetXPath(null);
                }
                return _sXpath;
            }
        }

        public int Specificity
        {
            get {
                if (_status == XPathSelectorStatus.Start)
                {
                    GetXPath(null);
                }
                if (_status != XPathSelectorStatus.Error)
                    return _specificity;

                return 0;
            }
        }

        #endregion

        #region Private Methods

        private void AddSpecificity(int a, int b, int c)
        {
            _specificity += a * 100 + b * 10 + c;
        }

        private static string ToXPathLiteral(string value)
        {
            if (value == null)
            {
                return "''";
            }

            if (value.IndexOf('\'') < 0)
            {
                return "'" + value + "'";
            }

            if (value.IndexOf('"') < 0)
            {
                return "\"" + value + "\"";
            }

            string[] parts = value.Split('\'');
            StringBuilder builder = new StringBuilder("concat(");

            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(",\"'\",");
                }

                builder.Append('"');
                builder.Append(parts[i]);
                builder.Append('"');
            }

            builder.Append(')');
            return builder.ToString();
        }

        private static string GetAttributeValue(Match valueCheckMatch)
        {
            Group dq = valueCheckMatch.Groups["attvalue_dq"];
            if (dq != null && dq.Success)
            {
                return dq.Value;
            }

            Group sq = valueCheckMatch.Groups["attvalue_sq"];
            if (sq != null && sq.Success)
            {
                return sq.Value;
            }

            Group unquoted = valueCheckMatch.Groups["attvalue_u"];
            if (unquoted != null && unquoted.Success)
            {
                return unquoted.Value;
            }

            return string.Empty;
        }

        private static void UnpackSpecificity(int specificity, out int a, out int b, out int c)
        {
            a = (int)Math.Floor((double)specificity / 100);
            specificity -= a * 100;
            b = (int)Math.Floor((double)specificity / 10);
            specificity -= b * 10;
            c = specificity;
        }

        private bool TryBuildSimpleSelectorExpressions(string selectorText, out string selfExpression, out string descendantExpression, out int specificity)
        {
            selfExpression = null;
            descendantExpression = null;
            specificity = 0;

            List<CssSelectorTokenizer.SelectorPartToken> selectorParts = CssSelectorTokenizer.SplitSelectorParts(selectorText);
            if (selectorParts.Count != 1 || !string.IsNullOrEmpty(selectorParts[0].Separator))
            {
                return false;
            }

            CssXPathSelector selector = new CssXPathSelector(selectorText, _nsTable);
            string xpath = selector.XPath;
            if (xpath == null)
            {
                return false;
            }

            if (xpath == "*")
            {
                selfExpression = "self::*";
                descendantExpression = "descendant::*";
            }
            else if (xpath.StartsWith("*", StringComparison.Ordinal))
            {
                selfExpression = "self::" + xpath;
                descendantExpression = "descendant::" + xpath;
            }

            if (string.IsNullOrEmpty(selfExpression) || string.IsNullOrEmpty(descendantExpression))
            {
                return false;
            }

            specificity = selector.Specificity;
            return true;
        }

        private bool TryBuildHasSelectorListExpressions(string selectorListText,
            out string combinedDescendantExpression, out int maxSpecificity)
        {
            combinedDescendantExpression = null;
            maxSpecificity = 0;

            List<string> selectors = CssSelectorTokenizer.SplitTopLevelSelectors(selectorListText);
            if (selectors.Count == 0)
            {
                return false;
            }

            var descendantExpressions = new List<string>();
            foreach (string selectorText in selectors)
            {
                string trimmedSelector = selectorText.Trim();
                bool hasLeadingChildCombinator = trimmedSelector.Length > 0 && trimmedSelector[0] == '>';
                bool hasLeadingAdjacentSiblingCombinator = trimmedSelector.Length > 0 && trimmedSelector[0] == '+';
                bool hasLeadingGeneralSiblingCombinator = trimmedSelector.Length > 0 && trimmedSelector[0] == '~';

                string selectorForXPath = hasLeadingChildCombinator
                    ? trimmedSelector.Substring(1).TrimStart()
                    : (hasLeadingAdjacentSiblingCombinator || hasLeadingGeneralSiblingCombinator)
                        ? trimmedSelector.Substring(1).TrimStart()
                        : trimmedSelector;

                if (selectorForXPath.Length == 0)
                {
                    return false;
                }

                List<CssSelectorTokenizer.SelectorPartToken> selectorParts = CssSelectorTokenizer.SplitSelectorParts(selectorForXPath);
                if (selectorParts.Count == 0)
                {
                    return false;
                }

                CssXPathSelector selector = new CssXPathSelector(selectorForXPath, _nsTable);
                string xpath = selector.XPath;
                if (xpath == null || !xpath.StartsWith("*", StringComparison.Ordinal))
                {
                    return false;
                }

                string xpathTail = xpath.Substring(1);
                string expression;
                if (hasLeadingChildCombinator)
                {
                    expression = "child::" + xpath;
                }
                else if (hasLeadingAdjacentSiblingCombinator)
                {
                    expression = "following-sibling::*[position()=1]" + xpathTail;
                }
                else if (hasLeadingGeneralSiblingCombinator)
                {
                    expression = "following-sibling::*" + xpathTail;
                }
                else
                {
                    expression = "descendant::" + xpath;
                }

                descendantExpressions.Add(expression);
                if (selector.Specificity > maxSpecificity)
                {
                    maxSpecificity = selector.Specificity;
                }
            }

            if (descendantExpressions.Count == 0)
            {
                return false;
            }

            combinedDescendantExpression = descendantExpressions.Count == 1
                ? descendantExpressions[0]
                : ("(" + string.Join(") or (", descendantExpressions.ToArray()) + ")");

            return true;
        }

        private bool TryBuildSelectorListExpressions(string selectorListText,
            out string combinedSelfExpression, out string combinedDescendantExpression, out int maxSpecificity)
        {
            combinedSelfExpression = null;
            combinedDescendantExpression = null;
            maxSpecificity = 0;

            List<string> selectors = CssSelectorTokenizer.SplitTopLevelSelectors(selectorListText);
            if (selectors.Count == 0)
            {
                return false;
            }

            var selfExpressions = new List<string>();
            var descendantExpressions = new List<string>();
            foreach (string selectorText in selectors)
            {
                if (!TryBuildSimpleSelectorExpressions(selectorText.Trim(),
                    out string selfExpression, out string descendantExpression, out int specificity))
                {
                    return false;
                }

                selfExpressions.Add(selfExpression);
                descendantExpressions.Add(descendantExpression);
                if (specificity > maxSpecificity)
                {
                    maxSpecificity = specificity;
                }
            }

            if (selfExpressions.Count == 0)
            {
                return false;
            }

            combinedSelfExpression = selfExpressions.Count == 1
                ? selfExpressions[0]
                : ("(" + string.Join(") or (", selfExpressions.ToArray()) + ")");

            combinedDescendantExpression = descendantExpressions.Count == 1
                ? descendantExpressions[0]
                : ("(" + string.Join(") or (", descendantExpressions.ToArray()) + ")");

            return true;
        }

        private static string ToAsciiLowerXPath(string xpathExpression)
        {
            return "translate(" + xpathExpression + ",'" + _asciiUpper + "','" + _asciiLower + "')";
        }

        private string NsToXPath(CssSelectorTokenizer.SimpleSelectorToken selectorToken)
        {
            string r = string.Empty;
            if (selectorToken.HasNamespace)
            {
                string prefix = selectorToken.NamespacePrefix;

                if (prefix.Length == 0)
                {
                    // a element in no namespace
                    r += "[namespace-uri()='']";
                }
                else if (prefix == "*")
                {
                    // do nothing, any or no namespace is okey
                }
                else if (_nsTable.ContainsKey(prefix))
                {
                    r += "[namespace-uri()='" + _nsTable[prefix] + "']";
                }
                else
                {
                    //undeclared namespace => invalid CSS selector
                    r += "[false]";
                }
            }
            else if (_nsTable.ContainsKey(string.Empty))
            {
                // if no default namespace has been specified, this is equivalent to *|E. 
                // Otherwise it is equivalent to ns|E where ns is the default namespace.

                r += "[namespace-uri()='" + _nsTable[string.Empty] + "']";
            }
            return r;
        }

        private string TypeToXPath(CssSelectorTokenizer.SimpleSelectorToken selectorToken)
        {
            string r = string.Empty;
            string s = selectorToken.Type;
            if (string.IsNullOrEmpty(s) || s == "*")
                r = string.Empty;
            else
            {
                r = "[local-name()='" + s + "']";
                AddSpecificity(0, 0, 1);
            }

            return r;
        }

        private string ClassToXPath(CssSelectorTokenizer.SimpleSelectorToken selectorToken)
        {
            string r = string.Empty;
            foreach (string className in selectorToken.Classes)
            {
                r += "[contains(concat(' ',@class,' '),' " + className + " ')]";
                AddSpecificity(0, 1, 0);
            }
            return r;
        }

        private string IdToXPath(CssSelectorTokenizer.SimpleSelectorToken selectorToken)
        {
            string r = string.Empty;
            if (!string.IsNullOrEmpty(selectorToken.Id))
            {
                // r = "[id('" + g.Value.Substring(1) + "')]";
                r = "[@id='" + selectorToken.Id + "']";
                AddSpecificity(1, 0, 0);
            }
            return r;
        }

        private string GetAttributeMatch(string attSelector)
        {
            string fullAttName = attSelector.Trim();
            int pipePos = fullAttName.IndexOf("|", StringComparison.OrdinalIgnoreCase);
            string attMatch = string.Empty;

            if (pipePos == -1 || pipePos == 0)
            {
                // att or |att => should be in the undeclared namespace
                string attName = fullAttName.Substring(pipePos + 1);
                attMatch = "@" + attName;
            }
            else if (fullAttName.StartsWith("*|", StringComparison.OrdinalIgnoreCase))
            {
                // *|att => in any namespace (undeclared or declared)
                attMatch = "@*[local-name()='" + fullAttName.Substring(2) + "']";
            }
            else
            {
                // ns|att => must macht a declared namespace
                string ns = fullAttName.Substring(0, pipePos);
                string attName = fullAttName.Substring(pipePos + 1);
                if (_nsTable.ContainsKey(ns))
                {
                    attMatch = "@" + ns + ":" + attName;
                }
                else
                {
                    // undeclared namespace => selector should fail
                    attMatch = "false";
                }
            }
            return attMatch;
        }

        private string PredicatesToXPath(CssSelectorTokenizer.SimpleSelectorToken selectorToken)
        {
            string r = string.Empty;
            foreach (string predicate in selectorToken.Predicates)
            {
                string trimmedPredicate = predicate.Trim();
                Match valueCheckMatch = _reAttributeValueCheck.Match(trimmedPredicate);

                if (valueCheckMatch.Success)
                {
                    string attName = valueCheckMatch.Groups["attname"].Value;
                    string attMatch = GetAttributeMatch(attName);
                    string eq = valueCheckMatch.Groups["eqtype"].Value; // ~,^,$,*,|,nothing
                    string attValue = GetAttributeValue(valueCheckMatch);
                    string attFlags = valueCheckMatch.Groups["attflags"].Value;
                    string attValueLiteral = ToXPathLiteral(attValue);
                    bool caseInsensitive = string.Equals(attFlags, "i", StringComparison.OrdinalIgnoreCase);
                    string normalizedAttMatch = attMatch;
                    string normalizedAttValue = attValue;

                    if (caseInsensitive)
                    {
                        if (!string.Equals(attMatch, "false", StringComparison.Ordinal))
                        {
                            normalizedAttMatch = ToAsciiLowerXPath(attMatch);
                        }
                        normalizedAttValue = attValue.ToLowerInvariant();
                    }

                    string normalizedAttValueLiteral = ToXPathLiteral(normalizedAttValue);

                    switch (eq)
                    {
                        case "":
                            // [foo="bar"] => [@foo='bar']
                            r += "[" + normalizedAttMatch + "=" + normalizedAttValueLiteral + "]";
                            break;
                        case "~":
                            // [foo~="bar"] 
                            // an E element whose "foo" attribute value is a list of space-separated values, one of which is exactly equal to "bar"
                            r += "[contains(concat(' '," + normalizedAttMatch + ",' ')," + ToXPathLiteral(" " + normalizedAttValue + " ") + ")]";
                            break;
                        case "^":
                            // [foo^="bar"]  
                            // an E element whose "foo" attribute value begins exactly with the string "bar"
                            r += "[starts-with(" + normalizedAttMatch + "," + normalizedAttValueLiteral + ")]";
                            break;
                        case "$":
                            // [foo$="bar"]  
                            // an E element whose "foo" attribute value ends exactly with the string "bar"
                            int a = attValue.Length - 1;

                            r += "[substring(" + normalizedAttMatch + ",string-length(" + normalizedAttMatch + ")-" + a + ")=" + normalizedAttValueLiteral + "]";
                            break;
                        case "*":
                            // [foo*="bar"]  
                            // an E element whose "foo" attribute value contains the substring "bar"
                            r += "[contains(" + normalizedAttMatch + "," + normalizedAttValueLiteral + ")]";
                            break;
                        case "|":
                            // [hreflang|="en"]  
                            // an E element whose "hreflang" attribute has a hyphen-separated list of values beginning (from the left) with "en"
                            r += "[" + normalizedAttMatch + "=" + normalizedAttValueLiteral + " or starts-with(" + normalizedAttMatch + "," + ToXPathLiteral(normalizedAttValue + "-") + ")]";
                            break;
                    }
                    AddSpecificity(0, 1, 0);
                }
                else
                {
                    r += "[" + GetAttributeMatch(trimmedPredicate) + "]";
                    AddSpecificity(0, 1, 0);
                }
            }

            return r;
        }

        private string PseudoClassesToXPath(List<CssSelectorTokenizer.PseudoClassToken> pseudoClasses, XPathNavigator nav)
        {
            string r = string.Empty;
            foreach (CssSelectorTokenizer.PseudoClassToken pseudoClass in pseudoClasses)
            {
                int specificityA = 0;
                int specificityB = 1;
                int specificityC = 0;

                string pName = pseudoClass.Name;
                string pArgument = pseudoClass.Argument;
                string pLower = pName.ToLowerInvariant();
                string p = (pArgument == null) ? pName : (pName + "(" + pArgument + ")");

                if (pLower == "root")
                {
                    r += "[not(parent::*)]";
                }
                else if (pLower == "not" && pArgument == null)
                {
                    _status = XPathSelectorStatus.Error;
                    return string.Empty;
                }
                else if ((pLower == "is" || pLower == "where") && pArgument == null)
                {
                    _status = XPathSelectorStatus.Error;
                    return string.Empty;
                }
                else if (pLower == "has" && pArgument == null)
                {
                    _status = XPathSelectorStatus.Error;
                    return string.Empty;
                }
                else if (pLower == "not" && pArgument != null)
                {
                    string expr = pArgument;
                    if (string.IsNullOrWhiteSpace(expr))
                    {
                        _status = XPathSelectorStatus.Error;
                        return string.Empty;
                    }

                    if (!TryBuildSelectorListExpressions(expr,
                        out string combinedSelfExpression, out string _, out int maxSpecificity))
                    {
                        _status = XPathSelectorStatus.Error;
                        return string.Empty;
                    }

                    r += "[not(" + combinedSelfExpression + ")]";
                    UnpackSpecificity(maxSpecificity, out specificityA, out specificityB, out specificityC);
                }
                else if (pLower == "is" && pArgument != null)
                {
                    if (!TryBuildSelectorListExpressions(pArgument,
                        out string combinedSelfExpression, out string _, out int maxSpecificity))
                    {
                        _status = XPathSelectorStatus.Error;
                        return string.Empty;
                    }

                    r += "[" + combinedSelfExpression + "]";
                    UnpackSpecificity(maxSpecificity, out specificityA, out specificityB, out specificityC);
                }
                else if (pLower == "where" && pArgument != null)
                {
                    if (!TryBuildSelectorListExpressions(pArgument,
                        out string combinedSelfExpression, out string _, out int _))
                    {
                        _status = XPathSelectorStatus.Error;
                        return string.Empty;
                    }

                    r += "[" + combinedSelfExpression + "]";
                    specificityA = 0;
                    specificityB = 0;
                    specificityC = 0;
                }
                else if (pLower == "has" && pArgument != null)
                {
                    if (string.IsNullOrWhiteSpace(pArgument))
                    {
                        _status = XPathSelectorStatus.Error;
                        return string.Empty;
                    }

                    if (!TryBuildHasSelectorListExpressions(pArgument,
                        out string combinedDescendantExpression, out int maxSpecificity))
                    {
                        _status = XPathSelectorStatus.Error;
                        return string.Empty;
                    }

                    r += "[" + combinedDescendantExpression + "]";
                    UnpackSpecificity(maxSpecificity, out specificityA, out specificityB, out specificityC);
                }
                else if (pLower == "first-child")
                {
                    r += "[count(preceding-sibling::*)=0]";
                }
                else if (pLower == "last-child")
                {
                    r += "[count(following-sibling::*)=0]";
                }
                else if (pLower == "only-child")
                {
                    r += "[count(../*)=1]";
                }
                else if (pLower == "only-of-type")
                {
                    r += "[false]";
                }
                else if (pLower == "empty")
                {
                    r += "[not(child::*) and not(text())]";
                }
                else if (pLower == "target")
                {
                    r += "[false]";
                }
                else if (pLower == "hover")
                {
                    r += "[false()]";
                }
                else if (pLower == "first-of-type")
                {
                    r += "[false]";
                    //r += "[.=(../*[local-name='roffe'][position()=1])]";
                }
                else if (_reLang.IsMatch(p))
                {
                    string langValue = _reLang.Match(p).Groups[1].Value;
                    r += "[lang(" + ToXPathLiteral(langValue) + ")]";
                }
                else if (_reContains.IsMatch(p))
                {
                    string containsValue = _reContains.Match(p).Groups["stringvalue"].Value;
                    r += "[contains(string(.)," + ToXPathLiteral(containsValue) + ")]";
                }
                else if (_reNth.IsMatch(p))
                {
                    Match m = _reNth.Match(p);
                    string type = m.Groups["type"].Value;
                    string exp = m.Groups["exp"].Value;
                    string expLower = exp.ToLowerInvariant();
                    int a = 0;
                    int b = 0;
                    if (expLower == "odd")
                    {
                        a = 2;
                        b = 1;
                    }
                    else if (expLower == "even")
                    {
                        a = 2;
                        b = 0;
                    }
                    else
                    {
                        string v = m.Groups["a"].Value;

                        if (v.Length == 0) a = 1;
                        else if (v.Equals("-")) a = -1;
                        else a = int.Parse(v);

                        if (m.Groups["b"].Success) b = int.Parse(m.Groups["b"].Value);
                    }


                    if (type.Equals("nth-child", StringComparison.OrdinalIgnoreCase)
                        || type.Equals("nth-last-child", StringComparison.OrdinalIgnoreCase))
                    {
                        string axis;
                        if (type.Equals("nth-child", StringComparison.OrdinalIgnoreCase))
                            axis = "preceding-sibling";
                        else
                            axis = "following-sibling";

                        if (a == 0)
                        {
                            r += "[count(" + axis + "::*)+1=" + b + "]";
                        }
                        else
                        {
                            r += "[((count(" + axis + "::*)+1-" + b + ") mod " + a + "=0) and ((count(" + axis + "::*)+1-" + b + ") div " + a + ">=0)]";
                        }
                    }


                    if (type.Equals("nth-of-type", StringComparison.OrdinalIgnoreCase)
                        || type.Equals("nth-last-of-type", StringComparison.OrdinalIgnoreCase))
                    {
                        string axis;
                        if (type.Equals("nth-of-type", StringComparison.OrdinalIgnoreCase))
                            axis = "preceding-sibling";
                        else
                            axis = "following-sibling";

                        if (a == 0)
                        {
                            r += "[count(" + axis + "::*)+1=" + b + "]";
                        }
                        else
                        {
                            r += "[((count(" + axis + "::*)+1-" + b + ") mod " + a + "=0) and ((count(" + axis + "::*)+1-" + b + ") div " + a + ">=0)]";
                        }
                    }
                }
                else if (pLower == "link"
                    || pLower == "visited"
                    || pLower == "active"
                    || pLower == "focus"
                    || pLower == "focus-visible"
                    || pLower == "focus-within"
                    || pLower == "target-within")
                {
                    // Dynamic/UA-state pseudo-classes cannot be resolved from static SVG DOM.
                    // Treat as non-matching instead of accidentally matching all elements.
                    r += "[false()]";
                }
                else
                {
                    // Unknown pseudo-classes must not degrade to match-all.
                    r += "[false()]";
                }
                AddSpecificity(specificityA, specificityB, specificityC);
            }
            return r;
        }

        private void SeperatorToXPath(string separator, StringBuilder xpath, string cur)
        {
            if (separator != null)
            {
                if (separator.Length == 0)
                {
                    xpath.Append(cur);
                    return;
                }

                string s = separator.Trim();
                if (s.Length == 0) cur += "//*";
                else if (s == ">") cur += "/*";
                else if (s == "+" || s == "~")
                {
                    xpath.Append("[preceding-sibling::*");
                    if (s == "+")
                    {
                        xpath.Append("[position()=1]");
                    }
                    xpath.Append(cur);
                    xpath.Append("]");
                    cur = string.Empty;
                }
            }
            xpath.Append(cur);
        }

        #endregion

        #region Internal Methods

        internal void GetXPath(XPathNavigator nav)
        {
            this._specificity = 0;
            StringBuilder xpath = new StringBuilder("*");

            List<CssSelectorTokenizer.SelectorPartToken> selectorParts = CssSelectorTokenizer.SplitSelectorParts(_cssSelector);
            foreach (CssSelectorTokenizer.SelectorPartToken selectorPart in selectorParts)
            {
                if (!string.IsNullOrWhiteSpace(selectorPart.Selector))
                {
                    CssSelectorTokenizer.SimpleSelectorToken selectorToken = CssSelectorTokenizer.ParseSimpleSelector(selectorPart.Selector);
                    if (!selectorToken.IsValid)
                    {
                        _sXpath = null;
                        _status = XPathSelectorStatus.Error;
                        return;
                    }

                    List<CssSelectorTokenizer.PseudoClassToken> pseudoClasses = CssSelectorTokenizer.GetPseudoClasses(selectorPart.Selector);
                    string x = string.Empty;
                    x += NsToXPath(selectorToken);
                    x += TypeToXPath(selectorToken);
                    x += ClassToXPath(selectorToken);
                    x += IdToXPath(selectorToken);
                    x += PredicatesToXPath(selectorToken);
                    x += PseudoClassesToXPath(pseudoClasses, nav);
                    if (_status == XPathSelectorStatus.Error)
                    {
                        _sXpath = null;
                        return;
                    }

                    SeperatorToXPath(selectorPart.Separator, xpath, x);
                }
            }
            if (nav != null) _status = XPathSelectorStatus.Parsed;
            _sXpath = xpath.ToString();
        }

        private XmlNamespaceManager GetNSManager()
        {
            XmlNamespaceManager nsman = new XmlNamespaceManager(new NameTable());

            foreach (KeyValuePair<string, string> dicEnum in _nsTable)
            {
                nsman.AddNamespace(dicEnum.Key, dicEnum.Value);
            }
            //IDictionaryEnumerator dicEnum = _nsTable.GetEnumerator();
            //while(dicEnum.MoveNext())
            //{
            //    nsman.AddNamespace((string)dicEnum.Key, (string)dicEnum.Value);
            //}

            return nsman;
        }

        internal void Compile(XPathNavigator nav)
        {
            if (_status == XPathSelectorStatus.Start)
            {
                GetXPath(nav);
            }
            if (_status == XPathSelectorStatus.Parsed)
            {
                _xpath = nav.Compile(_sXpath);
                _xpath.SetContext(GetNSManager());

                _status = XPathSelectorStatus.Compiled;
            }
        }

        public bool Matches(XPathNavigator nav)
        {
            if (_status != XPathSelectorStatus.Compiled)
            {
                Compile(nav);
            }
            if (_status == XPathSelectorStatus.Compiled)
            {
                try
                {
                    return nav.Matches(_xpath);
                }
                catch
                {
                    return false;
                }
            }
            return false;
        }

        #endregion
    }
}
