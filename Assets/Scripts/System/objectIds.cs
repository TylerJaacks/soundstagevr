// Stable-for-this-session integer ids for Unity objects.
//
// The project identifies devices, jacks and plugs by int (saved scenes, lookup tables).
// It used Object.GetUID() for that, which newer Unity versions replaced with the
// opaque EntityId, so ids are handed out here instead. Main thread only.
using System.Collections.Generic;
using UnityEngine;

public static class objectIds {
  static readonly Dictionary<EntityId, int> ids = new Dictionary<EntityId, int>();
  static int next = 1;

  public static int GetUID(this Object o) {
    EntityId e = o.GetEntityId();
    int id;
    if (!ids.TryGetValue(e, out id)) {
      id = next++;
      ids[e] = id;
    }
    return id;
  }
}
