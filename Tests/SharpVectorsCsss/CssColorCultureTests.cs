using System;
using NUnit.Framework;
using SharpVectors.Dom.Css;

namespace SharpVectors.Csss.Tests
{
    [TestFixture]
    public class CssColorCultureTests
    {
        [Test]
        [SetCulture("tr-TR")]
        public void NamedColorIgnoresCaseUnderTurkishCulture()
        {
            Assert.That(new CssColor("WHITE").Name, Is.EqualTo(new CssColor("white").Name));
        }

        [Test]
        [SetCulture("de-DE")]
        public void FractionalTurnMatchesDegrees()
        {
            var expected = new CssColor("hsl(90, 50%, 50%)");
            Assert.That(new CssColor("hsl(0.25turn, 50%, 50%)").Name, Is.EqualTo(expected.Name));
        }

        [Test]
        [SetCulture("ar-SA")]
        public void FractionalAlphaUsesCssDecimalPoint()
        {
            var color = new CssColor("hsla(120, 50%, 50%, 0.5)");
            Assert.That(Convert.ToInt32(color.Name.Substring(1, 2), 16), Is.InRange(127, 128));
        }
    }
}
