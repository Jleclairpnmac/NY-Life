using UnityEngine;
using NycGame.Player;
using NycGame.Elevators;

var player = Object.FindAnyObjectByType<PlayerController>();
var elevator = Object.FindAnyObjectByType<Elevator>();
var panel = System.Array.Find(Object.FindObjectsByType<ElevatorButton>(), b => b.name.Contains("CarPanel"));
string before = $"at floor {elevator.Machine.CurrentFloor}, player y {player.transform.position.y:F2}, canInteract {panel.CanInteract}, prompt '{panel.Prompt}'";
panel.Interact();
return before + $"; pressed -> state {elevator.Machine.State}";
