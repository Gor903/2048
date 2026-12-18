using UnityEngine;

namespace Tilevault.Game.UI
{
    // Re-applies on change, which happens on rotation and on some foldables mid-session.
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        RectTransform rt;
        Rect applied;
        ScreenOrientation appliedOrientation;
        float bottomInset;

        // Pixels kept clear above the safe area's bottom edge, for the banner ad.
        public float BottomInsetPixels
        {
            get => bottomInset;
            set
            {
                bottomInset = value;
                if (rt != null) Apply();
            }
        }

        void Awake()
        {
            rt = GetComponent<RectTransform>();
            Apply();
        }

        void Update()
        {
            if (applied != Screen.safeArea || appliedOrientation != Screen.orientation)
                Apply();
        }

        void Apply()
        {
            Rect area = Screen.safeArea;
            applied = area;
            appliedOrientation = Screen.orientation;
            area.yMin = Mathf.Min(area.yMin + bottomInset, area.yMax);

            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 min = area.position;
            Vector2 max = area.position + area.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
