using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Game.Tools.EditorTools
{
    /// <summary>
    /// Tells whether two Unity text-serialized files (scenes) hold the same objects, ignoring the numbers Unity makes up
    /// every time a scene is built from scratch:
    ///   * local file IDs (the "&amp;123" after each "--- !u!" header, and every {fileID: 123} pointing at one of them);
    ///   * managed-reference IDs ("rid: 123", local to one object).
    /// Anything else that differs (a value, a name, a reference pointing somewhere else, an object added or removed)
    /// makes the files different.
    ///
    /// How: each object gets a label, a hash of its text with local references replaced by the labels of the objects
    /// they point at, refined round by round until the labels stop splitting (Weisfeiler-Lehman graph hashing). Two
    /// files are equivalent when their headers match and they have the same multiset of labels.
    /// Used by BuildChurnGuard so rebuilding an unchanged scene leaves git clean.
    /// </summary>
    public static class UnityYamlEquivalence
    {
        private static readonly Regex DocHeader = new Regex(@"^--- !u!(\d+) &(-?\d+)( stripped)?[^\n]*\n", RegexOptions.Multiline);
        private static readonly Regex LocalRef = new Regex(@"\{fileID: (-?\d+)\}");
        private static readonly Regex ManagedRef = new Regex(@"\brid: (-?\d+)");
        private const string NullManagedRef = "-2";
        private const int MaxRounds = 256;

        private sealed class Doc
        {
            public string Kind;
            public string Id;
            public string Body;
        }

        public static bool Equivalent(string a, string b)
        {
            if (a == b)
                return true;
            if (a == null || b == null)
                return false;
            List<Doc> docsA = Parse(a, out string headerA);
            List<Doc> docsB = Parse(b, out string headerB);
            if (headerA != headerB || docsA.Count != docsB.Count)
                return false;
            return Labels(docsA).SequenceEqual(Labels(docsB));
        }

        private static List<Doc> Parse(string text, out string header)
        {
            text = text.Replace("\r\n", "\n");
            var docs = new List<Doc>();
            MatchCollection matches = DocHeader.Matches(text);
            header = matches.Count > 0 ? text.Substring(0, matches[0].Index) : text;
            for (int i = 0; i < matches.Count; i++)
            {
                Match m = matches[i];
                int start = m.Index + m.Length;
                int end = i + 1 < matches.Count ? matches[i + 1].Index : text.Length;
                docs.Add(new Doc
                {
                    Kind = m.Groups[1].Value + m.Groups[3].Value,
                    Id = m.Groups[2].Value,
                    Body = RenumberManagedRefs(text.Substring(start, end - start)),
                });
            }
            return docs;
        }

        /// <summary>Managed-reference IDs are local to one object: number them in order of first appearance.</summary>
        private static string RenumberManagedRefs(string body)
        {
            var ids = new Dictionary<string, int>();
            return ManagedRef.Replace(body, m =>
            {
                string id = m.Groups[1].Value;
                if (id == NullManagedRef)
                    return m.Value;
                if (!ids.TryGetValue(id, out int n))
                    ids[id] = n = ids.Count;
                return "rid: ~" + n;
            });
        }

        private static List<string> Labels(List<Doc> docs)
        {
            var local = new HashSet<string>(docs.Select(d => d.Id));
            using (MD5 md5 = MD5.Create())
            {
                var labels = new Dictionary<string, string>();
                foreach (Doc d in docs)
                    labels[d.Id] = Hash(md5, d.Kind + "\n" + ReplaceRefs(d.Body, local, _ => "#"));
                int distinct = labels.Values.Distinct().Count();
                for (int round = 0; round < MaxRounds; round++)
                {
                    var next = new Dictionary<string, string>();
                    foreach (Doc d in docs)
                        next[d.Id] = Hash(md5, labels[d.Id] + d.Kind + "\n" + ReplaceRefs(d.Body, local, id => labels[id]));
                    labels = next;
                    int n = labels.Values.Distinct().Count();
                    // Each label includes the previous one, so the partition only ever splits: no new split = stable.
                    if (n == distinct)
                        break;
                    distinct = n;
                }
                List<string> sorted = labels.Values.ToList();
                sorted.Sort(System.StringComparer.Ordinal);
                return sorted;
            }
        }

        private static string ReplaceRefs(string body, HashSet<string> local, System.Func<string, string> label) =>
            LocalRef.Replace(body, m => local.Contains(m.Groups[1].Value) ? "{L:" + label(m.Groups[1].Value) + "}" : m.Value);

        private static string Hash(MD5 md5, string s)
        {
            byte[] bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(s));
            var sb = new StringBuilder(32);
            foreach (byte x in bytes)
                sb.Append(x.ToString("x2"));
            return sb.ToString();
        }
    }
}
