// Copyright 2017 Google LLC
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//      http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

public class VideoPlayerDeviceInterface : componentInterface {

  public string vidFilename;
  public Renderer videoSurface;
  public GameObject vidQuad;
  AudioSource source;
  VideoPlayer player;
  VideoPlayerUI vidUI;

  bool loading = false;
  bool loaded = false;
  public bool playing = false;

  void Awake() {
    source = GetComponent<AudioSource>();
    vidUI = GetComponentInChildren<VideoPlayerUI>();
  }

  tooltips _tooltip;
  public void Autoplay(string file, tooltips _t) {
    videoSurface.material.SetColor("_TintColor", new Color32(0x9A, 0x9A, 0x9A, 0x80));
    _tooltip = _t;
    vidFilename = file;
    togglePlay();
    vidUI.updateControlQuad();
    vidUI.controlQuad.SetActive(false);
    vidUI.controlRends[0].material.SetFloat("_EmissionGain", 0f);
  }

  void endPlayback() {
    playing = false;
    if (player != null) player.Stop();
    vidQuad.SetActive(false);
    vidUI.Reset();
    masterControl.instance.toggleInstrumentVolume(true);
    if (_tooltip != null) _tooltip.ToggleVideo(false);
  }

  public void togglePlay() {
    playing = !playing;
    if (playing) {
      if (loaded) {
        vidQuad.SetActive(true);
        player.Play();
        masterControl.instance.toggleInstrumentVolume(false);
      } else if (!loading) StartCoroutine(movieRoutine());
    } else if (loaded) {
      player.Pause();
      masterControl.instance.toggleInstrumentVolume(true);
    }
  }

  void OnDisable() {
    if (player != null) {
      endPlayback();
      player.loopPointReached -= onVideoEnd;
      player.errorReceived -= onVideoError;
      Destroy(player);
      player = null;
      videoSurface.material.mainTexture = null;
    }
    loading = false;
    loaded = false;
    playing = false;
    masterControl.instance.toggleInstrumentVolume(true);
  }

  void onVideoEnd(VideoPlayer p) {
    if (loaded && playing) endPlayback();
  }

  bool failed = false;
  void onVideoError(VideoPlayer p, string message) {
    Debug.Log("Video error (" + vidFilename + "): " + message);
    failed = true;
  }

  // The original clips were Theora (.ogv) played through MovieTexture, which no longer
  // exists. They are shipped as H.264 .mp4 instead; old references are redirected here.
  string videoUrl() {
    string file = System.IO.Path.ChangeExtension(vidFilename, ".mp4");
    string path = Application.streamingAssetsPath + "/" + file;
    // On Android streamingAssetsPath is already a jar:file:// URL into the APK.
    if (path.Contains("://")) return path;
    return new System.Uri(path).AbsoluteUri;
  }

  IEnumerator movieRoutine() {
    loading = true;
    failed = false;

    player = gameObject.AddComponent<VideoPlayer>();
    player.playOnAwake = false;
    player.isLooping = false;
    player.waitForFirstFrame = true;
    player.skipOnDrop = true;
    player.source = VideoSource.Url;
    player.url = videoUrl();
    player.renderMode = VideoRenderMode.MaterialOverride;
    player.targetMaterialRenderer = videoSurface;
    player.targetMaterialProperty = "_MainTex";
    player.audioOutputMode = VideoAudioOutputMode.AudioSource;
    player.controlledAudioTrackCount = 1;
    player.EnableAudioTrack(0, true);
    player.SetTargetAudioSource(0, source);
    player.loopPointReached += onVideoEnd;
    player.errorReceived += onVideoError;

    player.Prepare();
    while (!player.isPrepared && !failed) {
      yield return null;
    }

    loading = false;
    if (failed) {
      Destroy(player);
      player = null;
      endPlayback();
      yield break;
    }

    loaded = true;
    if (playing) {
      vidQuad.SetActive(true);
      player.Play();
      masterControl.instance.toggleInstrumentVolume(false);
    } else {
      vidQuad.SetActive(false);
    }
  }
}
