using System.Text;

namespace Game.LeetGrind
{
    /// <summary>
    /// Java building blocks for a harness's Main (see IProblemHarness for the output lines), so every harness reports
    /// the same way: a per-test loop that captures what the player's code prints, catches anything it throws, and
    /// prints one marked line per test.
    /// </summary>
    public static class JudgeProtocol
    {
        /// <summary>Characters of the player's own output kept per test.</summary>
        public const int PrintedLimit = 400;

        /// <summary>
        /// The whole Main class. 'testsDeclaration' declares a String[] named tests (one entry per test);
        /// 'answerExpression' turns tests[i] into the answer string (calls the player's code); 'helpers' adds methods.
        /// </summary>
        public static string Main(string marker, string testsDeclaration, string answerExpression, string helpers)
        {
            var sb = new StringBuilder();
            sb.Append("public class Main {\n");
            sb.Append("    static final String M = \"").Append(marker).Append("\";\n");
            sb.Append("    public static void main(String[] args) throws Exception {\n");
            sb.Append("        java.io.PrintStream real = System.out;\n");
            sb.Append("        ").Append(testsDeclaration).Append('\n');
            sb.Append("        for (int i = 0; i < tests.length; i++) {\n");
            sb.Append("            java.io.ByteArrayOutputStream buf = new java.io.ByteArrayOutputStream();\n");
            sb.Append("            System.setOut(new java.io.PrintStream(buf, true, \"UTF-8\"));\n");
            sb.Append("            String line;\n");
            sb.Append("            try {\n");
            sb.Append("                line = \"OK \" + ").Append(answerExpression).Append(";\n");
            sb.Append("            } catch (Throwable t) {\n");
            sb.Append("                line = \"EXC \" + one(t.toString()) + \" @\" + where(t);\n");
            sb.Append("            } finally {\n");
            sb.Append("                System.setOut(real);\n");
            sb.Append("            }\n");
            sb.Append("            real.println(M + \" \" + i + \" \" + line);\n");
            sb.Append("            String printed = buf.toString(\"UTF-8\");\n");
            sb.Append("            if (printed.length() > 0)\n");
            sb.Append("                real.println(M + \"OUT \" + i + \" \" + one(printed.length() > ").Append(PrintedLimit)
              .Append(" ? printed.substring(0, ").Append(PrintedLimit).Append(") + \"...\" : printed));\n");
            sb.Append("            real.flush();\n");
            sb.Append("        }\n");
            sb.Append("        real.println(M + \" DONE\");\n");
            sb.Append("        real.flush();\n");
            sb.Append("    }\n");
            sb.Append("    static String one(String s) {\n");
            sb.Append("        return s.replace(\"\\\\\", \"\\\\\\\\\").replace(\"\\r\", \"\").replace(\"\\n\", \"\\\\n\");\n");
            sb.Append("    }\n");
            sb.Append("    static int where(Throwable t) {\n");
            sb.Append("        for (StackTraceElement e : t.getStackTrace())\n");
            sb.Append("            if (!\"Main\".equals(e.getClassName()) && \"Main.java\".equals(e.getFileName()))\n");
            sb.Append("                return e.getLineNumber();\n");
            sb.Append("        return -1;\n");
            sb.Append("    }\n");
            sb.Append(helpers);
            sb.Append("}\n");
            return sb.ToString();
        }

        /// <summary>A Java string literal for s (s must be plain printable text, e.g. numbers and commas).</summary>
        public static string JavaString(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        /// <summary>Undoes one() from the Java side: "\n" back to a newline, "\\" back to a backslash.</summary>
        public static string Unescape(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    char next = s[++i];
                    sb.Append(next == 'n' ? '\n' : next);
                }
                else
                {
                    sb.Append(s[i]);
                }
            }
            return sb.ToString();
        }
    }
}
