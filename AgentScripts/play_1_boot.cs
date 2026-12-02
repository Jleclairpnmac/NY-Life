using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using NycGame.UI;
using NycGame.Player;

var sb = new System.Text.StringBuilder();
for (int i = 0; i < SceneManager.sceneCount; i++) sb.Append(SceneManager.GetSceneAt(i).name + (SceneManager.GetSceneAt(i).isLoaded ? "(loaded) " : " "));
var player = Object.FindAnyObjectByType<PlayerController>();
sb.AppendLine();
sb.AppendLine($"player {(player ? player.transform.position.ToString() : "MISSING")} grounded {player?.IsGrounded} ui {(GameUI.Instance ? "ok" : "MISSING")} playing {GameUI.Instance?.IsPlaying}");
var setMode = typeof(GameUI).GetMethod("SetMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var modeType = typeof(GameUI).GetNestedType("Mode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
setMode.Invoke(GameUI.Instance, new[] { System.Enum.Parse(modeType, "Playing") });
InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
sb.AppendLine($"now playing {GameUI.Instance.IsPlaying}; pressing W; fps {1f / Time.smoothDeltaTime:F0}");
return sb.ToString();
