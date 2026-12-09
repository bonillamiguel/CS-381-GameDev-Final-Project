using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Game.LeetGrind.EditorTools
{
    /// <summary>
    /// Cuts the bundled w64devkit (StreamingAssets/cpp, ~760 MB) down to what g++ needs to compile and link a
    /// LeetGrind program, in a built player only: the copy in Assets/StreamingAssets keeps the full kit.
    /// CppBuildTrimmer runs it after every Windows build.
    ///
    /// Kept: g++, as and ld; cc1plus, collect2 and lto-wrapper; every 64-bit header and library; the licences
    /// (COPYING.MinGW-w64-runtime.txt, src/) and VERSION.txt. Dropped: gdb, cmake, ninja, vim, nsis, ccache, make,
    /// busybox and its tools, the C and Fortran compilers, man pages, and the 32-bit (x86) multilib.
    ///
    /// Paths are relative to the cpp folder, '/'-separated; '*' matches within one name (16.2.0, x86_64-w64-mingw32).
    /// Plain C#, no UnityEditor: the toolchain test outside Unity compiles this same file.
    /// </summary>
    public static class CppToolchainTrim
    {
        /// <summary>Folders that keep only the listed names; every other file and subfolder in them goes.</summary>
        public static readonly IReadOnlyList<(string Folder, string[] Keep)> KeepOnly = new[]
        {
            ("bin", new[] { "g++.exe", "as.exe", "ld.exe" }),
            ("libexec/gcc/*/*", new[] { "cc1plus.exe", "collect2.exe", "lto-wrapper.exe", "liblto_plugin.dll" }),
        };

        /// <summary>Files and folders removed outright.</summary>
        public static readonly IReadOnlyList<string> Drop = new[]
        {
            // the kit's own shell, editor and installer bits
            "share", "etc", "Dockerfile", "w64devkit.exe", "w64devkit.ini",
            // 32-bit (x86) multilib
            "lib32", "lib/gcc/*/*/32", "lib/ldscripts/i386pe.*",
            // Fortran, ccache, cmake, pkg-config, gdb helpers
            "lib/gcc/*/*/finclude", "lib/gcc/*/*/libgfortran*", "lib/gcc/*/*/libcaf_*", "lib/gcc/*/*/*-gdb.py",
            "lib/ccache", "lib/cmake", "lib/pkgconfig",
        };

        public sealed class Result
        {
            public long BytesBefore;
            public long BytesAfter;
            public int FilesRemoved;
            public static string Megabytes(long bytes) => $"{bytes / (1024.0 * 1024.0):0} MB";
            public override string ToString() =>
                $"{Megabytes(BytesBefore)} -> {Megabytes(BytesAfter)} ({FilesRemoved} files removed)";
        }

        /// <summary>Trims the toolchain at <paramref name="root"/> (a cpp folder) in place.</summary>
        public static Result Trim(string root)
        {
            if (!Directory.Exists(root))
                throw new DirectoryNotFoundException(root);
            var result = new Result { BytesBefore = Size(root) };
            int filesBefore = CountFiles(root);

            foreach ((string folder, string[] keep) in KeepOnly)
                foreach (string dir in Expand(root, folder).Where(Directory.Exists))
                    foreach (string entry in Directory.EnumerateFileSystemEntries(dir).ToList())
                        if (!keep.Contains(Path.GetFileName(entry), StringComparer.OrdinalIgnoreCase))
                            Delete(entry);

            foreach (string pattern in Drop)
                foreach (string path in Expand(root, pattern))
                    Delete(path);

            result.BytesAfter = Size(root);
            result.FilesRemoved = filesBefore - CountFiles(root);
            return result;
        }

        /// <summary>Every existing file or folder under root matching the pattern.</summary>
        public static List<string> Expand(string root, string pattern)
        {
            var current = new List<string> { root };
            foreach (string segment in pattern.Split('/'))
            {
                var next = new List<string>();
                foreach (string dir in current.Where(Directory.Exists))
                {
                    if (!segment.Contains('*'))
                    {
                        string path = Path.Combine(dir, segment);
                        if (File.Exists(path) || Directory.Exists(path))
                            next.Add(path);
                        continue;
                    }
                    var regex = new Regex("^" + Regex.Escape(segment).Replace("\\*", ".*") + "$", RegexOptions.IgnoreCase);
                    next.AddRange(Directory.EnumerateFileSystemEntries(dir).Where(e => regex.IsMatch(Path.GetFileName(e))));
                }
                current = next;
            }
            return current;
        }

        private static void Delete(string path)
        {
            if (File.Exists(path))
            {
                File.SetAttributes(path, FileAttributes.Normal);
                File.Delete(path);
                return;
            }
            if (!Directory.Exists(path))
                return;
            foreach (string file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(path, true);
        }

        private static long Size(string root) =>
            Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);

        private static int CountFiles(string root) =>
            Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Count();
    }
}
