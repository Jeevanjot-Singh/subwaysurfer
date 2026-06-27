using Game.Core;
using Game.Data;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Pure, headless tests — no scene, no PlayMode. They demonstrate that the
    /// architecture's logic is decoupled enough to verify without the Unity runtime.</summary>
    public class EventBusTests
    {
        private readonly struct Ping : IEvent { public readonly int N; public Ping(int n) { N = n; } }

        [SetUp] public void Clear() => EventBus.Clear();

        [Test]
        public void Publish_InvokesSubscriber()
        {
            int got = 0;
            void H(Ping p) => got = p.N;
            EventBus.Subscribe<Ping>(H);
            EventBus.Publish(new Ping(42));
            Assert.AreEqual(42, got);
        }

        [Test]
        public void Unsubscribe_StopsDelivery()
        {
            int calls = 0;
            void H(Ping _) => calls++;
            EventBus.Subscribe<Ping>(H);
            EventBus.Unsubscribe<Ping>(H);
            EventBus.Publish(new Ping(1));
            Assert.AreEqual(0, calls);
        }

        [Test]
        public void ThrowingHandler_DoesNotStopOthers()
        {
            int reached = 0;
            EventBus.Subscribe<Ping>(_ => throw new System.Exception("boom"));
            EventBus.Subscribe<Ping>(_ => reached++);
            LogAssert_NoThrow(() => EventBus.Publish(new Ping(0)));
            Assert.AreEqual(1, reached);
        }

        private static void LogAssert_NoThrow(System.Action a)
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            a();
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
        }
    }

    public class PlayerConfigPhysicsTests
    {
        [Test]
        public void DerivedGravityAndVelocity_ReachConfiguredApex()
        {
            var cfg = ScriptableObject.CreateInstance<PlayerConfigSO>();
            cfg.JumpHeight = 2.2f;
            cfg.TimeToApex = 0.38f;

            // With v0 = |g|*t and h = v0²/(2|g|), the apex height must equal JumpHeight.
            float g = Mathf.Abs(cfg.RisingGravity);
            float v0 = cfg.JumpVelocity;
            float apex = (v0 * v0) / (2f * g);

            Assert.That(apex, Is.EqualTo(cfg.JumpHeight).Within(0.001f));
            Object.DestroyImmediate(cfg);
        }
    }

    public class GameConfigTests
    {
        [Test]
        public void SpeedRamp_CapsAtMax()
        {
            var cfg = ScriptableObject.CreateInstance<GameConfigSO>();
            cfg.BaseSpeed = 8f; cfg.SpeedRampAmount = 0.5f; cfg.SpeedRampInterval = 200f; cfg.MaxSpeed = 28f;

            Assert.AreEqual(8f, cfg.SpeedAtDistance(0f), 0.001f);
            Assert.AreEqual(8.5f, cfg.SpeedAtDistance(200f), 0.001f);
            Assert.AreEqual(28f, cfg.SpeedAtDistance(100000f), 0.001f); // capped
            Object.DestroyImmediate(cfg);
        }
    }
}
