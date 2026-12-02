using NUnit.Framework;
using NycGame.Elevators;

namespace NycGame.Tests
{
    public class ElevatorStateMachineTests
    {
        const float Door = 1f;
        const float Travel = 8f;

        static ElevatorStateMachine Make() => new ElevatorStateMachine(Door, Travel);

        static void Run(ElevatorStateMachine e, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.05f) e.Tick(0.05f);
        }

        [Test]
        public void StartsIdleOnLobbyWithDoorsClosed()
        {
            var e = Make();
            Assert.AreEqual(ElevatorState.Idle, e.State);
            Assert.AreEqual(0, e.CurrentFloor);
            Assert.AreEqual(0f, e.DoorOpen01);
        }

        [Test]
        public void CallOnCurrentFloor_OpensDoors()
        {
            var e = Make();
            e.Call(0);
            Run(e, Door + 0.1f);
            Assert.AreEqual(ElevatorState.Open, e.State);
            Assert.AreEqual(1f, e.DoorOpen01, 0.001f);
        }

        [Test]
        public void SelectOther_ClosesThenWaitsForDestination()
        {
            var e = Make();
            int requested = -1;
            e.DestinationRequested += f => requested = f;
            e.Call(0);
            Run(e, Door + 0.1f);

            e.SelectOther();
            Run(e, Door + 0.1f);

            Assert.AreEqual(ElevatorState.AwaitingDestination, e.State);
            Assert.AreEqual(1, requested);
            Run(e, 5f);
            Assert.AreEqual(ElevatorState.AwaitingDestination, e.State, "must not move before ready");
        }

        [Test]
        public void DestinationReady_MovesArrivesAndOpens()
        {
            var e = Make();
            int arrived = -1;
            e.Arrived += f => arrived = f;
            e.Call(0);
            Run(e, Door + 0.1f);
            e.SelectOther();
            Run(e, Door + 0.1f);

            e.NotifyDestinationReady(true);
            Assert.AreEqual(ElevatorState.Moving, e.State);
            Run(e, Travel / 2f);
            Assert.That(e.Travel01, Is.InRange(0.3f, 0.7f));
            Run(e, Travel / 2f + Door + 0.2f);

            Assert.AreEqual(1, arrived);
            Assert.AreEqual(1, e.CurrentFloor);
            Assert.AreEqual(ElevatorState.Open, e.State);
        }

        [Test]
        public void DestinationFailed_ReopensOnOrigin()
        {
            var e = Make();
            bool failed = false;
            e.DepartureFailed += () => failed = true;
            e.Call(0);
            Run(e, Door + 0.1f);
            e.SelectOther();
            Run(e, Door + 0.1f);

            e.NotifyDestinationReady(false);
            Run(e, Door + 0.1f);

            Assert.IsTrue(failed);
            Assert.AreEqual(0, e.CurrentFloor);
            Assert.AreEqual(ElevatorState.Open, e.State);
        }

        [Test]
        public void CallFromOtherFloor_TravelsThenOpens()
        {
            var e = Make();
            e.Call(1);
            Run(e, Door + 0.1f);
            Assert.AreEqual(ElevatorState.AwaitingDestination, e.State);
            e.NotifyDestinationReady(true);
            Run(e, Travel + Door + 0.2f);
            Assert.AreEqual(1, e.CurrentFloor);
            Assert.AreEqual(ElevatorState.Open, e.State);
        }

        [Test]
        public void InputIgnoredWhileMoving()
        {
            var e = Make();
            e.Call(0);
            Run(e, Door + 0.1f);
            e.SelectOther();
            Run(e, Door + 0.1f);
            e.NotifyDestinationReady(true);
            Run(e, 1f);

            e.SelectOther();
            e.Call(0);
            Assert.AreEqual(ElevatorState.Moving, e.State);
            Assert.AreEqual(1, e.TargetFloor);
        }
    }
}
