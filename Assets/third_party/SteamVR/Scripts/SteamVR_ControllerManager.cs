// OpenXR replacement for the SteamVR plugin component of the same name.
// Drives the left/right controller objects from the OpenXR grip poses and tells
// their children which hand they belong to (see xrInput for the index values).
using UnityEngine;

public class SteamVR_ControllerManager : MonoBehaviour {
  public GameObject left, right;
  public GameObject[] objects;

  void Start() {
    xrInput.Init();
    Assign(left, SteamVR_TrackedObject.EIndex.LeftHand);
    Assign(right, SteamVR_TrackedObject.EIndex.RightHand);
  }

  void Assign(GameObject obj, SteamVR_TrackedObject.EIndex index) {
    if (obj == null) return;
    obj.SetActive(true);
    obj.BroadcastMessage("SetDeviceIndex", (int)index, SendMessageOptions.DontRequireReceiver);
  }

  void OnEnable() {
    Application.onBeforeRender += UpdatePoses;
  }

  void OnDisable() {
    Application.onBeforeRender -= UpdatePoses;
  }

  void Update() {
    UpdatePoses();
  }

  void UpdatePoses() {
    Apply(left, SteamVR_TrackedObject.EIndex.LeftHand);
    Apply(right, SteamVR_TrackedObject.EIndex.RightHand);
  }

  static void Apply(GameObject obj, SteamVR_TrackedObject.EIndex index) {
    if (obj == null) return;
    Vector3 pos;
    Quaternion rot;
    if (!xrInput.TryGetPose(index, out pos, out rot)) return;
    obj.transform.localPosition = pos;
    obj.transform.localRotation = rot;
  }
}
