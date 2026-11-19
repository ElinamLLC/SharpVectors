using System;
using System.Collections.Generic;

namespace SharpVectors.Dom.Css
{
    internal static class CssSelectorTokenizer
    {
        internal struct SelectorPartToken
        {
            internal SelectorPartToken(string selector, string separator)
            {
                Selector = selector;
                Separator = separator;
            }

            internal string Selector;
            internal string Separator;
        }

        internal struct SimpleSelectorToken
        {
            internal string Raw;
            internal bool IsValid;
            internal bool HasNamespace;
            internal string NamespacePrefix;
            internal string Type;
            internal string Id;
            internal List<string> Classes;
            internal List<string> Predicates;
        }

        internal struct PseudoClassToken
        {
            internal PseudoClassToken(string name, string argument, string raw)
            {
                Name = name;
                Argument = argument;
                Raw = raw;
            }

            internal string Name;
            internal string Argument;
            internal string Raw;
        }

        internal static List<string> SplitTopLevelSelectors(string selectorText)
        {
            var selectors = new List<string>();
            if (string.IsNullOrEmpty(selectorText))
            {
                return selectors;
            }

            var current = new System.Text.StringBuilder();
            int parenDepth = 0;
            int bracketDepth = 0;
            char quote = '\0';
            bool escaped = false;

            foreach (char ch in selectorText)
            {
                if (quote != '\0')
                {
                    current.Append(ch);

                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                if (ch == '\'' || ch == '"')
                {
                    quote = ch;
                    current.Append(ch);
                }
                else if (ch == '[')
                {
                    bracketDepth++;
                    current.Append(ch);
                }
                else if (ch == ']')
                {
                    if (bracketDepth > 0)
                    {
                        bracketDepth--;
                    }
                    current.Append(ch);
                }
                else if (ch == '(')
                {
                    parenDepth++;
                    current.Append(ch);
                }
                else if (ch == ')')
                {
                    if (parenDepth > 0)
                    {
                        parenDepth--;
                    }
                    current.Append(ch);
                }
                else if (ch == ',' && parenDepth == 0 && bracketDepth == 0)
                {
                    string selector = current.ToString().Trim();
                    if (selector.Length > 0)
                    {
                        selectors.Add(selector);
                    }
                    current.Length = 0;
                }
                else
                {
                    current.Append(ch);
                }
            }

            string lastSelector = current.ToString().Trim();
            if (lastSelector.Length > 0)
            {
                selectors.Add(lastSelector);
            }

            return selectors;
        }

        internal static List<SelectorPartToken> SplitSelectorParts(string selector)
        {
            var parts = new List<SelectorPartToken>();
            if (string.IsNullOrWhiteSpace(selector))
            {
                return parts;
            }

            var current = new System.Text.StringBuilder();
            int parenDepth = 0;
            int bracketDepth = 0;
            char quote = '\0';
            bool escaped = false;

            for (int i = 0; i < selector.Length; i++)
            {
                char ch = selector[i];

                if (quote != '\0')
                {
                    current.Append(ch);

                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                if (ch == '\'' || ch == '"')
                {
                    quote = ch;
                    current.Append(ch);
                    continue;
                }

                if (ch == '[')
                {
                    bracketDepth++;
                    current.Append(ch);
                    continue;
                }

                if (ch == ']')
                {
                    if (bracketDepth > 0)
                    {
                        bracketDepth--;
                    }
                    current.Append(ch);
                    continue;
                }

                if (ch == '(')
                {
                    parenDepth++;
                    current.Append(ch);
                    continue;
                }

                if (ch == ')')
                {
                    if (parenDepth > 0)
                    {
                        parenDepth--;
                    }
                    current.Append(ch);
                    continue;
                }

                if (parenDepth == 0 && bracketDepth == 0)
                {
                    if (ch == '>' || ch == '+' || ch == '~')
                    {
                        string currentSelector = current.ToString().Trim();
                        if (currentSelector.Length > 0)
                        {
                            parts.Add(new SelectorPartToken(currentSelector, ch.ToString()));
                        }
                        current.Length = 0;
                        continue;
                    }

                    if (char.IsWhiteSpace(ch))
                    {
                        int j = i;
                        while (j < selector.Length && char.IsWhiteSpace(selector[j]))
                        {
                            j++;
                        }

                        if (j < selector.Length && (selector[j] == '>' || selector[j] == '+' || selector[j] == '~'))
                        {
                            i = j - 1;
                            continue;
                        }

                        string currentSelector = current.ToString().Trim();
                        if (currentSelector.Length > 0)
                        {
                            parts.Add(new SelectorPartToken(currentSelector, " "));
                            current.Length = 0;
                        }
                        i = j - 1;
                        continue;
                    }
                }

                current.Append(ch);
            }

            string last = current.ToString().Trim();
            if (last.Length > 0)
            {
                parts.Add(new SelectorPartToken(last, string.Empty));
            }
            else if (parts.Count > 0)
            {
                SelectorPartToken lastPart = parts[parts.Count - 1];
                parts[parts.Count - 1] = new SelectorPartToken(lastPart.Selector, string.Empty);
            }

            return parts;
        }

        internal static SimpleSelectorToken ParseSimpleSelector(string selector)
        {
            var token = new SimpleSelectorToken
            {
                Raw = selector,
                IsValid = true,
                HasNamespace = false,
                NamespacePrefix = string.Empty,
                Type = string.Empty,
                Id = string.Empty,
                Classes = new List<string>(),
                Predicates = new List<string>()
            };

            if (string.IsNullOrWhiteSpace(selector))
            {
                token.IsValid = false;
                return token;
            }

            string text = selector.Trim();
            int i = 0;

            int firstSpecial = text.IndexOfAny(new char[] { '.', '#', '[', ':' });
            int pipeIndex = text.IndexOf('|');
            if (pipeIndex >= 0 && (firstSpecial < 0 || pipeIndex < firstSpecial))
            {
                string prefix = text.Substring(0, pipeIndex);
                if (prefix.Length == 0 || prefix == "*" || IsNamespaceName(prefix))
                {
                    token.HasNamespace = true;
                    token.NamespacePrefix = prefix;
                    i = pipeIndex + 1;
                }
            }

            int typeStart = i;
            if (i < text.Length)
            {
                if (text[i] == '*')
                {
                    token.Type = "*";
                    i++;
                }
                else if (IsTypeStart(text[i]))
                {
                    i++;
                    while (i < text.Length && IsTypeChar(text[i]))
                    {
                        i++;
                    }
                    token.Type = text.Substring(typeStart, i - typeStart);
                }
            }

            while (i < text.Length)
            {
                char ch = text[i];
                if (ch == '.')
                {
                    int start = i + 1;
                    if (start >= text.Length || !IsClassIdStart(text[start]))
                    {
                        token.IsValid = false;
                        break;
                    }

                    int end = start;
                    while (end < text.Length && IsClassIdContinue(text[end]))
                    {
                        end++;
                    }

                    token.Classes.Add(text.Substring(start, end - start));
                    i = end;
                }
                else if (ch == '#')
                {
                    int start = i + 1;
                    if (start >= text.Length || !IsClassIdStart(text[start]))
                    {
                        token.IsValid = false;
                        break;
                    }

                    int end = start;
                    while (end < text.Length && IsClassIdContinue(text[end]))
                    {
                        end++;
                    }

                    token.Id = text.Substring(start, end - start);
                    i = end;
                }
                else if (ch == '[')
                {
                    int end = FindMatchingBracket(text, i);
                    if (end < 0)
                    {
                        token.IsValid = false;
                        break;
                    }

                    string predicate = text.Substring(i + 1, end - i - 1).Trim();
                    if (predicate.Length == 0)
                    {
                        token.IsValid = false;
                        break;
                    }

                    token.Predicates.Add(predicate);
                    i = end + 1;
                }
                else if (ch == ':')
                {
                    // pseudo-classes/elements are parsed separately
                    i++;
                    if (i < text.Length && text[i] == ':')
                    {
                        i++;
                    }

                    while (i < text.Length && IsPseudoNameChar(text[i]))
                    {
                        i++;
                    }

                    if (i < text.Length && text[i] == '(')
                    {
                        int end = FindMatchingParenthesis(text, i);
                        if (end < 0)
                        {
                            token.IsValid = false;
                            break;
                        }
                        i = end + 1;
                    }
                }
                else
                {
                    token.IsValid = false;
                    break;
                }
            }

            return token;
        }

        internal static bool HasBalancedBrackets(string text)
        {
            int count = 0;
            char quote = '\0';
            bool escaped = false;

            foreach (char ch in text)
            {
                if (quote != '\0')
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                if (ch == '\'' || ch == '"')
                {
                    quote = ch;
                    continue;
                }

                if (ch == '[')
                {
                    count++;
                }
                else if (ch == ']')
                {
                    count--;
                }

                if (count < 0)
                {
                    return false;
                }
            }

            return count == 0 && quote == '\0';
        }

        internal static bool HasBalancedParentheses(string text)
        {
            int count = 0;
            char quote = '\0';
            bool escaped = false;

            foreach (char ch in text)
            {
                if (quote != '\0')
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                if (ch == '\'' || ch == '"')
                {
                    quote = ch;
                    continue;
                }

                if (ch == '(')
                {
                    count++;
                }
                else if (ch == ')')
                {
                    count--;
                }

                if (count < 0)
                {
                    return false;
                }
            }

            return count == 0 && quote == '\0';
        }

        internal static bool HasTopLevelComma(string text)
        {
            int parenDepth = 0;
            int bracketDepth = 0;
            char quote = '\0';
            bool escaped = false;

            foreach (char ch in text)
            {
                if (quote != '\0')
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                if (ch == '\'' || ch == '"')
                {
                    quote = ch;
                    continue;
                }

                if (ch == '[')
                {
                    bracketDepth++;
                }
                else if (ch == ']')
                {
                    if (bracketDepth > 0)
                    {
                        bracketDepth--;
                    }
                }
                else if (ch == '(')
                {
                    parenDepth++;
                }
                else if (ch == ')')
                {
                    if (parenDepth > 0)
                    {
                        parenDepth--;
                    }
                }
                else if (ch == ',' && parenDepth == 0 && bracketDepth == 0)
                {
                    return true;
                }
            }

            return false;
        }

        internal static List<PseudoClassToken> GetPseudoClasses(string selector)
        {
            var results = new List<PseudoClassToken>();
            if (string.IsNullOrEmpty(selector))
            {
                return results;
            }

            char quote = '\0';
            bool escaped = false;
            int bracketDepth = 0;

            for (int i = 0; i < selector.Length; i++)
            {
                char ch = selector[i];

                if (quote != '\0')
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                if (ch == '\'' || ch == '"')
                {
                    quote = ch;
                    continue;
                }

                if (ch == '[')
                {
                    bracketDepth++;
                    continue;
                }

                if (ch == ']')
                {
                    if (bracketDepth > 0)
                    {
                        bracketDepth--;
                    }
                    continue;
                }

                if (bracketDepth > 0)
                {
                    continue;
                }

                if (ch != ':')
                {
                    continue;
                }

                if (i + 1 < selector.Length && selector[i + 1] == ':')
                {
                    i++;
                    continue;
                }

                int nameStart = i + 1;
                int nameEnd = nameStart;
                while (nameEnd < selector.Length)
                {
                    char nameChar = selector[nameEnd];
                    bool validName = (nameChar >= 'A' && nameChar <= 'Z')
                        || (nameChar >= 'a' && nameChar <= 'z')
                        || nameChar == '-';

                    if (!validName)
                    {
                        break;
                    }

                    nameEnd++;
                }

                if (nameEnd == nameStart)
                {
                    continue;
                }

                string name = selector.Substring(nameStart, nameEnd - nameStart);
                string argument = null;
                int tokenEnd = nameEnd;

                if (tokenEnd < selector.Length && selector[tokenEnd] == '(')
                {
                    int argumentStart = tokenEnd + 1;
                    int depth = 1;
                    char argQuote = '\0';
                    bool argEscaped = false;

                    int j = argumentStart;
                    while (j < selector.Length && depth > 0)
                    {
                        char argCh = selector[j];

                        if (argQuote != '\0')
                        {
                            if (argEscaped)
                            {
                                argEscaped = false;
                            }
                            else if (argCh == '\\')
                            {
                                argEscaped = true;
                            }
                            else if (argCh == argQuote)
                            {
                                argQuote = '\0';
                            }

                            j++;
                            continue;
                        }

                        if (argCh == '\'' || argCh == '"')
                        {
                            argQuote = argCh;
                        }
                        else if (argCh == '(')
                        {
                            depth++;
                        }
                        else if (argCh == ')')
                        {
                            depth--;
                        }

                        j++;
                    }

                    if (depth == 0)
                    {
                        int argumentLength = (j - 1) - argumentStart;
                        if (argumentLength < 0)
                        {
                            argumentLength = 0;
                        }

                        argument = selector.Substring(argumentStart, argumentLength);
                        tokenEnd = j;
                    }
                }

                string raw = selector.Substring(i, tokenEnd - i);
                results.Add(new PseudoClassToken(name, argument, raw));

                i = tokenEnd - 1;
            }

            return results;
        }

        private static bool IsTypeStart(char ch)
        {
            return (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z');
        }

        private static bool IsTypeChar(char ch)
        {
            return IsTypeStart(ch) || (ch >= '0' && ch <= '9');
        }

        private static bool IsNamespaceName(string text)
        {
            if (string.IsNullOrEmpty(text) || !IsTypeStart(text[0]))
            {
                return false;
            }

            for (int i = 1; i < text.Length; i++)
            {
                if (!IsTypeChar(text[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsClassIdStart(char ch)
        {
            return (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z');
        }

        private static bool IsClassIdContinue(char ch)
        {
            return IsClassIdStart(ch) || (ch >= '0' && ch <= '9') || ch == '_' || ch == '-';
        }

        private static bool IsPseudoNameChar(char ch)
        {
            return (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || ch == '-';
        }

        private static int FindMatchingBracket(string text, int startIndex)
        {
            char quote = '\0';
            bool escaped = false;

            for (int i = startIndex + 1; i < text.Length; i++)
            {
                char ch = text[i];

                if (quote != '\0')
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                if (ch == '\'' || ch == '"')
                {
                    quote = ch;
                    continue;
                }

                if (ch == ']')
                {
                    return i;
                }
            }

            return -1;
        }

        private static int FindMatchingParenthesis(string text, int startIndex)
        {
            int depth = 1;
            char quote = '\0';
            bool escaped = false;

            for (int i = startIndex + 1; i < text.Length; i++)
            {
                char ch = text[i];

                if (quote != '\0')
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                if (ch == '\'' || ch == '"')
                {
                    quote = ch;
                    continue;
                }

                if (ch == '(')
                {
                    depth++;
                }
                else if (ch == ')')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return i;
                    }
                }
            }

            return -1;
        }
    }
}
