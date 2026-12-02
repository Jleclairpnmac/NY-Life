using System;
using UnityEngine;

namespace NycGame.Elevators
{
    public enum ElevatorState { Idle, Opening, Open, Closing, AwaitingDestination, Moving }

    /// <summary>
    /// Two-stop elevator (floor 0 = lobby, floor 1 = penthouse). Before every departure it raises
    /// <see cref="DestinationRequested"/> and waits for <see cref="NotifyDestinationReady"/>, so the
    /// destination scene can load; a failed load reopens the doors on the origin floor.
    /// </summary>
    public class ElevatorStateMachine
    {
        readonly float doorSeconds;
        readonly float travelSeconds;

        public ElevatorState State { get; private set; } = ElevatorState.Idle;
        public int CurrentFloor { get; private set; }
        public int TargetFloor { get; private set; }
        public float DoorOpen01 { get; private set; }
        public float Travel01 { get; private set; }

        public event Action<int> DestinationRequested;
        public event Action<int> Departed;
        public event Action<int> Arrived;
        public event Action DepartureFailed;
        public event Action DoorsOpened;

        public ElevatorStateMachine(float doorSeconds, float travelSeconds)
        {
            this.doorSeconds = Mathf.Max(0.01f, doorSeconds);
            this.travelSeconds = Mathf.Max(0.01f, travelSeconds);
        }

        bool Busy => State == ElevatorState.Moving || State == ElevatorState.AwaitingDestination;

        public void Call(int floor)
        {
            if (Busy) return;
            if (floor == CurrentFloor)
            {
                if (State == ElevatorState.Idle || State == ElevatorState.Closing) State = ElevatorState.Opening;
                return;
            }
            TargetFloor = floor;
            BeginDeparture();
        }

        public void SelectOther()
        {
            if (Busy) return;
            TargetFloor = 1 - CurrentFloor;
            BeginDeparture();
        }

        public void NotifyDestinationReady(bool ok)
        {
            if (State != ElevatorState.AwaitingDestination) return;
            if (ok)
            {
                Travel01 = 0f;
                State = ElevatorState.Moving;
                Departed?.Invoke(TargetFloor);
            }
            else
            {
                TargetFloor = CurrentFloor;
                State = ElevatorState.Opening;
                DepartureFailed?.Invoke();
            }
        }

        public void Tick(float dt)
        {
            switch (State)
            {
                case ElevatorState.Opening:
                    DoorOpen01 = Mathf.MoveTowards(DoorOpen01, 1f, dt / doorSeconds);
                    if (DoorOpen01 >= 1f)
                    {
                        State = ElevatorState.Open;
                        DoorsOpened?.Invoke();
                    }
                    break;

                case ElevatorState.Closing:
                    DoorOpen01 = Mathf.MoveTowards(DoorOpen01, 0f, dt / doorSeconds);
                    if (DoorOpen01 <= 0f)
                    {
                        State = ElevatorState.AwaitingDestination;
                        DestinationRequested?.Invoke(TargetFloor);
                    }
                    break;

                case ElevatorState.Moving:
                    Travel01 = Mathf.MoveTowards(Travel01, 1f, dt / travelSeconds);
                    if (Travel01 >= 1f)
                    {
                        CurrentFloor = TargetFloor;
                        Travel01 = 0f;
                        State = ElevatorState.Opening;
                        Arrived?.Invoke(CurrentFloor);
                    }
                    break;
            }
        }

        void BeginDeparture()
        {
            if (DoorOpen01 > 0f)
            {
                State = ElevatorState.Closing;
                return;
            }
            State = ElevatorState.AwaitingDestination;
            DestinationRequested?.Invoke(TargetFloor);
        }
    }
}
