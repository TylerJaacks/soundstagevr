// Builds the Android (arm64, OpenXR) player for Valve's Steam Frame.
//
//   Editor menu:   SoundStage > Build Steam Frame APK
//   Command line:  Unity -batchmode -quit -projectPath . -buildTarget Android
//                        -executeMethod SteamFrameBuild.BuildFromCommandLine
//
// Settings follow Valve's Unity guidance for Steam Frame: OpenXR, IL2CPP, ARM64,
// Vulkan, minimum Android 10 (API 29), Steam Frame controller interaction profile.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

public static class SteamFrameBuild {
  const string outputPath = "Build/Android/SoundStage.apk";
  const string applicationId = "com.soundstagevr.soundstage";
  const string openXRLoader = "UnityEngine.XR.OpenXR.OpenXRLoader";
  const string bundledContent = "Assets/StreamingAssets/content";

  // OpenXR features to switch on for Android, by feature id.
  static readonly string[] enabledFeatures = {
    "com.valvesoftware.openxr.utils.frame_controller",          // Steam Frame controllers
    "com.unity.openxr.feature.input.oculustouch",               // Frame controllers' default compatibility profile
    "com.unity.openxr.feature.input.khrsimpleprofile",
    "com.valvesoftware.openxr.utils.validation",                // Valve's project checks for Lepton (Steam Frame's Android layer)
  };

  [MenuItem("SoundStage/Configure Project for Steam Frame")]
  public static void Configure() {
    ConfigurePlayer();
    ConfigureXR();
    ConfigurePlugins();
    AssetDatabase.SaveAssets();
  }

  [MenuItem("SoundStage/Build Steam Frame APK")]
  public static void Build() {
    if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) {
      EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
    }
    Configure();
    ConfigureAndroidTools();

    bool hadContent = Directory.Exists(bundledContent);
    try {
      StageBundledContent();

      Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
      BuildPlayerOptions options = new BuildPlayerOptions();
      options.scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
      options.locationPathName = outputPath;
      options.target = BuildTarget.Android;
      options.targetGroup = BuildTargetGroup.Android;
      options.options = BuildOptions.None;

      BuildReport report = BuildPipeline.BuildPlayer(options);
      BuildSummary summary = report.summary;
      Debug.Log("Steam Frame build " + summary.result + ": " + summary.outputPath + " (" + (summary.totalSize / (1024 * 1024)) + " MB, " + summary.totalErrors + " errors)");
      if (summary.result != BuildResult.Succeeded) throw new Exception("Steam Frame build failed: " + summary.result);
    } finally {
      if (!hadContent) {
        FileUtil.DeleteFileOrDirectory(bundledContent);
        FileUtil.DeleteFileOrDirectory(bundledContent + ".meta");
        AssetDatabase.Refresh();
      }
    }
  }

  public static void BuildFromCommandLine() {
    try {
      Build();
    } catch (Exception e) {
      Debug.LogError(e);
      EditorApplication.Exit(1);
    }
  }

  static void ConfigurePlayer() {
    NamedBuildTarget android = NamedBuildTarget.Android;

    PlayerSettings.SetApplicationIdentifier(android, applicationId);
    PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
    PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
    PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
    PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

    PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
    PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });

    PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

    // Microphone input and the sampler/recorder devices.
    PlayerSettings.Android.forceInternetPermission = false;
  }

  static void ConfigureXR() {
    // XR Plug-in Management: load OpenXR at startup on Android.
    XRGeneralSettingsPerBuildTarget perTarget;
    if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out perTarget) || perTarget == null) {
      Directory.CreateDirectory("Assets/XR");
      perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
      AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
      EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
    }

    if (!perTarget.HasSettingsForBuildTarget(BuildTargetGroup.Android)) perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);
    if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android)) perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);

    XRGeneralSettings general = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
    general.InitManagerOnStart = true;
    XRManagerSettings manager = general.AssignedSettings;

    bool hasLoader = manager.activeLoaders.Any(l => l != null && l.GetType().FullName == openXRLoader);
    if (!hasLoader && !XRPackageMetadataStore.AssignLoader(manager, openXRLoader, BuildTargetGroup.Android)) {
      throw new Exception("Could not assign the OpenXR loader for Android");
    }
    EditorUtility.SetDirty(general);
    EditorUtility.SetDirty(manager);
    EditorUtility.SetDirty(perTarget);

    // OpenXR settings for Android.
    OpenXRSettings settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
    if (settings == null) throw new Exception("OpenXR settings for Android are missing");

    // The project's shaders predate single-pass stereo, so render each eye separately.
    settings.renderMode = OpenXRSettings.RenderMode.MultiPass;
    settings.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.None;

    UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
    foreach (OpenXRFeature feature in settings.GetFeatures()) {
      string id = FeatureId(feature);
      if (id == null) continue;
      if (enabledFeatures.Contains(id)) feature.enabled = true;
      // Valve: Meta-specific features stop apps loading into VR on Steam Frame.
      else if (id.IndexOf("meta", StringComparison.OrdinalIgnoreCase) >= 0 || id.IndexOf("oculusquest", StringComparison.OrdinalIgnoreCase) >= 0) feature.enabled = false;
      EditorUtility.SetDirty(feature);
    }
    EditorUtility.SetDirty(settings);

    foreach (string id in enabledFeatures) {
      if (!settings.GetFeatures().Any(f => FeatureId(f) == id && f.enabled)) Debug.LogWarning("OpenXR feature not available: " + id);
    }
  }

  static string FeatureId(OpenXRFeature feature) {
    if (feature == null) return null;
    var attr = (UnityEditor.XR.OpenXR.Features.OpenXRFeatureAttribute)Attribute.GetCustomAttribute(feature.GetType(), typeof(UnityEditor.XR.OpenXR.Features.OpenXRFeatureAttribute));
    return attr != null ? attr.FeatureId : null;
  }

  // Native DSP library: prebuilt per platform (see Native/SoundStageNative).
  static void ConfigurePlugins() {
    PluginImporter so = AssetImporter.GetAtPath("Assets/Plugins/Android/libs/arm64-v8a/libSoundStageNative.so") as PluginImporter;
    if (so == null) throw new Exception("libSoundStageNative.so is missing. Build it from Native/SoundStageNative with the Android NDK.");
    if (so.GetCompatibleWithAnyPlatform() || !so.GetCompatibleWithPlatform(BuildTarget.Android) || so.GetPlatformData(BuildTarget.Android, "CPU") != "ARM64") {
      so.SetCompatibleWithAnyPlatform(false);
      so.SetCompatibleWithEditor(false);
      so.SetCompatibleWithPlatform(BuildTarget.Android, true);
      so.SetPlatformData(BuildTarget.Android, "CPU", "ARM64");
      so.SaveAndReimport();
    }

    PluginImporter dll = AssetImporter.GetAtPath("Assets/Plugins/x86_64/SoundStageNative.dll") as PluginImporter;
    if (dll != null && (dll.GetCompatibleWithAnyPlatform() || !dll.GetCompatibleWithEditor())) {
      dll.SetCompatibleWithAnyPlatform(false);
      dll.SetCompatibleWithEditor(true);
      dll.SetEditorData("OS", "Windows");
      dll.SetEditorData("CPU", "x86_64");
      dll.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, true);
      dll.SaveAndReimport();
    }
  }

  // Use an Android SDK / NDK / JDK from the environment when the editor has none configured
  // (for example when the Hub's Android SDK modules are not installed).
  static void ConfigureAndroidTools() {
    UseIfUnset("SDK", UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath, new[] { "UNITY_ANDROID_SDK", "ANDROID_SDK_ROOT", "ANDROID_HOME" }, p => UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = p);
    UseIfUnset("NDK", UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath, new[] { "UNITY_ANDROID_NDK" }, p => UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = p);
    UseIfUnset("JDK", UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath, new[] { "UNITY_ANDROID_JDK" }, p => UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = p);
    Debug.Log("Android tools: SDK=" + UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath + " NDK=" + UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath + " JDK=" + UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath);
  }

  static void UseIfUnset(string label, string current, string[] envVars, Action<string> set) {
    if (!string.IsNullOrEmpty(current) && Directory.Exists(current)) return;
    foreach (string v in envVars) {
      string p = Environment.GetEnvironmentVariable(v);
      if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) {
        set(p);
        return;
      }
    }
    Debug.LogWarning("No Android " + label + " configured. Set " + envVars[0] + " or install it through the Unity Hub.");
  }

  // The desktop build reads the "Samples" and "Examples" folders next to the executable.
  // For Android they are packed into the APK and unpacked on first launch (see appPaths).
  static void StageBundledContent() {
    FileUtil.DeleteFileOrDirectory(bundledContent);
    Directory.CreateDirectory(bundledContent);
    CopyDirectory("Samples", bundledContent + "/samples");
    CopyDirectory("Examples", bundledContent + "/examples");
    AssetDatabase.Refresh();
  }

  static void CopyDirectory(string from, string to) {
    if (!Directory.Exists(from)) throw new Exception("Missing folder: " + from);
    Directory.CreateDirectory(to);
    foreach (string file in Directory.GetFiles(from)) {
      if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
      File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);
    }
    foreach (string dir in Directory.GetDirectories(from)) {
      CopyDirectory(dir, Path.Combine(to, Path.GetFileName(dir)));
    }
  }
}
