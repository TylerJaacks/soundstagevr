// Where SoundStage keeps its files on each platform.
//
// Desktop: bundled "samples" and "examples" folders sit next to the executable and user
// data lives in Documents/SoundStage (unchanged from the original release).
//
// Android (Steam Frame): there is no folder next to the executable. The bundled content is
// shipped inside the APK (StreamingAssets/content) and unpacked into the app's private
// storage on first launch so the existing System.IO-based loading code works unchanged.
using System;
using System.IO;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using System.IO.Compression;
#endif

public static class appPaths {
  const string contentFolder = "content";
  static string installRoot;

  // Folder containing the bundled "samples" and "examples" folders.
  public static string InstallRoot {
    get {
      if (installRoot == null) {
#if UNITY_ANDROID && !UNITY_EDITOR
        installRoot = Path.Combine(Application.persistentDataPath, contentFolder);
        ExtractBundledContent(installRoot);
#else
        installRoot = Directory.GetParent(Application.dataPath).FullName;
#endif
      }
      return installRoot;
    }
  }

  public static string BundledSamples { get { return Path.Combine(InstallRoot, "samples"); } }
  public static string BundledExamples { get { return Path.Combine(InstallRoot, "examples"); } }

  // Folder for saves, custom samples and recordings.
  public static string DefaultSaveDir {
    get {
#if UNITY_ANDROID && !UNITY_EDITOR
      return Path.Combine(Application.persistentDataPath, "SoundStage");
#else
      return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) + Path.DirectorySeparatorChar + "SoundStage";
#endif
    }
  }

  // Saved scenes store sample paths with whatever separator the saving platform used.
  public static string NormalizeSeparators(string path) {
    return path.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
  }

#if UNITY_ANDROID && !UNITY_EDITOR
  // On Android Application.dataPath is the APK itself, which is a zip archive. Reading it
  // directly lets us enumerate and copy the bundled folders without an index file.
  static void ExtractBundledContent(string target) {
    string stamp = Path.Combine(target, ".extracted");
    string version = Application.version + "|" + Application.buildGUID;
    try {
      if (File.Exists(stamp) && File.ReadAllText(stamp) == version) return;

      if (Directory.Exists(target)) Directory.Delete(target, true);
      Directory.CreateDirectory(target);

      string prefix = "assets/" + contentFolder + "/";
      string fullTarget = Path.GetFullPath(target) + Path.DirectorySeparatorChar;
      using (ZipArchive apk = ZipFile.OpenRead(Application.dataPath)) {
        foreach (ZipArchiveEntry entry in apk.Entries) {
          if (!entry.FullName.StartsWith(prefix, StringComparison.Ordinal)) continue;
          if (entry.FullName.EndsWith("/", StringComparison.Ordinal)) continue;

          string dest = Path.GetFullPath(Path.Combine(target, entry.FullName.Substring(prefix.Length)));
          if (!dest.StartsWith(fullTarget, StringComparison.Ordinal)) continue;
          Directory.CreateDirectory(Path.GetDirectoryName(dest));
          using (Stream src = entry.Open())
          using (FileStream dst = File.Create(dest)) {
            src.CopyTo(dst);
          }
        }
      }
      File.WriteAllText(stamp, version);
    } catch (Exception e) {
      Debug.LogError("Failed to unpack bundled samples and examples: " + e);
    }
  }
#endif
}
