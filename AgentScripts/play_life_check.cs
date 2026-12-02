using UnityEngine;
using NycGame.Life;

var life = Object.FindAnyObjectByType<CityLife>();
if (life == null) return "no CityLife in loaded scenes";
var sb = new System.Text.StringBuilder();
float avgSpeed = 0f; int moving = 0;
if (life.Traffic != null)
    foreach (var c in life.Traffic.Cars) { avgSpeed += c.speed; if (c.speed > 1f) moving++; }
if (life.CarCount > 0) avgSpeed /= life.CarCount;
int walking = 0, waiting = 0;
if (life.People != null)
    foreach (var p in life.People.People) { if (p.speed > 0.1f) walking++; if (p.state == PedState.Waiting) waiting++; }
int pigeons = 0;
foreach (var a in Object.FindObjectsByType<Animator>()) if (a.gameObject.activeInHierarchy && a.runtimeAnimatorController != null && a.runtimeAnimatorController.name == "Pigeon") pigeons++;
sb.AppendLine($"enabled={life.enabled} cars={life.CarCount} moving={moving} avgSpeed={avgSpeed:F1} people={life.PeopleCount} walking={walking} waiting={waiting} pigeons={pigeons}");
sb.AppendLine($"sim={life.SimMilliseconds:F2}ms fps={1f / Time.smoothDeltaTime:F0} quality={QualitySettings.GetQualityLevel()} t={Time.time:F0}");
int sources = 0, playing = 0;
foreach (var s in Object.FindObjectsByType<AudioSource>()) { sources++; if (s.isPlaying && s.volume > 0.001f) playing++; }
sb.AppendLine($"audioSources={sources} audible={playing} fpsOverlay={(Object.FindAnyObjectByType<NycGame.UI.FpsOverlay>(FindObjectsInactive.Include) != null)} footsteps={(Object.FindAnyObjectByType<NycGame.Audio.Footsteps>() != null)}");
var player = GameObject.FindWithTag("Player");
sb.AppendLine($"player={(player ? player.transform.position.ToString() : "?")}");
return sb.ToString();
