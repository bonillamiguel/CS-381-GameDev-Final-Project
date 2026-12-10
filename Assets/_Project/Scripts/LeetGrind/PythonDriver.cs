using System.Collections.Generic;
using System.Text;

namespace Game.LeetGrind
{
    /// <summary>
    /// A problem harness's Python side: builds main.py, which loads the player's solution.py and prints the same marked
    /// lines as the Java Main (see IProblemHarness), so CodeJudge grades both the same way.
    /// </summary>
    public interface IPythonHarness
    {
        /// <summary>Shown when the player's code doesn't define what the harness calls.</summary>
        string PythonSignatureHint { get; }

        /// <summary>The Python source of main.py for these inputs (already checked with TryCheckTest).</summary>
        string BuildPython(IReadOnlyList<string> inputs, string marker);
    }

    /// <summary>
    /// Builds main.py. It runs LeetCode-style: "from typing import *" is in scope for the player's code, which must
    /// define class Solution with the method. Per test it captures what the code prints, catches anything it raises
    /// (with the solution.py line), and prints "{marker} {i} OK {answer}" / "{marker} {i} EXC {type: message} @{line}",
    /// then "{marker} DONE". If solution.py doesn't compile, or doesn't define the method, it prints "line N: ..." or
    /// "test harness: hint" and PythonRunner.CompileFailedMarker on stderr and exits with 3.
    /// Answers are formatted like the Java side: None -> null, bools -> true/false, lists and tuples -> [a,b] (no spaces).
    /// </summary>
    public static class PythonDriver
    {
        /// <summary>
        /// 'testLiterals': one Python expression per test giving the argument tuple, e.g. "([2,7,11,15], 9)".
        /// 'answer': an expression using S (the Solution class) and args, e.g. "fmt(S().twoSum(*args))".
        /// 'helpers': extra top-level Python (e.g. ListNode); 'shared': names from it put in the player's scope.
        /// </summary>
        public static string Build(string marker, IReadOnlyList<string> testLiterals, string method, string hint, string answer,
                                   string helpers = "", params string[] shared)
        {
            var sb = new StringBuilder();
            sb.Append("import io, os, sys, traceback\n");
            sb.Append("M = ").Append(Quote(marker)).Append('\n');
            sb.Append("real = sys.stdout\n");
            sb.Append("sys.setrecursionlimit(20000)\n");
            sb.Append("def one(s):\n");
            sb.Append("    return s.replace('\\\\', '\\\\\\\\').replace('\\r', '').replace('\\n', '\\\\n')\n");
            sb.Append("def fmt(x):\n");
            sb.Append("    if x is None: return 'null'\n");
            sb.Append("    if isinstance(x, bool): return 'true' if x else 'false'\n");
            sb.Append("    if isinstance(x, (list, tuple)): return '[' + ','.join(fmt(v) for v in x) + ']'\n");
            sb.Append("    if isinstance(x, (set, frozenset)): return fmt(list(x))\n");
            sb.Append("    return str(x)\n");
            sb.Append("def where(tb):\n");
            sb.Append("    line = -1\n");
            sb.Append("    for frame in traceback.extract_tb(tb):\n");
            sb.Append("        if os.path.basename(frame.filename) == 'solution.py': line = frame.lineno\n");
            sb.Append("    return line\n");
            sb.Append("def what(e):\n");
            sb.Append("    text = str(e)\n");
            sb.Append("    return type(e).__name__ + (': ' + text if text else '')\n");
            sb.Append("def refuse(text):\n");
            sb.Append("    sys.stderr.write(text + '\\n')\n");
            sb.Append("    sys.stderr.write(").Append(Quote(PythonRunner.CompileFailedMarker)).Append(" + '\\n')\n");
            sb.Append("    sys.stderr.flush()\n");
            sb.Append("    sys.exit(3)\n");
            sb.Append(helpers);
            sb.Append("here = os.path.dirname(os.path.abspath(__file__))\n");
            sb.Append("with open(os.path.join(here, 'solution.py'), encoding='utf-8') as f:\n");
            sb.Append("    src = f.read()\n");
            sb.Append("ns = {'__name__': 'solution'}\n");
            sb.Append("exec('from typing import *', ns)\n");
            foreach (string name in shared)
                sb.Append("ns['").Append(name).Append("'] = ").Append(name).Append('\n');
            sb.Append("try:\n");
            sb.Append("    code = compile(src, 'solution.py', 'exec')\n");
            sb.Append("except SyntaxError as e:\n");
            sb.Append("    refuse('line %d: %s: %s' % (e.lineno or 0, type(e).__name__, e.msg))\n");
            sb.Append("try:\n");
            sb.Append("    sys.stdout = io.StringIO()\n");
            sb.Append("    exec(code, ns)\n");
            sb.Append("except BaseException as e:\n");
            sb.Append("    sys.stdout = real\n");
            sb.Append("    refuse('line %d: %s' % (where(e.__traceback__), what(e)))\n");
            sb.Append("sys.stdout = real\n");
            sb.Append("S = ns.get('Solution')\n");
            sb.Append("if not isinstance(S, type) or not callable(getattr(S, ").Append(Quote(method)).Append(", None)):\n");
            sb.Append("    refuse('test harness: ' + ").Append(Quote(hint)).Append(")\n");
            sb.Append("TESTS = [\n");
            foreach (string t in testLiterals)
                sb.Append("    ").Append(t).Append(",\n");
            sb.Append("]\n");
            sb.Append("for i, args in enumerate(TESTS):\n");
            sb.Append("    buf = io.StringIO()\n");
            sb.Append("    sys.stdout = buf\n");
            sb.Append("    try:\n");
            sb.Append("        line = 'OK ' + ").Append(answer).Append('\n');
            sb.Append("    except BaseException as e:\n");
            sb.Append("        line = 'EXC ' + one(what(e)) + ' @' + str(where(e.__traceback__))\n");
            sb.Append("    finally:\n");
            sb.Append("        sys.stdout = real\n");
            sb.Append("    real.write(M + ' ' + str(i) + ' ' + line + '\\n')\n");
            sb.Append("    printed = buf.getvalue()\n");
            sb.Append("    if printed:\n");
            sb.Append("        cut = printed[:").Append(JudgeProtocol.PrintedLimit).Append("] + ('...' if len(printed) > ")
              .Append(JudgeProtocol.PrintedLimit).Append(" else '')\n");
            sb.Append("        real.write(M + 'OUT ' + str(i) + ' ' + one(cut) + '\\n')\n");
            sb.Append("    real.flush()\n");
            sb.Append("real.write(M + ' DONE\\n')\n");
            sb.Append("real.flush()\n");
            return sb.ToString();
        }

        /// <summary>A Python string literal (single-quoted) for plain text.</summary>
        public static string Quote(string s) =>
            "'" + (s ?? "").Replace("\\", "\\\\").Replace("'", "\\'").Replace("\n", "\\n").Replace("\r", "") + "'";

        /// <summary>"1,-2,3" (an ArrayBody) -> "[1,-2,3]".</summary>
        public static string List(string arrayBody) => "[" + arrayBody + "]";
    }
}
