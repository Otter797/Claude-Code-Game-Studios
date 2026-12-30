using Gravelight.Config;
using Gravelight.Loot;
using Gravelight.UI;
using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>
    /// The lock that is picked, close up (display only): an iron plate on oak boards, and in it a brass rose with the keyhole, which
    /// turns as the lock gives. The pick stands in the keyhole and swings over the top half; under it hangs the wrench that turns the
    /// rose. All of them are photographs of one lock (see <see cref="LockpickPictures"/>). Only the light on the rose is painted, for
    /// it must not turn with it.
    /// <example><code>
    /// var view = new LockpickView(panel, config.Pictures, new Vector2(0f, 30f));
    /// view.Draw(model.PickAngle / maxAngle, model.Turn, model.IsPickBroken, model.IsStraining ? 6f : 0f);
    /// </code></example>
    /// </summary>
    public sealed class LockpickView
    {
        /// <summary>How many units of the screen a metre of the lock is.</summary>
        public const float PerMetre = 3300f;
        /// <summary>How far the rose reaches from its middle, on the screen.</summary>
        public const float RoseRadius = 118f;
        /// <summary>How far from the middle of the keyhole the pick reaches, on the screen.</summary>
        public const float PickReach = 294f;
        /// <summary>Where each picture lies on the screen, measured from the middle of the keyhole. The pick is pictured standing straight up, the wrench hanging straight down.</summary>
        public static readonly Rect FrontPlace = new Rect(-420f, -390f, 840f, 780f), RosePlace = new Rect(-122f, -122f, 244f, 244f),
            PickPlace = new Rect(-40f, -30f, 80f, 352f), WrenchPlace = new Rect(-44f, -316f, 88f, 272f);
        /// <summary>How much further the picture of a tool's shadow reaches on every side than that of the tool.</summary>
        public const float ShadowRoom = 24f;

        // How far the rose turns until the lock is open, degrees with the clock; and how far it and the pick tremble while the pick is forced.
        private const float FullTurn = 90f, RoseTrembles = 0.7f, PickTrembles = 2.5f;
        // The boards fade into the dark as they near the edge of their picture, from this far off.
        private const float Fades = 150f;
        // The light comes from the top left: for each unit that something stands off the plate, its shadow falls this far from it.
        private static readonly Vector2 ShadowFalls = new Vector2(0.55f, -0.66f);
        // How far off the plate the wrench hangs and the far end of the pick stands, and how dark their shadows are.
        private const float WrenchOff = 24f, PickOff = 50f, ShadowDark = 0.6f;

        private readonly RectTransform[] _turning;
        private readonly RectTransform _pick, _pickShadow;

        /// <summary>Hangs the lock under <paramref name="stage"/>, the middle of its keyhole at <paramref name="middle"/> from the middle of the screen.</summary>
        public LockpickView(RectTransform stage, LockpickPictures pictures, Vector2 middle)
        {
            RectTransform whole = UiKit.MakePivot(stage, "Lock", middle);
            UiKit.MakeCloseUp(whole, "Plate", pictures.Front, FrontPlace, Fades);
            RectTransform rose = UiKit.MakePivot(whole, "Rose", Vector2.zero);
            UiKit.MakePicture(rose, "RoseFace", pictures.Rose, RosePlace);
            UiKit.MakePicture(whole, "RoseLight", SafeLockArt.FaceLight, new Rect(-RoseRadius, -RoseRadius, RoseRadius * 2f, RoseRadius * 2f));
            RectTransform cuts = UiKit.MakePivot(whole, "RoseCuts", Vector2.zero);
            UiKit.MakePicture(cuts, "Cuts", pictures.Cuts, RosePlace);   // over the light: it lies on the brass, and not on what is cut into it

            RectTransform wrenchShadow = UiKit.MakePivot(whole, "WrenchShadow", ShadowFalls * WrenchOff);
            Shadow(wrenchShadow, pictures.WrenchShadow, WrenchPlace);
            RectTransform wrench = UiKit.MakePivot(whole, "Wrench", Vector2.zero);
            UiKit.MakePicture(wrench, "WrenchBody", pictures.Wrench, WrenchPlace);
            _turning = new[] { rose, cuts, wrenchShadow, wrench };

            _pickShadow = UiKit.MakePivot(whole, "PickShadow", Vector2.zero);
            Shadow(_pickShadow, pictures.PickShadow, PickPlace);
            _pick = UiKit.MakePivot(whole, "Pick", Vector2.zero);
            UiKit.MakePicture(_pick, "PickBody", pictures.Pick, PickPlace);
            Draw(0.5f, 0f, false, 0f);
        }

        /// <summary>Shows the lock as it stands.</summary>
        /// <param name="swing">Where the pick is held: 0 far left, 0.5 straight up, 1 far right.</param>
        /// <param name="turn">How far the lock has given, 0..1.</param>
        /// <param name="broken">The pick has snapped: there is none in the lock.</param>
        /// <param name="shake">How far the pick shakes in the lock, on the screen: 0 unless it is being forced.</param>
        public void Draw(float swing, float turn, bool broken, float shake)
        {
            float trembles = shake > 0f ? Random.Range(-1f, 1f) : 0f;
            Vector2 at = shake > 0f ? Random.insideUnitCircle * shake : Vector2.zero;
            Quaternion turned = Quaternion.Euler(0f, 0f, trembles * RoseTrembles - Mathf.Clamp01(turn) * FullTurn);
            foreach (RectTransform part in _turning) part.localRotation = turned;

            _pick.gameObject.SetActive(!broken);
            _pickShadow.gameObject.SetActive(!broken);
            _pick.localRotation = Quaternion.Euler(0f, 0f, 90f - Mathf.Clamp01(swing) * 180f + trembles * PickTrembles);
            // Its tip is in the lock and its far end stands off the plate: its shadow runs from its tip to where that of its end falls.
            Vector2 falls = (Vector2)(_pick.localRotation * Vector3.up) * PickReach + ShadowFalls * PickOff;
            _pickShadow.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, falls));
            _pickShadow.localScale = new Vector3(1f, falls.magnitude / PickReach, 1f);
            _pick.anchoredPosition = _pickShadow.anchoredPosition = at;
        }

        private static void Shadow(RectTransform on, Sprite sprite, Rect of)
        {
            var place = new Rect(of.x - ShadowRoom, of.y - ShadowRoom, of.width + 2f * ShadowRoom, of.height + 2f * ShadowRoom);
            UiKit.MakePicture(on, on.name + "Body", sprite, place).color = new Color(0f, 0f, 0f, ShadowDark);
        }
    }
}
