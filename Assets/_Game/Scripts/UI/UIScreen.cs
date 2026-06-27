using Game.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    /// <summary>
    /// Base for UI Toolkit screens. Wraps a <see cref="UIDocument"/>, gives subclasses the root
    /// VisualElement, and shows/hides the screen for the game states it belongs to. Authoring note:
    /// controllers query elements by NAME (the "name" attribute in the .uxml), so the UXML and
    /// these string ids must stay in sync.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public abstract class UIScreen : MonoBehaviour
    {
        protected VisualElement Root { get; private set; }
        private UIDocument _document;

        protected virtual void Awake()
        {
            _document = GetComponent<UIDocument>();
            Root = _document.rootVisualElement;
            OnBound();
            SetVisible(false);
        }

        protected virtual void OnEnable()
        {
            EventBus.Subscribe<GameStateChanged>(OnState);
        }

        protected virtual void OnDisable()
        {
            EventBus.Unsubscribe<GameStateChanged>(OnState);
        }

        private void OnState(GameStateChanged e) => SetVisible(ShouldShow(e.Current));

        /// <summary>Cache element references and wire callbacks here (Root is ready).</summary>
        protected abstract void OnBound();

        /// <summary>Which game state(s) this screen is visible in.</summary>
        protected abstract bool ShouldShow(GameState state);

        protected void SetVisible(bool visible)
        {
            if (Root == null) return;
            Root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            Root.SetEnabled(visible);
        }

        // Small query helpers that warn instead of NRE'ing when UXML drifts.
        protected T Q<T>(string name) where T : VisualElement
        {
            var el = Root.Q<T>(name);
#if UNITY_EDITOR
            if (el == null) Debug.LogWarning($"[{GetType().Name}] UXML element '{name}' ({typeof(T).Name}) not found.");
#endif
            return el;
        }
    }
}
