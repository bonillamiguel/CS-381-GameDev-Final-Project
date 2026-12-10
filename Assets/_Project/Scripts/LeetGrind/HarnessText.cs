using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Game.LeetGrind
{
    /// <summary>
    /// Shared parsing and Java helper text for the harnesses (pure C#, no Unity API). Arrays are written like
    /// "[1,-2,3]" (whitespace ignored, "[]" empty); a test with two parts separates them with ';'.
    /// </summary>
    public static class HarnessText
    {
        /// <summary>Java: static int[] parse(String s) for "1,-2,3" ("" = empty).</summary>
        public const string JavaParseIntArray =
            "    static int[] parse(String s) {\n" +
            "        if (s.isEmpty()) return new int[0];\n" +
            "        String[] parts = s.split(\",\");\n" +
            "        int[] a = new int[parts.length];\n" +
            "        for (int k = 0; k < parts.length; k++) a[k] = Integer.parseInt(parts[k].trim());\n" +
            "        return a;\n" +
            "    }\n";

        /// <summary>Java: static String fmt(int[] a) -> "[1,2]" ("null" for null).</summary>
        public const string JavaFormatIntArray =
            "    static String fmt(int[] a) {\n" +
            "        if (a == null) return \"null\";\n" +
            "        StringBuilder sb = new StringBuilder(\"[\");\n" +
            "        for (int k = 0; k < a.length; k++) { if (k > 0) sb.append(','); sb.append(a[k]); }\n" +
            "        return sb.append(']').toString();\n" +
            "    }\n";

        /// <summary>"[1,2]" -> "1,2" (what the Java parse helpers read), or null if it isn't an int array.</summary>
        public static string ArrayBody(string text)
        {
            if (!ThreeSumHarness.TryParseArray(text, out List<long> values))
                return null;
            return string.Join(",", values.ConvertAll(v => v.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>Splits "a; b" into its two trimmed parts.</summary>
        public static bool TrySplit(string text, out string first, out string second)
        {
            first = second = null;
            if (string.IsNullOrEmpty(text))
                return false;
            int at = text.IndexOf(';');
            if (at < 0 || text.IndexOf(';', at + 1) >= 0)
                return false;
            first = text.Substring(0, at).Trim();
            second = text.Substring(at + 1).Trim();
            return true;
        }

        public static bool TryParseInt(string text, out long value) =>
            long.TryParse((text ?? "").Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value) &&
            value >= int.MinValue && value <= int.MaxValue;

        /// <summary>The declaration "String[] tests = {...};" for already-converted inputs.</summary>
        public static string TestsDeclaration(IReadOnlyList<string> javaInputs)
        {
            var decl = new StringBuilder("String[] tests = {");
            for (int i = 0; i < javaInputs.Count; i++)
            {
                if (i > 0)
                    decl.Append(", ");
                decl.Append(JudgeProtocol.JavaString(javaInputs[i]));
            }
            return decl.Append("};").ToString();
        }

        public static string Strip(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
                if (!char.IsWhiteSpace(c))
                    sb.Append(c);
            return sb.ToString();
        }
    }
}
