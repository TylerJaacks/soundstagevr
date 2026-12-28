// Placeholder kept so prefabs referencing the old SteamVR component still load.
// Controller input now goes through xrInput.
using UnityEngine;

public class SteamVR_TrackedController : MonoBehaviour {
  public uint controllerIndex;
  public bool triggerPressed, steamPressed, menuPressed, padPressed, padTouched, gripped;

  public void SetDeviceIndex(int index) {
    controllerIndex = (uint)index;
  }
}
