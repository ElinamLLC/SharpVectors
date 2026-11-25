using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SharpVectors.Renderers.Texts
{
    internal static class WpfBidiText
    {
        private enum BidiClass
        {
            Neutral,
            LeftToRight,
            RightToLeft,
            Number
        }

        public static bool ContainsHebrew(string text)
        {
            foreach (char character in text)
            {
                if ((character >= '\u0590' && character <= '\u05FF') ||
                    (character >= '\uFB1D' && character <= '\uFB4F'))
                {
                    return true;
                }
            }

            return false;
        }

        public static IList<string> GetTextElements(string text)
        {
            var textElements = new List<string>();
            var enumerator = StringInfo.GetTextElementEnumerator(text);
            while (enumerator.MoveNext())
            {
                textElements.Add(enumerator.GetTextElement());
            }

            return textElements;
        }

        public static string ReorderText(string text, string direction, string unicodeBidi)
        {
            if (!ContainsHebrew(text))
            {
                return text;
            }

            IList<string> textElements = GetTextElements(text);
            ReorderTextElements(textElements, direction, unicodeBidi);
            return string.Concat(textElements);
        }

        public static void ReorderTextElements(IList<string> textElements, string direction, string unicodeBidi)
        {
            if (textElements == null || textElements.Count < 2)
            {
                return;
            }

            // Custom glyph builders bypass WPF's bidi layout, so reorder grapheme clusters before glyph lookup.
            bool isRightToLeft = string.Equals(direction, "rtl", StringComparison.OrdinalIgnoreCase);
            bool isOverride = string.Equals(unicodeBidi, "bidi-override", StringComparison.OrdinalIgnoreCase);
            var levels = new int[textElements.Count];
            if (isOverride)
            {
                int overrideLevel = isRightToLeft ? 1 : 0;
                for (int i = 0; i < levels.Length; i++)
                {
                    levels[i] = overrideLevel;
                }
            }
            else
            {
                var classes = new BidiClass[textElements.Count];
                for (int i = 0; i < textElements.Count; i++)
                {
                    classes[i] = GetBidiClass(textElements[i]);
                }

                ResolveNeutralClasses(classes, isRightToLeft ? BidiClass.RightToLeft : BidiClass.LeftToRight);

                for (int i = 0; i < levels.Length; i++)
                {
                    if (isRightToLeft)
                    {
                        levels[i] = classes[i] == BidiClass.RightToLeft ? 1 : 2;
                    }
                    else
                    {
                        levels[i] = classes[i] == BidiClass.RightToLeft ? 1 :
                            classes[i] == BidiClass.Number ? 2 : 0;
                    }
                }
            }

            int maxLevel = levels.Max();
            int minOddLevel = levels.Where(level => (level & 1) != 0).DefaultIfEmpty(maxLevel + 1).Min();
            for (int level = maxLevel; level >= minOddLevel; level--)
            {
                int index = 0;
                while (index < levels.Length)
                {
                    while (index < levels.Length && levels[index] < level)
                    {
                        index++;
                    }

                    int start = index;
                    while (index < levels.Length && levels[index] >= level)
                    {
                        index++;
                    }

                    for (int left = start, right = index - 1; left < right; left++, right--)
                    {
                        string textElement = textElements[left];
                        textElements[left] = textElements[right];
                        textElements[right] = textElement;

                        int embeddingLevel = levels[left];
                        levels[left] = levels[right];
                        levels[right] = embeddingLevel;
                    }
                }
            }
        }

        private static void ResolveNeutralClasses(BidiClass[] classes, BidiClass baseClass)
        {
            int index = 0;
            while (index < classes.Length)
            {
                if (classes[index] != BidiClass.Neutral)
                {
                    index++;
                    continue;
                }

                int start = index;
                while (index < classes.Length && classes[index] == BidiClass.Neutral)
                {
                    index++;
                }

                BidiClass before = start == 0 ? baseClass : GetStrongClass(classes[start - 1]);
                BidiClass after = index == classes.Length ? baseClass : GetStrongClass(classes[index]);
                BidiClass resolvedClass = before == after ? before : baseClass;
                for (int i = start; i < index; i++)
                {
                    classes[i] = resolvedClass;
                }
            }
        }

        private static BidiClass GetStrongClass(BidiClass bidiClass)
        {
            return bidiClass == BidiClass.Number ? BidiClass.RightToLeft : bidiClass;
        }

        private static BidiClass GetBidiClass(string textElement)
        {
            for (int i = 0; i < textElement.Length; i++)
            {
                int codePointIndex = i;
                int codePoint = textElement[i];
                if (char.IsHighSurrogate(textElement[i]) && i + 1 < textElement.Length &&
                    char.IsLowSurrogate(textElement[i + 1]))
                {
                    codePoint = char.ConvertToUtf32(textElement[i], textElement[i + 1]);
                    i++;
                }

                if ((codePoint >= 0x0590 && codePoint <= 0x05FF) ||
                    (codePoint >= 0xFB1D && codePoint <= 0xFB4F) ||
                    (codePoint >= 0x0600 && codePoint <= 0x08FF) ||
                    (codePoint >= 0xFB50 && codePoint <= 0xFDFF) ||
                    (codePoint >= 0xFE70 && codePoint <= 0xFEFF))
                {
                    return BidiClass.RightToLeft;
                }

                UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(textElement, codePointIndex);
                if (category == UnicodeCategory.DecimalDigitNumber)
                {
                    return BidiClass.Number;
                }
                if (category == UnicodeCategory.UppercaseLetter ||
                    category == UnicodeCategory.LowercaseLetter ||
                    category == UnicodeCategory.TitlecaseLetter ||
                    category == UnicodeCategory.ModifierLetter ||
                    category == UnicodeCategory.OtherLetter)
                {
                    return BidiClass.LeftToRight;
                }
            }

            return BidiClass.Neutral;
        }
    }
}