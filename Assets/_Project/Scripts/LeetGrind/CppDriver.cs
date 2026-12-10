using System.Collections.Generic;
using System.Text;

namespace Game.LeetGrind
{
    /// <summary>
    /// A problem harness's C++ side: builds main.cpp, which #includes the player's solution.cpp and prints the same marked
    /// lines as the Java Main (see IProblemHarness), so CodeJudge grades every language the same way.
    /// </summary>
    public interface ICppHarness
    {
        /// <summary>Shown when the player's code doesn't define what the harness calls.</summary>
        string CppSignatureHint { get; }

        /// <summary>The C++ source of main.cpp for these inputs (already checked with TryCheckTest).</summary>
        string BuildCpp(IReadOnlyList<string> inputs, string marker);
    }

    /// <summary>
    /// Builds main.cpp. It runs LeetCode-style: the common standard headers and "using namespace std;" are in scope for
    /// the player's code (plus any types the problem gives, like ListNode), which must define class Solution with the
    /// method. Per test it captures what the code writes to cout, catches anything it throws (C++ exceptions carry no line,
    /// so @-1), and prints "{marker} {i} OK {answer}" / "{marker} {i} EXC {type: message} @-1", then "{marker} DONE".
    /// A program that crashes (a bad pointer, a stack overflow) just stops: CodeJudge reports the exit code.
    /// Answers are formatted like the Java side: bools -> true/false, vectors -> [a,b] (no spaces).
    /// </summary>
    public static class CppDriver
    {
        /// <summary>The headers in scope for the player's code (in front of solution.cpp).</summary>
        public static readonly string[] Headers =
        {
            "algorithm", "array", "bitset", "climits", "cmath", "cstdint", "cstdio", "cstdlib", "cstring", "deque",
            "functional", "iostream", "iterator", "list", "map", "numeric", "queue", "set", "sstream", "stack",
            "stdexcept", "string", "tuple", "unordered_map", "unordered_set", "utility", "vector",
        };

        /// <summary>
        /// 'tests': per test, the C++ statements that declare its arguments (a0, a1, ...) and the expression giving the
        /// answer as a string, e.g. ("vector&lt;int&gt; a0{2,7}; int a1 = 9;", "judge::fmt(Solution().twoSum(a0, a1))").
        /// 'prelude': types the player's code can use (e.g. ListNode), before solution.cpp. 'helpers': harness-only code
        /// after it, inside namespace judge.
        /// </summary>
        public static string Build(string marker, IReadOnlyList<(string declare, string answer)> tests, string prelude = "",
                                   string helpers = "")
        {
            var sb = new StringBuilder();
            foreach (string h in Headers)
                sb.Append("#include <").Append(h).Append(">\n");
            sb.Append("#include <cxxabi.h>\n#include <typeinfo>\n");
            sb.Append("using namespace std;\n");
            sb.Append(prelude);
            sb.Append("#include \"").Append(CppRunner.SolutionFileName).Append("\"\n");
            sb.Append("namespace judge {\n");
            sb.Append("static const char* M = ").Append(Quote(marker)).Append(";\n");
            sb.Append("static std::ostream real(std::cout.rdbuf());\n");
            sb.Append("static std::string one(const std::string& s) {\n");
            sb.Append("    std::string r;\n");
            sb.Append("    for (char c : s) { if (c == '\\\\') r += \"\\\\\\\\\"; else if (c == '\\n') r += \"\\\\n\"; else if (c != '\\r') r += c; }\n");
            sb.Append("    return r;\n}\n");
            sb.Append("static std::string what(const std::exception& e) {\n");
            sb.Append("    int status = 0;\n");
            sb.Append("    char* name = abi::__cxa_demangle(typeid(e).name(), nullptr, nullptr, &status);\n");
            sb.Append("    std::string type = status == 0 && name ? name : typeid(e).name();\n");
            sb.Append("    std::free(name);\n");
            sb.Append("    if (type.rfind(\"std::\", 0) == 0) type = type.substr(5);\n");
            sb.Append("    std::string text = e.what();\n");
            sb.Append("    return text.empty() ? type : type + \": \" + text;\n}\n");
            sb.Append("inline std::string fmt(bool b) { return b ? \"true\" : \"false\"; }\n");
            sb.Append("inline std::string fmt(int x) { return std::to_string(x); }\n");
            sb.Append("inline std::string fmt(long x) { return std::to_string(x); }\n");
            sb.Append("inline std::string fmt(long long x) { return std::to_string(x); }\n");
            sb.Append("inline std::string fmt(unsigned x) { return std::to_string(x); }\n");
            sb.Append("inline std::string fmt(unsigned long x) { return std::to_string(x); }\n");
            sb.Append("inline std::string fmt(unsigned long long x) { return std::to_string(x); }\n");
            sb.Append("inline std::string fmt(const std::string& s) { return s; }\n");
            sb.Append("template <class T> std::string fmt(const std::vector<T>& v) {\n");
            sb.Append("    std::string s = \"[\";\n");
            sb.Append("    for (size_t i = 0; i < v.size(); i++) { if (i) s += ','; s += fmt(v[i]); }\n");
            sb.Append("    return s + \"]\";\n}\n");
            sb.Append(helpers);
            sb.Append("template <class F> void run(int i, F f) {\n");
            sb.Append("    std::ostringstream buf;\n");
            sb.Append("    std::streambuf* old = std::cout.rdbuf(buf.rdbuf());\n");
            sb.Append("    std::string line;\n");
            sb.Append("    try { line = \"OK \" + f(); }\n");
            sb.Append("    catch (const std::exception& e) { line = \"EXC \" + one(what(e)) + \" @-1\"; }\n");
            sb.Append("    catch (...) { line = \"EXC unknown exception @-1\"; }\n");
            sb.Append("    std::cout.flush();\n");
            sb.Append("    std::cout.rdbuf(old);\n");
            sb.Append("    real << M << ' ' << i << ' ' << line << '\\n';\n");
            sb.Append("    std::string printed = buf.str();\n");
            sb.Append("    if (!printed.empty()) {\n");
            sb.Append("        std::string cut = printed.size() > ").Append(JudgeProtocol.PrintedLimit)
              .Append(" ? printed.substr(0, ").Append(JudgeProtocol.PrintedLimit).Append(") + \"...\" : printed;\n");
            sb.Append("        real << M << \"OUT \" << i << ' ' << one(cut) << '\\n';\n");
            sb.Append("    }\n");
            sb.Append("    real.flush();\n}\n");
            sb.Append("}\n");
            sb.Append("int main() {\n");
            for (int i = 0; i < tests.Count; i++)
                sb.Append("    { ").Append(tests[i].declare).Append(" judge::run(").Append(i).Append(", [&]() { return ")
                  .Append(tests[i].answer).Append("; }); }\n");
            sb.Append("    judge::real << judge::M << \" DONE\\n\";\n");
            sb.Append("    judge::real.flush();\n");
            sb.Append("    return 0;\n}\n");
            return sb.ToString();
        }

        /// <summary>A C++ string literal for plain text.</summary>
        public static string Quote(string s) =>
            "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "") + "\"";

        /// <summary>"vector&lt;int&gt; a0{1,-2,3};" from an ArrayBody "1,-2,3".</summary>
        public static string IntVector(string name, string arrayBody) => $"vector<int> {name}{{{arrayBody}}};";
    }
}
