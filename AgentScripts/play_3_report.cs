using UnityEngine;
using UnityEngine.SceneManagement;
using NycGame.Player;
using NycGame.Elevators;
using NycGame.World;

var sb = new System.Text.StringBuilder();
for (int i = 0; i < SceneManager.sceneCount; i++) sb.Append(SceneManager.GetSceneAt(i).name + (SceneManager.GetSceneAt(i).isLoaded ? "(loaded) " : " "));
var player = Object.FindAnyObjectByType<PlayerController>();
var elevator = Object.FindAnyObjectByType<Elevator>();
sb.AppendLine();
sb.AppendLine($"player {player.transform.position} riding {player.IsRiding} parent {player.transform.parent?.name ?? "none"} grounded {player.IsGrounded} area {player.GetComponent<AreaTracker>()?.Current}");
sb.AppendLine($"elevator state {elevator.Machine.State} floor {elevator.Machine.CurrentFloor} target {elevator.Machine.TargetFloor} doorOpen {elevator.Machine.DoorOpen01:F2}");
return sb.ToString();
