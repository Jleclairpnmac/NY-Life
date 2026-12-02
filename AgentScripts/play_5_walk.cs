using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using NycGame.Player;

InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
var player = Object.FindAnyObjectByType<PlayerController>();
player.Teleport(new Vector3(415f, 0.2f, 262f), 0f);
InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
return $"teleported to {player.transform.position}; holding W";
