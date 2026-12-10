using System;
using UnityEngine;

namespace Game.LeetGrind
{
    /// <summary>
    /// Tunables for PythonRunner (a plain serializable class, held by the code editor as a [SerializeField]).
    /// </summary>
    [Serializable]
    public class PythonRunnerSettings
    {
        [Tooltip("Seconds before the run is stopped and the python process (and anything it started) is killed.")]
        [Min(0.5f)] public float timeoutSeconds = 5f;

        [Tooltip("Options before main.py. -I isolated (ignores PYTHON* variables and the user's site-packages), " +
                 "-B no .pyc files, -X utf8 UTF-8 everywhere.")]
        public string arguments = "-I -B -X utf8";

        [Tooltip("Stdout and stderr are each cut to this many characters.")]
        [Min(1024)] public int maxOutputChars = 65536;

        [Tooltip("Path of python.exe relative to StreamingAssets (the Windows embeddable package).")]
        public string pythonRelativePath = "python/python.exe";
    }
}
