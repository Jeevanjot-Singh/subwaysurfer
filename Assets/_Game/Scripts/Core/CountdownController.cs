using System.Collections;
using UnityEngine;

namespace Game.Core
{
    public readonly struct CountdownTick : IEvent
    {
        public readonly int Number;   // 3,2,1 then 0 = "GO"
        public CountdownTick(int number) { Number = number; }
    }

    /// <summary>
    /// Bridges Countdown → Running: when the game enters the Countdown state it plays a 3-2-1-GO
    /// timer (emitting <see cref="CountdownTick"/> for the HUD) and then calls
    /// <see cref="GameManager.StartRun"/>. Other systems (player, track) already reset themselves on
    /// the Countdown→Running transition, so this is purely the timer.
    /// </summary>
    public sealed class CountdownController : MonoBehaviour
    {
        [SerializeField] private int _from = 3;
        [SerializeField] private float _interval = 0.8f;

        private void OnEnable()  => EventBus.Subscribe<GameStateChanged>(OnState);
        private void OnDisable() => EventBus.Unsubscribe<GameStateChanged>(OnState);

        private void OnState(GameStateChanged e)
        {
            if (e.Current == GameState.Countdown) StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            for (int n = _from; n > 0; n--)
            {
                EventBus.Publish(new CountdownTick(n));
                yield return new WaitForSecondsRealtime(_interval);
            }
            EventBus.Publish(new CountdownTick(0)); // GO
            yield return new WaitForSecondsRealtime(_interval * 0.5f);

            if (GameManager.Instance.State == GameState.Countdown)
                GameManager.Instance.StartRun();
        }
    }
}
