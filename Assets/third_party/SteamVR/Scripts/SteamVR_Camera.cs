// Placeholder kept so prefabs referencing the old SteamVR component still load.
// Stereo rendering is handled by Unity's XR display subsystem (OpenXR); head tracking by
// the SteamVR_TrackedObject on the parent "head" transform.
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class SteamVR_Camera : MonoBehaviour {
  [SerializeField] Transform _head;
  [SerializeField] Transform _ears;
  public bool wireframe = false;

  public Transform head { get { return _head; } }
  public Transform ears { get { return _ears; } }

  void Awake() {
    // The old rig kept an empty camera on the head to clear the desktop companion window.
    // With XR rendering it would just draw an extra, empty stereo pass.
    if (_head != null) {
      Camera headCam = _head.GetComponent<Camera>();
      if (headCam != null && headCam.cullingMask == 0) headCam.enabled = false;
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    // No HDR post effects run on the standalone headset; skip the HDR target and its blit.
    GetComponent<Camera>().allowHDR = false;
#endif
  }
}
