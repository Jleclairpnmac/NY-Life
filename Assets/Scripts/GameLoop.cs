using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum RunState { Ready, Running, Won, Lost }

public class GameLoop : MonoBehaviour
{
    public static GameLoop Instance { get; private set; }

    [SerializeField] int coinsToWin = 8;
    [SerializeField] float runSeconds = 45f;

    public RunState State { get; private set; } = RunState.Ready;
    public int CoinsCollected { get; private set; }
    public int CoinsToWin => coinsToWin;
    public float TimeRemaining { get; private set; }
    public event Action<RunState> StateChanged;
    public event Action ProgressChanged;

    void Awake()
    {
        Instance = this;
        TimeRemaining = runSeconds;
    }

    void Update()
    {
        if (State != RunState.Running) return;
        TimeRemaining -= Time.deltaTime;
        ProgressChanged?.Invoke();
        if (TimeRemaining <= 0f)
        {
            TimeRemaining = 0f;
            Lose();
        }
    }

    public void StartRun()
    {
        if (State != RunState.Ready) return;
        CoinsCollected = 0;
        TimeRemaining = runSeconds;
        Set(RunState.Running);
        ProgressChanged?.Invoke();
    }

    public void CollectCoin()
    {
        if (State != RunState.Running) return;
        CoinsCollected++;
        ProgressChanged?.Invoke();
        if (CoinsCollected >= coinsToWin) Win();
    }

    public void HitHazard()
    {
        if (State != RunState.Running) return;
        Lose();
    }

    public void Win()
    {
        if (State != RunState.Running) return;
        Set(RunState.Won);
    }

    public void Lose()
    {
        if (State != RunState.Running) return;
        Set(RunState.Lost);
    }

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void Set(RunState s)
    {
        State = s;
        StateChanged?.Invoke(s);
    }
}
