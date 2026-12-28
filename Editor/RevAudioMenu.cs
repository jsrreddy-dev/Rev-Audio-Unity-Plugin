using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RevAudio
{
    static class RevAudioMenu
    {
        internal static string GuidePath => Path.Combine(UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(RevEngine).Assembly).resolvedPath, "Guide.html");

        [MenuItem("Help/Rev Audio Guide")]
        static void OpenGuide() => Application.OpenURL(new Uri(GuidePath).AbsoluteUri);
    }
}
