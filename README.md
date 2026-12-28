This project is no longer actively developed or maintained.

# SoundStage VR

SoundStage VR is a virtual reality music sandbox built specifically for room-scale VR. Whether you’re a professional DJ creating a new sound, or a hobbyist who wants to rock out on virtual drums, SoundStage gives you a diverse toolset to express yourself.

This is not an officially supported Google product.

## Requirements
* A Valve Steam Frame (native Android build), or another OpenXR headset
* Unity 6000.7.1f1 with the **Android Build Support** module (including *OpenJDK* and *Android SDK & NDK Tools*)
* Git on your `PATH` - the Unity Package Manager fetches Valve's OpenXR Utilities package from GitHub
* `adb` (Android SDK Platform-Tools) to install the build on the headset
* Only if you change the native DSP library: CMake 3.18+, Ninja and Android NDK r27c

## Building for Steam Frame
This branch ports the project from Unity 5.5 / the SteamVR plugin to Unity 6 / OpenXR and builds a native
Android (ARM64) APK for the Steam Frame, following Valve's Unity guidance: OpenXR, IL2CPP, ARM64, Vulkan,
minimum Android 10 (API 29) and the Steam Frame controller interaction profile from Valve's OpenXR Utilities package.

### 1. Get the project
```
git clone -b steamframe https://github.com/TylerJaacks/soundstagevr
```

Open the folder in Unity 6000.7.1f1 through the Unity Hub. The first import downloads the packages listed in
`Packages/manifest.json` and takes a few minutes.

### 2. Build the APK
In the editor: **SoundStage > Build Steam Frame APK**. From the command line (with the editor closed):

```
"C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -batchmode -quit -projectPath . -buildTarget Android -executeMethod SteamFrameBuild.BuildFromCommandLine -logFile Build/build.log
```

Either way the build switches the project to Android, applies the player and OpenXR settings, packs the `Samples`
and `Examples` folders into the APK and writes `Build/Android/SoundStage.apk`. The command-line build exits with a
non-zero code on failure; the reason is in `Build/build.log`. **SoundStage > Configure Project for Steam Frame**
applies the settings without building.

Unity 6000.7.1f1 needs Android NDK r27c (27.2.12479018) and JDK 17. If they were not installed through the Unity Hub,
point the build at your own copies with environment variables before starting Unity:

| Tool | Variable (first one set wins) |
| --- | --- |
| Android SDK | `UNITY_ANDROID_SDK`, `ANDROID_SDK_ROOT`, `ANDROID_HOME` |
| Android NDK | `UNITY_ANDROID_NDK` |
| JDK | `UNITY_ANDROID_JDK` |

These are only used when the editor has no path configured under *Preferences > External Tools*.

### 3. Install on the headset
Enable Developer Mode on the headset, start *Lepton Development* from the Steam library, then

```
adb connect frame
adb install -r Build/Android/SoundStage.apk
```

### Rebuilding the native DSP library (optional)
The prebuilt libraries are checked in, so this is only needed after changing the C++ source in
`Native/SoundStageNative`.

Android (ARM64), with `ANDROID_NDK` pointing at NDK r27c:

```
cmake -S Native/SoundStageNative -B Native/SoundStageNative/build/android-arm64 -G Ninja -DCMAKE_TOOLCHAIN_FILE=%ANDROID_NDK%/build/cmake/android.toolchain.cmake -DANDROID_ABI=arm64-v8a -DANDROID_PLATFORM=android-29 -DCMAKE_BUILD_TYPE=Release
cmake --build Native/SoundStageNative/build/android-arm64
copy /Y Native\SoundStageNative\build\android-arm64\libSoundStageNative.so Assets\Plugins\Android\libs\arm64-v8a\
```

(In PowerShell or a POSIX shell use `$env:ANDROID_NDK` / `$ANDROID_NDK` and `cp`.)

Windows (used by the editor): open `Native/SoundStageNative/SoundStageNative.vcxproj` in Visual Studio, build
*Release | x64* (the project targets the v140 toolset; retarget it if you only have a newer one) and copy
`x64/Release/SoundStageNative.dll` to `Assets/Plugins/x86_64/`.

## Controls and port notes
Controls (thumbstick controllers): trigger grabs and interacts, the thumbstick replaces the Vive touchpad while
holding an object, the primary button (A / d-pad down) opens the instrument menu, and the secondary or menu button
is the context action (copy, delete, multiselect, show tips).

Notes on the port:
* The native DSP library source now lives in `Native/SoundStageNative`; the Android build is produced with CMake and
  the NDK and checked in at `Assets/Plugins/Android/libs/arm64-v8a`.
* The bundled `Samples` and `Examples` folders are packed into the APK and unpacked into app storage on first launch.
  Saves, custom samples and recordings live in the app's storage under `SoundStage`.
* Tutorial videos were converted from Theora to H.264 MP4, since `MovieTexture` no longer exists.
* MIDI in/out uses a Windows-only plugin and reports no devices on Android.
* Rendering uses multi-pass stereo because the project's shaders predate single-pass instancing.

## Setup
The Unity project can run without any additional components - just open the main scene to get started.

That being said, the project is missing two third-party components available in the Unity Asset Store:

* [SE Natural Bloom & Dirty Lens](http://u3d.as/7v5) creates the glow and bloom effects seen in the released software
* [Runtime AudioClip Loader](http://u3d.as/hEP) enables MP3 sample loading and improves the performance of all sample loading

To use each of these assets, add the full asset package to the *third_party* folder. If they are not automatically replaced, remove the corresponding placeholder scripts in that same folder.

A full Windows build of the original (Unity 5.5, SteamVR) project with the third-party components is included in the *bin* folder.

### Credits
###### CREATED BY
Logan Olson

###### SOUND DESIGNER (SAMPLES)
Reek Havok

###### PROGRAMMING CONSULTANT
Giray Ozil <-iumlat

###### MUSIC CONSULTANT
Ron Fish