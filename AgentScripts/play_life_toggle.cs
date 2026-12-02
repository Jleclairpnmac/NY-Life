using UnityEngine;
using NycGame.Life;

var life = Object.FindAnyObjectByType<CityLife>(FindObjectsInactive.Include);
var pigeons = Object.FindAnyObjectByType<PigeonFlocks>(FindObjectsInactive.Include);
bool on = !life.gameObject.activeSelf;
life.gameObject.SetActive(on);
pigeons.gameObject.SetActive(on);
return $"life now {(on ? "ON" : "OFF")}; fps before toggle {1f / Time.smoothDeltaTime:F1} frame={Time.frameCount} t={Time.time:F1} realtime={Time.realtimeSinceStartup:F1}";
