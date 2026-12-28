// Controller and headset access through Unity's XR input subsystem (OpenXR).
// Replaces the OpenVR-specific SteamVR_Controller API the project used originally.
//
// Mapping (Steam Frame controller, Oculus Touch-style layouts work the same way):
//   trigger            -> grab / interact
//   thumbstick         -> what used to be the touchpad position while holding an object
//   primary button     -> open / close the instrument menu   (A on right, d-pad down on left)
//   secondary / menu   -> context action: copy, delete, multiselect, show tips
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class xrHand {
  public readonly XRNode node;

  public float trigger;
  public Vector2 stick;
  public bool triggerPressed, triggerDown, triggerUp;
  public bool primaryPressed, primaryDown, primaryUp;
  public bool secondaryPressed, secondaryDown, secondaryUp;

  int lastFrame = -1;
  InputDevice device;

  const float triggerOn = 0.55f, triggerOff = 0.35f;

  static readonly InputFeatureUsage<bool>[] secondaryUsages = {
    CommonUsages.secondaryButton,
    CommonUsages.menuButton,
    new InputFeatureUsage<bool>("BButton"),
    new InputFeatureUsage<bool>("YButton"),
  };

  public xrHand(XRNode n) {
    node = n;
  }

  public InputDevice Device {
    get {
      if (!device.isValid) device = InputDevices.GetDeviceAtXRNode(node);
      return device;
    }
  }

  public void Refresh() {
    if (lastFrame == Time.frameCount) return;
    lastFrame = Time.frameCount;

    InputDevice d = Device;
    bool valid = d.isValid;

    float t = 0;
    Vector2 s = Vector2.zero;
    bool primary = false, secondary = false;

    if (valid) {
      d.TryGetFeatureValue(CommonUsages.trigger, out t);
      d.TryGetFeatureValue(CommonUsages.primary2DAxis, out s);
      d.TryGetFeatureValue(CommonUsages.primaryButton, out primary);
      for (int i = 0; i < secondaryUsages.Length && !secondary; i++) {
        bool b;
        if (d.TryGetFeatureValue(secondaryUsages[i], out b)) secondary = b;
      }
    }

    trigger = t;
    stick = s;

    bool trig = triggerPressed ? t > triggerOff : t > triggerOn;
    triggerDown = trig && !triggerPressed;
    triggerUp = !trig && triggerPressed;
    triggerPressed = trig;

    primaryDown = primary && !primaryPressed;
    primaryUp = !primary && primaryPressed;
    primaryPressed = primary;

    secondaryDown = secondary && !secondaryPressed;
    secondaryUp = !secondary && secondaryPressed;
    secondaryPressed = secondary;
  }

  public void Haptic(float amplitude, float duration) {
    InputDevice d = Device;
    if (d.isValid) d.SendHapticImpulse(0, Mathf.Clamp01(amplitude), duration);
  }
}

public static class xrInput {
  static readonly xrHand leftHand = new xrHand(XRNode.LeftHand);
  static readonly xrHand rightHand = new xrHand(XRNode.RightHand);
  static readonly xrHand noHand = new xrHand((XRNode)(-1));
  static readonly List<XRInputSubsystem> subsystems = new List<XRInputSubsystem>();
  static bool initialized = false;
  static InputDevice head;

  // index values match SteamVR_TrackedObject.EIndex
  public static xrHand Hand(int index) {
    xrHand h = index == 1 ? leftHand : index == 2 ? rightHand : noHand;
    if (h != noHand) h.Refresh();
    return h;
  }

  public static void Init() {
    if (initialized) return;
    initialized = true;
    SetFloorOrigin();
    SubsystemManager.afterReloadSubsystems += SetFloorOrigin;
  }

  // The scene is authored for room-scale: y = 0 is the floor.
  static void SetFloorOrigin() {
    SubsystemManager.GetSubsystems(subsystems);
    for (int i = 0; i < subsystems.Count; i++) {
      subsystems[i].TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
    }
  }

  public static bool TryGetPose(SteamVR_TrackedObject.EIndex index, out Vector3 pos, out Quaternion rot) {
    pos = Vector3.zero;
    rot = Quaternion.identity;
    Init();

    if (index == SteamVR_TrackedObject.EIndex.Hmd) {
      if (!head.isValid) head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
      if (!head.isValid) head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
      if (!head.isValid) return false;
      bool ok = head.TryGetFeatureValue(CommonUsages.centerEyePosition, out pos) || head.TryGetFeatureValue(CommonUsages.devicePosition, out pos);
      ok &= head.TryGetFeatureValue(CommonUsages.centerEyeRotation, out rot) || head.TryGetFeatureValue(CommonUsages.deviceRotation, out rot);
      return ok;
    }

    xrHand h = index == SteamVR_TrackedObject.EIndex.LeftHand ? leftHand : index == SteamVR_TrackedObject.EIndex.RightHand ? rightHand : null;
    if (h == null) return false;
    InputDevice d = h.Device;
    if (!d.isValid) return false;
    return d.TryGetFeatureValue(CommonUsages.devicePosition, out pos) && d.TryGetFeatureValue(CommonUsages.deviceRotation, out rot);
  }

  public static bool headsetPresent {
    get {
      Vector3 p;
      Quaternion r;
      return TryGetPose(SteamVR_TrackedObject.EIndex.Hmd, out p, out r);
    }
  }
}
