using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using NycGame.Player;
using NycGame.Elevators;
using NycGame.World;

var sb = new System.Text.StringBuilder();
var player = Object.FindAnyObjectByType<PlayerController>();
sb.AppendLine($"after walking: pos {player.transform.position} speed {player.PlanarSpeed:F2} grounded {player.IsGrounded} area {player.GetComponent<AreaTracker>()?.Current}");
InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());

var elevator = Object.FindAnyObjectByType<Elevator>();
sb.AppendLine($"elevator state {elevator.Machine.State} floor {elevator.Machine.CurrentFloor} doorOpen {elevator.Machine.DoorOpen01:F2}");
player.Teleport(new Vector3(415f, 0.2f, 309.5f), 180f);
Physics.SyncTransforms();
var panel = System.Array.Find(Object.FindObjectsByType<ElevatorButton>(), b => b.name.Contains("CarPanel"));
sb.AppendLine($"panel {(panel ? panel.name : "MISSING")} canInteract {panel?.CanInteract} prompt {panel?.Prompt}");
panel?.Interact();
sb.AppendLine($"after press: state {elevator.Machine.State}");
return sb.ToString();
