using UnityEngine;
using NycGame.Player;
using NycGame.World;

// Play mode. Phase 1 (no Temp/shop_walk_phase file): walk through every shop door and back out with the
// CharacterController, then park the player inside the first shop. Phase 2 (next call, after physics has run):
// check the area tracker reports Shop, then move back to the sidewalk for phase 3 to report Street.
UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState());
var player = Object.FindAnyObjectByType<PlayerController>();
var cc = player.GetComponent<CharacterController>();
var tracker = player.GetComponent<AreaTracker>();
var shops = GameObject.Find("Shops").transform;
string phaseFile = System.IO.Path.GetFullPath("Temp/shop_walk_phase");
int phase = System.IO.File.Exists(phaseFile) ? int.Parse(System.IO.File.ReadAllText(phaseFile)) : 1;
var sb = new System.Text.StringBuilder();
Transform first = shops.GetChild(0);
Vector3 Inside(Transform shop) => shop.Find("Door").position - shop.Find("Door").forward * 4f + Vector3.up * 0.1f;
Vector3 Outside(Transform shop) => shop.Find("Door").position + shop.Find("Door").forward * 2f + Vector3.up * 0.1f;

if (phase == 1)
{
    int passed = 0;
    foreach (Transform shop in shops)
    {
        var door = shop.Find("Door");
        var zone = shop.GetComponentInChildren<AreaZone>().GetComponent<BoxCollider>();
        player.Teleport(Outside(shop), Quaternion.LookRotation(-door.forward).eulerAngles.y);
        Physics.SyncTransforms();
        for (int i = 0; i < 60; i++) cc.Move(-door.forward * 0.1f + Vector3.down * 0.02f);
        Physics.SyncTransforms();
        bool inside = zone.bounds.Contains(player.transform.position + Vector3.up * 0.5f);
        var inPos = player.transform.position;
        for (int i = 0; i < 70; i++) cc.Move(door.forward * 0.1f + Vector3.down * 0.02f);
        bool outside = Vector3.Dot(player.transform.position - door.position, door.forward) > 1f;
        if (inside && outside) passed++;
        sb.AppendLine($"{shop.name}: in={(inside ? "PASS" : "FAIL")} ({inPos}) out={(outside ? "PASS" : "FAIL")}");
    }
    sb.AppendLine($"walk-through {passed}/{shops.childCount}");
    player.Teleport(Inside(first), 0f);
    System.IO.File.WriteAllText(phaseFile, "2");
}
else if (phase == 2)
{
    sb.AppendLine($"inside {first.name}: area={tracker.Current} ambience={tracker.CurrentZone?.ambience} {(tracker.Current == Area.Shop ? "PASS" : "FAIL")}");
    var interior = first.Find("Interior").gameObject;
    sb.AppendLine($"interior active={interior.activeSelf}");
    player.Teleport(Outside(first) + first.Find("Door").forward * 2f, 0f);
    System.IO.File.WriteAllText(phaseFile, "3");
}
else
{
    sb.AppendLine($"back outside: area={tracker.Current} {(tracker.Current == Area.Street ? "PASS" : "FAIL")}");
    int active = 0;
    foreach (Transform shop in shops) if (shop.Find("Interior").gameObject.activeSelf) active++;
    sb.AppendLine($"interiors active near {first.name}: {active}/{shops.childCount}");
    System.IO.File.Delete(phaseFile);
}
return sb.ToString();
