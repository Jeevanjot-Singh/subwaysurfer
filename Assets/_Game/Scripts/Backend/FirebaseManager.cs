using System;
using UnityEngine;

namespace Game.Backend
{
    /// <summary>
    /// Owns Firebase initialization + anonymous auth. Integration SEAM: real calls are guarded
    /// behind the FIREBASE define so the project builds without the SDK. Once you import the
    /// Firebase Unity SDK and add FIREBASE to scripting defines, fill the marked bodies.
    /// </summary>
    public sealed class FirebaseManager : MonoBehaviour
    {
        public static FirebaseManager Instance { get; private set; }

        public bool IsReady { get; private set; }
        public string UserId { get; private set; } = "local-user";
        public event Action OnReady;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Initialize();
        }

        private void Initialize()
        {
#if FIREBASE
            // Firebase.FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task => {
            //     if (task.Result == Firebase.DependencyStatus.Available) {
            //         var auth = Firebase.Auth.FirebaseAuth.DefaultInstance;
            //         auth.SignInAnonymouslyAsync().ContinueWithOnMainThread(t => {
            //             UserId = t.Result.User.UserId; MarkReady();
            //         });
            //     } else Debug.LogError($"Firebase deps unavailable: {task.Result}");
            // });
#else
            // Stub path — services fall back to local implementations.
            Debug.Log("[FirebaseManager] (stub) running local-only. Define FIREBASE to enable cloud.");
            MarkReady();
#endif
        }

        private void MarkReady()
        {
            IsReady = true;
            OnReady?.Invoke();
        }
    }
}
