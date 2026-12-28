// OpenXR replacement for the SteamVR plugin component of the same name.
// The original script GUID is kept so existing scenes and prefabs keep working.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class SteamVR_TrackedObject : MonoBehaviour {
  public enum EIndex { None = -1, Hmd = 0, LeftHand = 1, RightHand = 2 }

  public EIndex index = EIndex.Hmd;
  public Transform origin;
  public bool isValid = false;

  public void SetDeviceIndex(int i) {
    if (System.Enum.IsDefined(typeof(EIndex), i)) index = (EIndex)i;
  }

  void OnEnable() {
    Application.onBeforeRender += UpdatePose;
  }

  void OnDisable() {
    Application.onBeforeRender -= UpdatePose;
    isValid = false;
  }

  void Update() {
    UpdatePose();
  }

  void UpdatePose() {
    Vector3 pos;
    Quaternion rot;
    isValid = xrInput.TryGetPose(index, out pos, out rot);
    if (!isValid) return;

    if (origin != null) {
      transform.position = origin.TransformPoint(pos);
      transform.rotation = origin.rotation * rot;
    } else {
      transform.localPosition = pos;
      transform.localRotation = rot;
    }
  }
}
