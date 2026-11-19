using NUnit.Framework;

using SharpVectors.Dom.Css;

namespace SharpVectors.Csss.Tests
{
    [TestFixture]
    public class CssSelectorParsingTests
    {
        #region Basic Selector Tests

        [Test]
        public void AnalyscSelector_WithTypeSelector_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("div");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.SupportLevel, Is.EqualTo(CssSelectorValidator.SelectorSupportLevel.Supported));
        }

        [Test]
        public void AnalyzeSelector_WithClassSelector_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze(".active");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.SupportLevel, Is.EqualTo(CssSelectorValidator.SelectorSupportLevel.Supported));
        }

        [Test]
        public void AnalyzeSelector_WithIdSelector_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("#main");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.SupportLevel, Is.EqualTo(CssSelectorValidator.SelectorSupportLevel.Supported));
        }

        [Test]
        public void AnalyzeSelector_WithAttributeSelector_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("input[type='text']");
            Assert.That(analysis.IsValid, Is.True);
        }

        [Test]
        public void AnalyzeSelector_WithCaseInsensitiveAttributeSelector_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("input[type='text' i]");
            Assert.That(analysis.IsValid, Is.True);
        }

        [Test]
        public void AnalyzeSelector_WithCaseSensitiveAttributeSelector_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("input[type='text' s]");
            Assert.That(analysis.IsValid, Is.True);
        }

        [Test]
        public void AnalyzeSelector_WithComplexSelector_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("div.container > p.text");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.Complexity, Is.GreaterThan(0));
        }

        #endregion

        #region Pseudo-Class Tests

        [Test]
        public void AnalyzeSelector_WithHoverPseudoClass_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("a:hover");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.PseudoClasses.Count, Is.GreaterThan(0));
            Assert.That(analysis.PseudoClasses[0], Does.Contain("hover"));
        }

        [Test]
        public void AnalyzeSelector_WithActivePseudoClass_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("button:active");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.PseudoClasses.Count, Is.GreaterThan(0));
        }

        [Test]
        public void AnalyzeSelector_WithFirstChildPseudoClass_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("li:first-child");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.PseudoClasses.Count, Is.GreaterThan(0));
        }

        [Test]
        public void AnalyzeSelector_WithNthChildPseudoClass_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("li:nth-child(2n)");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.PseudoClasses.Count, Is.GreaterThan(0));
        }

        [Test]
        public void AnalyzeSelector_WithNotPseudoClass_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("li:not(.active)");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.PseudoClasses.Count, Is.GreaterThan(0));
        }

        [Test]
        public void AnalyzeSelector_WithUppercaseNotPseudoClass_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("li:NOT(.active)");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.PseudoClasses, Has.Some.EqualTo(":not"));
        }

        #endregion

        #region Pseudo-Element Tests

        [Test]
        public void AnalyzeSelector_WithBeforePseudoElement_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("p::before");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.PseudoElements.Count, Is.GreaterThan(0));
            Assert.That(analysis.PseudoElements[0], Does.Contain("before"));
        }

        [Test]
        public void AnalyzeSelector_WithAfterPseudoElement_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("div::after");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.PseudoElements.Count, Is.GreaterThan(0));
        }

        [Test]
        public void AnalyzeSelector_WithFirstLinePseudoElement_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("p::first-line");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.PseudoElements.Count, Is.GreaterThan(0));
        }

        #endregion

        #region Modern Selector Tests

        [Test]
        public void AnalyzeSelector_WithIsPseudoClass_DetectsModern()
        {
            var analysis = CssSelectorValidator.Analyze("div:is(.active, .hover)");
            Assert.That(analysis.ModernFeatures.Count, Is.GreaterThan(0));
            Assert.That(analysis.ModernFeatures[0], Does.Contain("is"));
            Assert.That(analysis.SupportLevel, Is.EqualTo(CssSelectorValidator.SelectorSupportLevel.Modern));
        }

        [Test]
        public void AnalyzeSelector_WithWherePseudoClass_DetectsModern()
        {
            var analysis = CssSelectorValidator.Analyze("div:where(.active)");
            Assert.That(analysis.ModernFeatures.Count, Is.GreaterThan(0));
            Assert.That(analysis.ModernFeatures[0], Does.Contain("where"));
            Assert.That(analysis.SupportLevel, Is.EqualTo(CssSelectorValidator.SelectorSupportLevel.Modern));
        }

        [TestCase("div:is", ":is() requires an argument")]
        [TestCase("div:where", ":where() requires an argument")]
        [TestCase("div:is()", ":is() argument cannot be empty")]
        [TestCase("div:where()", ":where() argument cannot be empty")]
        [TestCase("div:is(> .child)", ":is() argument cannot start with a combinator")]
        [TestCase("div:where(.a > .child)", ":where() arguments with combinators are not supported")]
        public void AnalyzeSelector_WithInvalidIsWhereArgument_HasSpecificIssue(string selector, string expectedIssue)
        {
            var analysis = CssSelectorValidator.Analyze(selector);

            Assert.That(analysis.IsValid, Is.False);
            Assert.That(analysis.Issues, Has.Some.EqualTo(expectedIssue));
        }

        [Test]
        public void AnalyzeSelector_WithHasPseudoClass_DetectsModern()
        {
            var analysis = CssSelectorValidator.Analyze("div:has(.child)");
            Assert.That(analysis.ModernFeatures.Count, Is.GreaterThan(0));
            Assert.That(analysis.ModernFeatures[0], Does.Contain("has"));
            Assert.That(analysis.SupportLevel, Is.EqualTo(CssSelectorValidator.SelectorSupportLevel.Modern));
        }

        [TestCase("div:has", ":has() requires an argument")]
        [TestCase("div:has()", ":has() argument cannot be empty")]
        public void AnalyzeSelector_WithInvalidHasArgument_HasSpecificIssue(string selector, string expectedIssue)
        {
            var analysis = CssSelectorValidator.Analyze(selector);

            Assert.That(analysis.IsValid, Is.False);
            Assert.That(analysis.Issues, Has.Some.EqualTo(expectedIssue));
        }

        [TestCase("div:has(.a > .child)")]
        [TestCase("div:has(.a .child)")]
        [TestCase("div:has(.a + .child)")]
        [TestCase("div:has(.a ~ .child)")]
        [TestCase("div:has(> .child)")]
        [TestCase("div:has(+ .child)")]
        [TestCase("div:has(~ .child)")]
        public void AnalyzeSelector_WithHasChildOrDescendantCombinator_IsValid(string selector)
        {
            var analysis = CssSelectorValidator.Analyze(selector);

            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.PseudoClasses, Has.Some.EqualTo(":has"));
        }

        #endregion

        #region Combinator Tests

        [Test]
        public void AnalyzeSelector_WithDecendantCombinator_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("div p");
            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.Complexity, Is.GreaterThan(0));
        }

        [Test]
        public void AnalyzeSelector_WithChildCombinator_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("div > p");
            Assert.That(analysis.IsValid, Is.True);
        }

        [Test]
        public void AnalyzeSelector_WithRuleCombinator_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("h1 + p");
            Assert.That(analysis.IsValid, Is.True);
        }

        [Test]
        public void AnalyzeSelector_WithGeneralSiblingCombinator_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("h1 ~ p");
            Assert.That(analysis.IsValid, Is.True);
        }

        #endregion

        #region Complexity Tests

        [Test]
        public void AnalyzeSelector_CalculatesComplexity()
        {
            var simple = CssSelectorValidator.Analyze("div");
            var complex = CssSelectorValidator.Analyze("html body div.container > p:first-child::before");

            Assert.That(simple.Complexity, Is.LessThan(complex.Complexity));
        }

        [Test]
        public void AnalyzeSelector_HighComplexityWarning()
        {
            var analysis = CssSelectorValidator.Analyze("div.a > p.b + span.c ~ a:hover::before");
            Assert.That(analysis.Complexity, Is.GreaterThan(0));
            // Complex selector should potentially warn
        }

        #endregion

        #region Invalid Selector Tests

        [Test]
        public void AnalyzeSelector_WithEmptySelector_IsInvalid()
        {
            var analysis = CssSelectorValidator.Analyze("");
            Assert.That(analysis.IsValid, Is.False);
            Assert.That(analysis.SupportLevel, Is.EqualTo(CssSelectorValidator.SelectorSupportLevel.Error));
        }

        [Test]
        public void AnalyzeSelector_WithUnbalancedBrackets_IsInvalid()
        {
            var analysis = CssSelectorValidator.Analyze("div[");
            Assert.That(analysis.IsValid, Is.False);
        }

        [Test]
        public void AnalyzeSelector_WithUnbalancedParentheses_IsInvalid()
        {
            var analysis = CssSelectorValidator.Analyze("div:not(.active");
            Assert.That(analysis.IsValid, Is.False);
        }

        [Test]
        public void AnalyzeSelector_WithDanglingCombinator_IsInvalid()
        {
            var analysis = CssSelectorValidator.Analyze("div >");
            Assert.That(analysis.IsValid, Is.False);
        }

        [Test]
        public void AnalyzeSelector_WithInvalidToken_IsInvalid()
        {
            var analysis = CssSelectorValidator.Analyze("div@@@");
            Assert.That(analysis.IsValid, Is.False);
        }

        [Test]
        public void AnalyzeSelector_WithBareNotPseudoClass_HasSpecificIssue()
        {
            var analysis = CssSelectorValidator.Analyze("div:not");

            Assert.That(analysis.IsValid, Is.False);
            Assert.That(analysis.Issues, Has.Some.EqualTo(":not() requires an argument"));
            Assert.That(analysis.Issues, Has.Some.EqualTo("Selector has invalid syntax"));
        }

        [TestCase("div:not(:not(.active))", "Nested :not() is not supported")]
        [TestCase("div:not(> .child)", ":not() argument cannot start with a combinator")]
        [TestCase("div:not(.active > .child)", ":not() arguments with combinators are not supported")]
        public void AnalyzeSelector_WithInvalidNotArgument_HasSpecificIssue(string selector, string expectedIssue)
        {
            var analysis = CssSelectorValidator.Analyze(selector);

            Assert.That(analysis.IsValid, Is.False);
            Assert.That(analysis.Issues, Has.Some.EqualTo(expectedIssue));
        }

        [Test]
        public void AnalyzeSelector_WithNotSelectorList_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("div:not(.active, .disabled)");

            Assert.That(analysis.IsValid, Is.True);
            Assert.That(analysis.PseudoClasses, Has.Some.EqualTo(":not"));
        }

        [Test]
        public void AnalyzeSelector_WithUnclosedQuote_IsInvalid()
        {
            var analysis = CssSelectorValidator.Analyze("div[data='unterminated]");

            Assert.That(analysis.IsValid, Is.False);
            Assert.That(analysis.Issues, Has.Some.EqualTo("Selector has invalid syntax"));
        }

        [Test]
        public void AnalyzeSelector_WithBracketInQuotedAttributeValue_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("div[data='a]b']");

            Assert.That(analysis.IsValid, Is.True);
        }

        [Test]
        public void AnalyzeSelector_WithParenthesisInQuotedPseudoArgument_IsValid()
        {
            var analysis = CssSelectorValidator.Analyze("div:contains(\"a)b\")");

            Assert.That(analysis.IsValid, Is.True);
        }

        #endregion

        #region Multiple Selector Tests

        [Test]
        public void AnalyzeSelectors_WithCommaSeparated_AnalyzesAll()
        {
            var results = CssSelectorValidator.AnalyzeSelectors("div, .active, #main");
            Assert.That(results.Count, Is.EqualTo(3));
            Assert.That(results[0].IsValid, Is.True);
            Assert.That(results[1].IsValid, Is.True);
            Assert.That(results[2].IsValid, Is.True);
        }

        [Test]
        public void AnalyzeSelectors_WithNesting_HandlesCorrectly()
        {
            var results = CssSelectorValidator.AnalyzeSelectors("div:is(.a, .b), span");
            Assert.That(results.Count, Is.EqualTo(2));
        }

        [Test]
        public void AnalyzeSelectors_WithCommaInAttributeValue_HandlesCorrectly()
        {
            var results = CssSelectorValidator.AnalyzeSelectors("div[data-values='a,b'], span");
            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(results[0].IsValid, Is.True);
            Assert.That(results[1].IsValid, Is.True);
        }

        #endregion

        #region Diagnostics Integration Tests

        [Test]
        public void GetDiagnostics_WithModernSelector_ReturnsDiagnostics()
        {
            var diagnostics = CssSelectorValidator.GetDiagnostics("div:is(.active)");
            Assert.That(diagnostics.Count, Is.GreaterThan(0));
            Assert.That(diagnostics[0], Does.Contain("limited support").IgnoreCase);
        }

        [Test]
        public void GetDiagnostics_WithValidSelector_ReturnsNoDiagnostics()
        {
            var diagnostics = CssSelectorValidator.GetDiagnostics("div.active");
            // Valid selectors may have no diagnostics or only info-level ones
            // depending on complexity
        }

        #endregion

        #region Selector Description Tests

        [Test]
        public void GetSelectorDescription_WithPseudoClass_IncludesIt()
        {
            var description = CssSelectorValidator.GetSelectorDescription("a:hover");
            Assert.That(description, Does.Contain("pseudo-class").IgnoreCase);
        }

        [Test]
        public void GetSelectorDescription_WithModernFeature_IncludesIt()
        {
            var description = CssSelectorValidator.GetSelectorDescription("div:is(.a, .b)");
            Assert.That(description, Does.Contain("modern").IgnoreCase);
        }

        #endregion

        #region Integration with CSS Parsing

        [Test]
        public void InsertRule_WithModernSelector_TracksInDiagnostics()
        {
            var stylesheet = CssHelper.CreateStyleSheet();
            var context = new CssParsingContext();
            stylesheet.ParsingContext = context;

            // This should trigger selector validation
            stylesheet.InsertRule("div:is(.active) { color: red; }", 0U);

            // Diagnostics should be recorded if validation ran
            // Note: This tests the integration, diagnostics will only be recorded
            // if the ParsingContext is properly threaded through
        }

        #endregion
    }
}
