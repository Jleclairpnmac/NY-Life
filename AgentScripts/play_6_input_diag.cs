using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using NycGame.Player;
using NycGame.UI;

var player = Object.FindAnyObjectByType<PlayerController>();
var setMode = typeof(GameUI).GetMethod("SetMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var modeType = typeof(GameUI).GetNestedType("Mode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
string wasPlaying = GameUI.Instance.IsPlaying.ToString();
setMode.Invoke(GameUI.Instance, new[] { System.Enum.Parse(modeType, "Playing") });
InputState.Change(Keyboard.current, new KeyboardState(Key.W));
return $"wasPlaying {wasPlaying} nowPlaying {GameUI.Instance.IsPlaying} W {Keyboard.current.wKey.isPressed} move {GameInput.Move.ReadValue<Vector2>()} enabled {GameInput.Move.enabled} pos {player.transform.position} timeScale {Time.timeScale}";
