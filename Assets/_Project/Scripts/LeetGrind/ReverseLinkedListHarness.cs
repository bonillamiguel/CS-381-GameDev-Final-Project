using System.Collections.Generic;

namespace Game.LeetGrind
{
    /// <summary>
    /// Reverse Linked List: class Solution { public ListNode reverseList(ListNode head) }, with LeetCode's ListNode
    /// (val, next, three constructors) defined by the harness. Input "[1,2,3]", expected "[3,2,1]" ("[]" = empty list).
    /// A list that loops back on itself prints as "cycle" (a wrong answer, not a hang).
    /// </summary>
    public class ReverseLinkedListHarness : IProblemHarness, IPythonHarness, ICppHarness
    {
        public string CppSignatureHint =>
            "Your code needs: class Solution { public: ListNode* reverseList(ListNode* head) { ... } }; (ListNode is defined for you)";

        public string BuildCpp(IReadOnlyList<string> inputs, string marker)
        {
            var tests = new List<(string, string)>();
            foreach (string input in inputs)
                tests.Add((CppDriver.IntVector("a0", HarnessText.ArrayBody(input)), "judge::show(Solution().reverseList(judge::build(a0)))"));
            string prelude =
                "struct ListNode {\n" +
                "    int val;\n" +
                "    ListNode* next;\n" +
                "    ListNode() : val(0), next(nullptr) {}\n" +
                "    ListNode(int x) : val(x), next(nullptr) {}\n" +
                "    ListNode(int x, ListNode* next) : val(x), next(next) {}\n" +
                "};\n";
            string helpers =
                "static ListNode* build(const std::vector<int>& values) {\n" +
                "    ListNode* head = nullptr;\n" +
                "    for (size_t i = values.size(); i-- > 0;) head = new ListNode(values[i], head);\n" +
                "    return head;\n" +
                "}\n" +
                "static std::string show(ListNode* node) {\n" +
                "    std::string s = \"[\";\n" +
                "    int n = 0;\n" +
                "    for (; node != nullptr; node = node->next) {\n" +
                "        if (n >= " + MaxNodes + ") return \"cycle\";\n" +
                "        if (n++) s += ',';\n" +
                "        s += std::to_string(node->val);\n" +
                "    }\n" +
                "    return s + \"]\";\n" +
                "}\n";
            return CppDriver.Build(marker, tests, prelude, helpers);
        }

        public string PythonSignatureHint =>
            "Your code needs: class Solution: def reverseList(self, head: Optional[ListNode]) -> Optional[ListNode]: ... " +
            "(ListNode is defined for you)";

        public string BuildPython(IReadOnlyList<string> inputs, string marker)
        {
            var tests = new List<string>();
            foreach (string input in inputs)
                tests.Add("(" + PythonDriver.List(HarnessText.ArrayBody(input)) + ",)");
            string helpers =
                "class ListNode:\n" +
                "    def __init__(self, val=0, next=None):\n" +
                "        self.val = val\n" +
                "        self.next = next\n" +
                "def build(values):\n" +
                "    head = None\n" +
                "    for v in reversed(values):\n" +
                "        head = ListNode(v, head)\n" +
                "    return head\n" +
                "def show(node):\n" +
                "    out = []\n" +
                "    while node is not None:\n" +
                "        if len(out) >= " + MaxNodes + ": return 'cycle'\n" +
                "        out.append(fmt(node.val))\n" +
                "        node = node.next\n" +
                "    return '[' + ','.join(out) + ']'\n";
            return PythonDriver.Build(marker, tests, "reverseList", PythonSignatureHint, "show(S().reverseList(build(*args)))",
                helpers, "ListNode");
        }

        /// <summary>Most nodes read back before the answer counts as a cycle.</summary>
        public const int MaxNodes = 10000;

        public string SignatureHint =>
            "Your code needs: class Solution { public ListNode reverseList(ListNode head) { ... } } (ListNode is defined for you)";

        public bool TryCheckTest(ProblemTest test, out string problem)
        {
            problem = null;
            if (test == null || HarnessText.ArrayBody(test.input) == null)
            {
                problem = $"input '{test?.input}' isn't a list like [1,2,3]";
                return false;
            }
            if (HarnessText.ArrayBody(test.expected) == null)
            {
                problem = $"expected '{test.expected}' isn't a list like [3,2,1]";
                return false;
            }
            return true;
        }

        public string BuildMain(IReadOnlyList<string> inputs, string marker)
        {
            var converted = new List<string>();
            foreach (string input in inputs)
                converted.Add(HarnessText.ArrayBody(input));
            string helpers = HarnessText.JavaParseIntArray +
                "    static ListNode build(int[] a) {\n" +
                "        ListNode head = null;\n" +
                "        for (int k = a.length - 1; k >= 0; k--) head = new ListNode(a[k], head);\n" +
                "        return head;\n" +
                "    }\n" +
                "    static String show(ListNode n) {\n" +
                "        StringBuilder sb = new StringBuilder(\"[\");\n" +
                "        int count = 0;\n" +
                "        for (; n != null; n = n.next) {\n" +
                "            if (++count > " + MaxNodes + ") return \"cycle\";\n" +
                "            if (count > 1) sb.append(',');\n" +
                "            sb.append(n.val);\n" +
                "        }\n" +
                "        return sb.append(']').toString();\n" +
                "    }\n";
            const string listNode =
                "class ListNode {\n" +
                "    int val;\n" +
                "    ListNode next;\n" +
                "    ListNode() {}\n" +
                "    ListNode(int val) { this.val = val; }\n" +
                "    ListNode(int val, ListNode next) { this.val = val; this.next = next; }\n" +
                "}\n";
            return JudgeProtocol.Main(marker, HarnessText.TestsDeclaration(converted),
                "show(new Solution().reverseList(build(parse(tests[i]))))", helpers) + listNode;
        }

        public bool Matches(string expected, string actual)
        {
            string want = HarnessText.ArrayBody(expected), got = HarnessText.ArrayBody(actual);
            return want != null && got != null && want == got;
        }
    }
}
