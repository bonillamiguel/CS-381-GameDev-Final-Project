using System;
using UnityEngine;

namespace Game.LeetGrind
{
    /// <summary>
    /// Tunables for CppRunner (a plain serializable class, held by the code editor as a [SerializeField]).
    /// </summary>
    [Serializable]
    public class CppRunnerSettings
    {
        [Tooltip("Seconds g++ gets to compile before it (and everything it started) is killed.")]
        [Min(1f)] public float compileTimeoutSeconds = 30f;

        [Tooltip("Seconds the compiled program gets to run before it (and anything it started) is killed.")]
        [Min(0.5f)] public float runTimeoutSeconds = 5f;

        [Tooltip("g++ options before '-o prog.exe main.cpp'. -static: the program needs no DLLs; no caret or colour " +
                 "in the errors; at most 10 errors.")]
        public string compilerArguments =
            "-std=c++17 -O1 -static -pipe -fno-diagnostics-show-caret -fdiagnostics-color=never -fmax-errors=10";

        [Tooltip("Stdout and stderr are each cut to this many characters.")]
        [Min(1024)] public int maxOutputChars = 65536;

        [Tooltip("Path of g++.exe relative to StreamingAssets (w64devkit, x64).")]
        public string compilerRelativePath = "cpp/bin/g++.exe";
    }
}
