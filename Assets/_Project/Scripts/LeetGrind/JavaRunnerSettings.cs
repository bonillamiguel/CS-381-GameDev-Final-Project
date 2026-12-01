using System;
using UnityEngine;

namespace Game.LeetGrind
{
    /// <summary>
    /// Tunables for JavaRunner. A plain serializable class, so whatever runs Java (the code editor, a test) holds one as a
    /// [SerializeField] and tunes it in the Inspector:
    ///   [SerializeField] private JavaRunnerSettings java = new JavaRunnerSettings();
    /// </summary>
    [Serializable]
    public class JavaRunnerSettings
    {
        [Tooltip("Seconds before the run is stopped and the java process (and anything it started) is killed.")]
        [Min(0.5f)] public float timeoutSeconds = 5f;

        [Tooltip("JVM options before Main.java. Serial GC + C1 only start faster; -Xmx caps memory.")]
        public string jvmArguments = "-Xmx256m -Xss16m -XX:+UseSerialGC -XX:TieredStopAtLevel=1 -Xshare:auto " +
                                     "-Dfile.encoding=UTF-8 -Dstdout.encoding=UTF-8 -Dstderr.encoding=UTF-8";

        [Tooltip("Stdout and stderr are each cut to this many characters (an endless print loop can't eat memory).")]
        [Min(1024)] public int maxOutputChars = 65536;

        [Tooltip("Path of java.exe relative to StreamingAssets.")]
        public string javaRelativePath = "jdk/bin/java.exe";
    }
}
