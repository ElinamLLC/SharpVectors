using System.Xml;
using NUnit.Framework;
using SharpVectors.Dom.Css;

namespace SharpVectors.Csss.Tests
{
    [TestFixture]
    public class CssXPathSelectorRegressionTests
    {
        [TestCase(".hyperlinks:not")]
        [TestCase(".hyperlinks:NOT")]
        [TestCase(".hyperlinks:not (:hover)")]
        [TestCase(".hyperlinks:NOT (:hover)")]
        [TestCase(".hyperlinks:not()")]
        [TestCase(".hyperlinks:NOT()")]
        [TestCase(".hyperlinks:not(:not)")]
        [TestCase(".hyperlinks:NOT(:NOT)")]
        public void MalformedNot_DoesNotMatch(string text)
        {
            var document = new XmlDocument();
            document.LoadXml("<rect class='hyperlinks'/>");
            var selector = new CssXPathSelector(text);

            Assert.That(selector.Matches(document.DocumentElement.CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(0));
            Assert.That(selector.XPath, Is.Null);
        }

        [TestCase(".hyperlinks:not")]
        [TestCase(".hyperlinks:NOT")]
        [TestCase(".hyperlinks:not (:hover)")]
        [TestCase(".hyperlinks:NOT (:hover)")]
        [TestCase(".hyperlinks:not()")]
        [TestCase(".hyperlinks:NOT()")]
        public void MalformedNot_IsReportedByValidator(string text)
        {
            var analysis = CssSelectorValidator.Analyze(text);

            Assert.That(analysis.IsValid, Is.False);
            Assert.That(analysis.Issues, Does.Contain("Selector has invalid syntax"));
        }

        [TestCase(".hyperlinks:is")]
        [TestCase(".hyperlinks:where")]
        [TestCase(".hyperlinks:is()")]
        [TestCase(".hyperlinks:where()")]
        public void MalformedIsWhere_DoesNotMatch(string text)
        {
            var document = new XmlDocument();
            document.LoadXml("<rect class='hyperlinks'/>");
            var selector = new CssXPathSelector(text);

            Assert.That(selector.Matches(document.DocumentElement.CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(0));
            Assert.That(selector.XPath, Is.Null);
        }

        [Test]
        public void MalformedNot_IsReportedInStylesheetParsingContext()
        {
            var stylesheet = CssHelper.CreateStyleSheet();
            var context = new CssParsingContext();
            stylesheet.ParsingContext = context;

            stylesheet.InsertRule(".hyperlinks:not (:hover) { fill: red; }", 0U);

            Assert.That(context.Warnings, Has.Some.Matches<CssParsingWarning>(warning =>
                warning.Message.Contains("Selector has invalid syntax") && warning.Severity == CssWarningLevel.High));
        }

        [TestCase(".hyperlinks:not(.disabled)")]
        [TestCase(".hyperlinks:NOT(.disabled)")]
        public void ValidNot_MatchesOnlyElementsOutsideItsArgument(string selectorText)
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect class='hyperlinks'/><rect class='hyperlinks disabled'/></root>");
            var selector = new CssXPathSelector(selectorText);

            Assert.That(selector.Matches(document.DocumentElement.FirstChild.CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.LastChild.CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(20));
        }

        [TestCase(".hyperlinks:not(.disabled, .archived)")]
        [TestCase(".hyperlinks:NOT(.disabled, .archived)")]
        public void ValidNotSelectorList_MatchesOnlyElementsOutsideAllArguments(string selectorText)
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect class='hyperlinks'/><rect class='hyperlinks disabled'/><rect class='hyperlinks archived'/></root>");
            var selector = new CssXPathSelector(selectorText);

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.False);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[2].CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(20));
        }

        [Test]
        public void PseudoClassBeginningWithNot_IsNotParsedAsNegation()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect/></root>");

            var selector = new CssXPathSelector("rect:notable");
            var negation = new CssXPathSelector("rect:not(able)");

            Assert.That(selector.XPath, Is.EqualTo("*[local-name()='rect'][false()]"));
            Assert.That(selector.XPath, Is.Not.EqualTo(negation.XPath));
            Assert.That(selector.Matches(document.DocumentElement.FirstChild.CreateNavigator()), Is.False);
        }

        [Test]
        public void UppercaseNthChildOddEven_MatchesExpectedElements()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect id='r1'/><rect id='r2'/><rect id='r3'/><rect id='r4'/></root>");

            var oddSelector = new CssXPathSelector("rect:NTH-CHILD(ODD)");
            var evenSelector = new CssXPathSelector("rect:NTH-CHILD(EVEN)");

            Assert.That(oddSelector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(oddSelector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.False);
            Assert.That(oddSelector.Matches(document.DocumentElement.ChildNodes[2].CreateNavigator()), Is.True);
            Assert.That(evenSelector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.False);
            Assert.That(evenSelector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.True);
            Assert.That(evenSelector.Matches(document.DocumentElement.ChildNodes[3].CreateNavigator()), Is.True);
        }

        [Test]
        public void Contains_WithApostropheArgument_MatchesText()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect>Bob's links</rect><rect>Alice links</rect></root>");

            var selector = new CssXPathSelector("rect:contains(\"Bob's\")");

            Assert.That(selector.Matches(document.DocumentElement.FirstChild.CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.LastChild.CreateNavigator()), Is.False);
            Assert.That(selector.XPath, Is.Not.Null);
        }

        [Test]
        public void Contains_WithClosingParenthesisInQuotedArgument_MatchesText()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect>a)b marker</rect><rect>plain text</rect></root>");

            var selector = new CssXPathSelector("rect:contains(\"a)b\")");

            Assert.That(selector.Matches(document.DocumentElement.FirstChild.CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.LastChild.CreateNavigator()), Is.False);
            Assert.That(selector.XPath, Is.Not.Null);
        }

        [Test]
        public void AttributeSelector_WithBracketInQuotedValue_MatchesCorrectly()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect data='a]b'/><rect data='ab'/></root>");

            var selector = new CssXPathSelector("rect[data='a]b']");

            Assert.That(selector.Matches(document.DocumentElement.FirstChild.CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.LastChild.CreateNavigator()), Is.False);
            Assert.That(selector.XPath, Is.Not.Null);
        }

        [Test]
        public void ClassOnlySelector_ParsesAndMatches()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect class='testclass1'/><rect class='other'/></root>");
            var selector = new CssXPathSelector(".testclass1");

            Assert.That(selector.XPath, Is.Not.Null);
            Assert.That(selector.Specificity, Is.EqualTo(10));
            Assert.That(selector.Matches(document.DocumentElement.FirstChild.CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.LastChild.CreateNavigator()), Is.False);
        }

        [TestCase("rect:is(.active, .selected)")]
        [TestCase("rect:IS(.active, .selected)")]
        public void IsSelectorList_MatchesAndUsesMostSpecificArgument(string selectorText)
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect class='active'/><rect class='selected'/><rect class='other'/></root>");
            var selector = new CssXPathSelector(selectorText);

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[2].CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(11));
        }

        [TestCase("rect:where(.active, .selected)")]
        [TestCase("rect:WHERE(.active, .selected)")]
        public void WhereSelectorList_MatchesAndAddsNoSpecificity(string selectorText)
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect class='active'/><rect class='selected'/><rect class='other'/></root>");
            var selector = new CssXPathSelector(selectorText);

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[2].CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(1));
        }

        [Test]
        public void IsSelectorList_SpecificityUsesMostSpecificArgument()
        {
            var selector = new CssXPathSelector("rect:is(.active, #target)");

            Assert.That(selector.Specificity, Is.EqualTo(101));
            Assert.That(selector.XPath, Is.Not.Null);
        }

        [Test]
        public void NotSelectorList_SpecificityUsesMostSpecificArgument()
        {
            var selector = new CssXPathSelector("rect:not(.active, #target)");

            Assert.That(selector.Specificity, Is.EqualTo(101));
            Assert.That(selector.XPath, Is.Not.Null);
        }

        [Test]
        public void WhereSelectorList_DoesNotUseArgumentSpecificity()
        {
            var selector = new CssXPathSelector("rect:where(.active, #target)");

            Assert.That(selector.Specificity, Is.EqualTo(1));
            Assert.That(selector.XPath, Is.Not.Null);
        }

        [Test]
        public void IsSelectorList_WithCompoundSelector_MatchesCorrectly()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect class='active'/><circle class='active'/></root>");
            var selector = new CssXPathSelector("*:is(rect.active)");

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.False);
            Assert.That(selector.XPath, Is.Not.Null);
        }

        [Test]
        public void NotSelectorList_WithCompoundSelector_MatchesCorrectly()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect class='active'/><circle class='active'/></root>");
            var selector = new CssXPathSelector("*:not(rect.active)");

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.False);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.True);
            Assert.That(selector.XPath, Is.Not.Null);
        }

        [TestCase(".item:has(.marker)")]
        [TestCase(".item:HAS(.marker)")]
        public void HasSelector_MatchesElementsWithMatchingDescendants(string selectorText)
        {
            var document = new XmlDocument();
            document.LoadXml("<root><g class='item'><rect class='marker'/></g><g class='item'><rect/></g></root>");
            var selector = new CssXPathSelector(selectorText);

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(20));
        }

        [Test]
        public void HasSelector_WithChildCombinator_MatchesExpectedElements()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><g class='item'><g class='a'><rect class='child'/></g></g><g class='item'><g class='a'><g><rect class='child'/></g></g></g></root>");
            var selector = new CssXPathSelector(".item:has(.a > .child)");

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(30));
        }

        [Test]
        public void HasSelector_WithLeadingChildCombinator_MatchesOnlyDirectChildren()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><g class='item'><rect class='child'/></g><g class='item'><g><rect class='child'/></g></g></root>");
            var selector = new CssXPathSelector(".item:has(> .child)");

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(20));
        }

        [Test]
        public void HasSelector_WithDescendantCombinator_MatchesExpectedElements()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><g class='item'><g class='a'><g><rect class='child'/></g></g></g><g class='item'><g class='a'/></g></root>");
            var selector = new CssXPathSelector(".item:has(.a .child)");

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(30));
        }

        [Test]
        public void HasSelector_WithLeadingAdjacentSiblingCombinator_MatchesExpectedElements()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><g class='item'/><rect class='child'/><g class='item'/><g/><rect class='child'/></root>");
            var selector = new CssXPathSelector(".item:has(+ .child)");

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[2].CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(20));
        }

        [Test]
        public void HasSelector_WithLeadingGeneralSiblingCombinator_MatchesExpectedElements()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><g class='item'/><g/><rect class='child'/><g class='item'/><g/></root>");
            var selector = new CssXPathSelector(".item:has(~ .child)");

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[3].CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(20));
        }

        [Test]
        public void HasSelector_WithAdjacentSiblingCombinator_MatchesExpectedElements()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><g class='item'><g class='a'/><rect class='child'/></g><g class='item'><g class='a'/><g/><rect class='child'/></g></root>");
            var selector = new CssXPathSelector(".item:has(.a + .child)");

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(30));
        }

        [Test]
        public void HasSelector_WithGeneralSiblingCombinator_MatchesExpectedElements()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><g class='item'><g class='a'/><g/><rect class='child'/></g><g class='item'><g class='a'/></g></root>");
            var selector = new CssXPathSelector(".item:has(.a ~ .child)");

            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[0].CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.ChildNodes[1].CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(30));
        }

        [TestCase(".item:has")]
        [TestCase(".item:has()")]
        public void MalformedHas_DoesNotMatch(string selectorText)
        {
            var document = new XmlDocument();
            document.LoadXml("<g class='item'><rect class='marker'/></g>");
            var selector = new CssXPathSelector(selectorText);

            Assert.That(selector.Matches(document.DocumentElement.CreateNavigator()), Is.False);
            Assert.That(selector.Specificity, Is.EqualTo(0));
            Assert.That(selector.XPath, Is.Null);
        }

        [Test]
        public void AttributeSelector_CaseInsensitiveFlag_MatchesCaseInsensitive()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect data-kind='Alpha'/><rect data-kind='beta'/></root>");
            var selector = new CssXPathSelector("rect[data-kind='alpha' i]");

            Assert.That(selector.Matches(document.DocumentElement.FirstChild.CreateNavigator()), Is.True);
            Assert.That(selector.Matches(document.DocumentElement.LastChild.CreateNavigator()), Is.False);
        }

        [Test]
        public void AttributeSelector_CaseSensitiveFlag_DoesNotMatchDifferentCase()
        {
            var document = new XmlDocument();
            document.LoadXml("<root><rect data-kind='Alpha'/><rect data-kind='alpha'/></root>");
            var selector = new CssXPathSelector("rect[data-kind='alpha' s]");

            Assert.That(selector.Matches(document.DocumentElement.FirstChild.CreateNavigator()), Is.False);
            Assert.That(selector.Matches(document.DocumentElement.LastChild.CreateNavigator()), Is.True);
        }
    }
}
