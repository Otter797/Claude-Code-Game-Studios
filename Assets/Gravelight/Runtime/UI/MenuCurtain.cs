using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// Black before the whole screen, over everything else: it lifts when the menus open and when a raid starts, and stands there with the
    /// name of the place while a map is loaded.
    /// </summary>
    public sealed class MenuCurtain : MonoBehaviour
    {
        private const int Order = 400;               // over the pause menu too
        private const float LongestStep = 0.05f;     // seconds: the frame after a load is long, and it would be over before it was seen
        private Image _cloth;
        private Text _name;
        private float _left, _seconds;

        /// <summary>True while it stands before the screen for good (a map is loading).</summary>
        public bool IsDown { get; private set; }

        /// <summary>Makes it under <paramref name="parent"/>, out of sight.</summary>
        public static MenuCurtain Create(Transform parent)
        {
            RectTransform root = MenuKit.MakeCanvas(parent, "CurtainCanvas", Order);
            var curtain = root.gameObject.AddComponent<MenuCurtain>();
            curtain._cloth = UiKit.MakeImage(root, "Cloth", Color.black);
            UiKit.Stretch(curtain._cloth.rectTransform);
            curtain._name = MenuKit.Heading(root, "Name", "", 54, MenuKit.Bright, 0f, 0f, MenuKit.Width, TextAnchor.MiddleCenter, 6f);
            UiKit.Stretch(curtain._name.rectTransform);
            curtain.Set(0f);
            return curtain;
        }

        /// <summary>Black at once, and gone after <paramref name="seconds"/>.</summary>
        public void Lift(float seconds)
        {
            IsDown = false;
            _name.text = "";
            _left = _seconds = Mathf.Max(0.01f, seconds);
            Set(1f);
        }

        /// <summary>Black at once, with <paramref name="words"/> on it, until the scene is left.</summary>
        public void Lower(string words)
        {
            IsDown = true;
            _name.text = words;
            Set(1f);
        }

        private void Update()
        {
            if (IsDown || _left <= 0f) return;
            _left -= Mathf.Min(Time.unscaledDeltaTime, LongestStep);
            float share = Mathf.Clamp01(_left / _seconds);
            Set(share * share * (3f - 2f * share));
        }

        private void Set(float dark)
        {
            _cloth.color = new Color(0f, 0f, 0f, dark);
            _cloth.enabled = dark > 0f;
            _cloth.raycastTarget = IsDown;      // nothing can be pressed behind it any more
            _name.enabled = IsDown;
        }
    }
}
