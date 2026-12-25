using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FrogsNLogs.EditorTools
{
    // PhotoPermission (added Dec 2026): iPhone and iPad ask before an app may add a picture to Photos,
    // and won't even ask without a reason to show. Photo mode's share sheet has "Save Image" on it,
    // so the reason goes into the Xcode project's Info.plist here. (Written as plain text, so this
    // compiles on build machines without the iOS tools.)
    public class PhotoPermission : IPostprocessBuildWithReport
    {
        private const string Key = "NSPhotoLibraryAddUsageDescription";
        private const string Reason = "Saves the pictures you take in photo mode to your photos.";

        public int callbackOrder { get { return 50; } }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS) return;
            string path = Path.Combine(report.summary.outputPath, "Info.plist");
            if (!File.Exists(path)) { Debug.LogWarning("[FrogsApp] No Info.plist at " + path); return; }
            string text = File.ReadAllText(path);
            if (text.Contains(Key)) return;
            int end = text.LastIndexOf("</dict>", System.StringComparison.Ordinal);
            if (end < 0) { Debug.LogWarning("[FrogsApp] Info.plist isn't laid out as expected"); return; }
            File.WriteAllText(path, text.Insert(end, "  <key>" + Key + "</key>\n    <string>" + Reason + "</string>\n  "));
            Debug.Log("[FrogsApp] Info.plist: photo mode may add pictures to Photos");
        }
    }
}
