using UnityEngine;

namespace Game.Audio
{
    public enum HapticPattern { Light, Medium, Heavy }

    /// <summary>Cross-platform haptics: iOS Taptic Engine + Android Vibration API.</summary>
    public interface IHapticService
    {
        bool Enabled { get; set; }
        void Play(HapticPattern pattern);
    }

    /// <summary>
    /// Minimal haptics. On Android it calls the Vibrator with a per-pattern duration; on iOS it
    /// routes to UIImpactFeedbackGenerator via a tiny native plugin (declared here, implement in
    /// a .mm file). Falls back to Handheld.Vibrate elsewhere.
    /// </summary>
    public sealed class HapticService : IHapticService
    {
        public bool Enabled { get; set; } = true;

        public void Play(HapticPattern pattern)
        {
            if (!Enabled) return;

#if UNITY_IOS && !UNITY_EDITOR
            _TapticImpact((int)pattern);   // light=0 / medium=1 / heavy=2
#elif UNITY_ANDROID && !UNITY_EDITOR
            long ms = pattern switch { HapticPattern.Light => 10, HapticPattern.Medium => 25, _ => 50 };
            VibrateAndroid(ms);
#else
            // Editor/other: best-effort.
            if (pattern != HapticPattern.Light) Handheld.Vibrate();
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void _TapticImpact(int style);
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void VibrateAndroid(long milliseconds)
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            if (vibrator == null) return;

            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if (version.GetStatic<int>("SDK_INT") >= 26)
            {
                using var effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                int defaultAmp = effectClass.GetStatic<int>("DEFAULT_AMPLITUDE");
                using var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, defaultAmp);
                vibrator.Call("vibrate", effect);
            }
            else
            {
                vibrator.Call("vibrate", milliseconds);
            }
        }
#endif
    }
}
