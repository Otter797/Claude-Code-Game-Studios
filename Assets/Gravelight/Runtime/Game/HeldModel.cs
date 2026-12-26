using Gravelight.Config;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Game
{
    /// <summary>
    /// Puts a weapon model in the first-person hand, whatever way the file was exported: the model
    /// is turned so its tip part points up the view model's Y axis (the blade axis) from its grip
    /// part, its flat side faces the camera's sides (thin along Z, like the longsword), it is sized to
    /// a length, and the butt of the grip sits at the holder's origin.
    /// <example><code>
    /// Transform held = HeldModel.Attach(daggersGlb, viewModel, "_knife", "handle", "blade", 0.32f, new Vector3(0f, -0.12f, 0f));
    /// </code></example>
    /// </summary>
    public static class HeldModel
    {
        /// <summary>The name of the holder object made under the view model.</summary>
        public const string HolderName = "HeldModel";

        // How far up from its middle to its top its head is.
        private const float UnderTop = 0.8f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissiveId = Shader.PropertyToID("_EmissiveColor");

        /// <summary>
        /// Finds the head of what is held before <paramref name="eyes"/>, however it leans: the middle of its top (a staff's head, a
        /// wand's tip). False when no model is held there.
        /// </summary>
        /// <param name="holder">What it is held by, and moves with.</param>
        /// <param name="head">Where the head is, in the holder's own space.</param>
        public static bool TryHead(Transform eyes, out Transform holder, out Vector3 head)
        {
            (holder, head) = (null, default);
            foreach (Transform part in eyes.GetComponentsInChildren<Transform>())
            {
                if (part.name != HolderName || part.GetComponentInChildren<Renderer>() == null) continue;
                Bounds all = Measure(part, part.gameObject);   // along its own length: at the top of a box square to the eyes there is only air
                holder = part;
                head = new Vector3(all.center.x, Mathf.Lerp(all.center.y, all.max.y, UnderTop), all.center.z);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Shows a class's own weapon model in the first-person hand as its config says: stood up the
        /// blade axis or laid level to aim (<see cref="HeldStyle.Aimed"/>), a second one in the other
        /// fist for a pair, a lit core in its glowing part, and the other hand's shield.
        /// </summary>
        /// <returns>The holder under <paramref name="viewModel"/>, or null when the class has no model.</returns>
        public static Transform Show(ClassConfig config, Transform viewModel)
        {
            if (config == null || config.HeldModel == null || viewModel == null) return null;
            HeldStyle style = config.Held;
            Transform holder = style.Aimed
                ? AttachAimed(config.HeldModel, viewModel, config.HeldParts, config.HeldLength, config.HeldOffset, config.HeldGripAt, style.Turn)
                : Attach(config.HeldModel, viewModel, config.HeldParts, config.HeldGripPart, config.HeldTipPart, config.HeldLength, config.HeldOffset,
                    config.HeldGripAt, config.HeldFlip, config.HeldYaw, style.Square);
            if (holder == null) return null;
            if (config.Visual.Twin && !style.Aimed)
            {
                // The second of a pair, in the other fist (where the stand-in puts it).
                var second = new GameObject("Twin").transform;
                second.SetParent(holder, false);
                second.localPosition = WeaponStandIn.TwinOffset;
                second.localRotation = Quaternion.Euler(WeaponStandIn.TwinEuler);
                Attach(config.HeldModel, second, config.HeldParts, config.HeldGripPart, config.HeldTipPart, config.HeldLength, Vector3.zero,
                    config.HeldGripAt, config.HeldFlip, config.HeldYaw, style.Square);
            }
            if (!string.IsNullOrEmpty(style.GlowPart)) Glow(holder, style.GlowPart, config.Visual.HeadTint, FxLibrary.Instance);
            if (config.Visual.Shield && style.OffHand != null) OffHand(holder, viewModel, style);
            return holder;
        }

        /// <summary>
        /// Instantiates <paramref name="prefab"/> under a new <see cref="HolderName"/> object on
        /// <paramref name="viewModel"/>, placed at <paramref name="offset"/>.
        /// </summary>
        /// <param name="keepOnly">Comma-separated name fragments of the parts to show; null or empty shows all.</param>
        /// <param name="gripPart">Name fragment of the handle's renderers.</param>
        /// <param name="tipPart">Name fragment of the blade's renderers.</param>
        /// <param name="length">The model's longest side, metres.</param>
        /// <param name="gripAt">How far up the model the grip point is: 0 the butt, 0.5 the middle. It sits at <paramref name="offset"/>.</param>
        /// <param name="flip">Turn the model end over end once it stands up.</param>
        /// <param name="yaw">Degrees to turn the model about its length after it stands flat-on (a bow: 90, belly forward).</param>
        /// <param name="square">Square the model to its largest mesh's own axes first: a file saved lying at an angle would be held askew.</param>
        /// <returns>The holder, or null without a prefab.</returns>
        /// <remarks>
        /// A model without distinct grip and tip parts (one mesh, like a staff or a bow) stands up along its
        /// longest side. With a grip part and an empty <paramref name="tipPart"/> it does too, centred on the
        /// grip (an axe, whose head hangs to one side of its handle).
        /// </remarks>
        public static Transform Attach(GameObject prefab, Transform viewModel, string keepOnly, string gripPart, string tipPart, float length, Vector3 offset,
            float gripAt = 0f, bool flip = false, float yaw = 0f, bool square = false)
        {
            if (prefab == null || viewModel == null) return null;
            var holder = new GameObject(HolderName).transform;
            holder.SetParent(viewModel, false);
            GameObject model = ModelFit.Place(prefab, holder, ModelFit.Measure.Longest, length, 0f, keepOnly);
            Strip(model);
            if (square) Square(holder, model);

            // Point the blade up Y, from the grip; a one-piece model stands up along its longest side.
            bool onGrip = Has(model, gripPart) && string.IsNullOrEmpty(tipPart);
            bool parts = Has(model, gripPart) && Has(model, tipPart);
            Vector3 grip = Measure(holder, model, gripPart).center;
            Vector3 tip = Measure(holder, model, tipPart).center;
            if (!parts || (tip - grip).sqrMagnitude < 1e-8f)
            {
                parts = false;
                Vector3 size = Measure(holder, model).size;
                Vector3 longest = size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward;
                Turn(model.transform, Quaternion.FromToRotation(longest, Vector3.up));
            }
            else Turn(model.transform, Quaternion.FromToRotation(tip - grip, Vector3.up));
            if (flip) Turn(model.transform, Quaternion.Euler(0f, 0f, 180f));

            // Flat side to the sides: the blade is thinner along Z than across X.
            Bounds blade = Measure(holder, model, parts ? tipPart : null);
            if (blade.size.z > blade.size.x) Turn(model.transform, Quaternion.Euler(0f, 90f, 0f));
            if (Mathf.Abs(yaw) > 0.01f) Turn(model.transform, Quaternion.Euler(0f, yaw, 0f));

            // Sized to the length up the blade (Place measured in the view model's tilted world box).
            Bounds all = Measure(holder, model);
            if (all.size.y > 1e-5f)
            {
                float k = length / all.size.y;
                model.transform.localScale *= k;
                model.transform.localPosition *= k;
            }

            // The grip's axis on the origin (the model's own for a one-piece model), the grip point at y = 0.
            all = Measure(holder, model);
            grip = parts || onGrip ? Measure(holder, model, gripPart).center : all.center;
            model.transform.localPosition += new Vector3(-grip.x, -(all.min.y + Mathf.Clamp01(gripAt) * all.size.y), -grip.z);
            holder.localPosition = offset;
            return holder;
        }

        /// <summary>
        /// Puts a weapon that is aimed, not swung (a crossbow), in the hand: square to the view whatever way
        /// the view model is tilted to hold a blade, level, its length running away from you.
        /// </summary>
        /// <param name="length">The model's longest side, metres.</param>
        /// <param name="gripAt">How far from its back end to its front the grip point is; it sits at <paramref name="offset"/>.</param>
        /// <param name="turn">Degrees to turn the model from the way its largest mesh lies, until its front points ahead (+Z) and its top is up.</param>
        /// <returns>The holder, or null without a prefab.</returns>
        public static Transform AttachAimed(GameObject prefab, Transform viewModel, string keepOnly, float length, Vector3 offset, float gripAt, Vector3 turn)
        {
            if (prefab == null || viewModel == null) return null;
            var holder = new GameObject(HolderName).transform;
            holder.SetParent(viewModel, false);
            holder.rotation = (viewModel.parent != null ? viewModel.parent : viewModel).rotation;
            GameObject model = ModelFit.Place(prefab, holder, ModelFit.Measure.Longest, length, 0f, keepOnly);
            Strip(model);
            Square(holder, model);
            Turn(model.transform, Quaternion.Euler(turn));
            Resize(holder, model, length);
            Bounds all = Measure(holder, model);
            model.transform.localPosition -= new Vector3(all.center.x, all.center.y, all.min.z + Mathf.Clamp01(gripAt) * all.size.z);
            holder.localPosition = offset;
            return holder;
        }

        // The other hand's model (a shield): fixed to the view, its face towards you; it comes and goes with the holder.
        private static void OffHand(Transform holder, Transform viewModel, HeldStyle style)
        {
            Transform view = viewModel.parent != null ? viewModel.parent : viewModel;
            var hand = new GameObject("Shield").transform;
            hand.SetParent(view, false);
            hand.localPosition = WeaponStandIn.ShieldOffset;
            hand.localRotation = Quaternion.Euler(WeaponStandIn.ShieldEuler);
            float size = style.OffHandSize > 0f ? style.OffHandSize : 0.5f;
            GameObject model = ModelFit.Place(style.OffHand, hand, ModelFit.Measure.Longest, size, 0f);
            Strip(model);
            Square(hand, model);
            Vector3 s = Measure(hand, model).size;
            Vector3 thin = s.x <= s.y && s.x <= s.z ? Vector3.right : s.y <= s.z ? Vector3.up : Vector3.forward;
            Turn(model.transform, Quaternion.FromToRotation(thin, Vector3.forward));
            Turn(model.transform, Quaternion.Euler(style.OffHandTurn));
            Resize(hand, model, size);
            model.transform.localPosition -= Measure(hand, model).center;
            holder.gameObject.AddComponent<WeaponStandIn.Companion>().Other = hand.gameObject;
        }

        /// <summary>
        /// How wide the plain lit ball is that stands in for the glow when the effects library has no glow
        /// picture, as a share of the part. Well inside the glass: a ball that all but fills it draws as one
        /// flat bright disc, with no glass to be seen round it.
        /// </summary>
        public const float GlowCore = 0.55f;

        /// <summary>
        /// Lights a part of a held model from inside (an orb's glass ball, which would else draw dark: glass
        /// shows what is behind it): the library's soft round glow, turned to the eye, bright in the middle
        /// of the glass and gone by its rim. A ball lit all over draws as a flat disc in the glass instead.
        /// </summary>
        /// <param name="part">Name fragment of the part's renderers.</param>
        /// <param name="fx">The effects library; null gives the plain lit ball.</param>
        /// <returns>The glow under <paramref name="holder"/>, or null when the model has no such part.</returns>
        public static Transform Glow(Transform holder, string part, Color color, FxLibrary fx)
        {
            Bounds b = Measure(holder, holder.gameObject, part);
            float across = Mathf.Min(b.size.x, b.size.y, b.size.z);
            if (across <= 1e-4f) return null;
            if (fx != null && fx.Glow != null)
            {
                Flipbook glow = Flipbook.Make(holder, fx.Glow, 1, 1, across * fx.GlowSize, 0f, true);
                glow.name = "Glow";
                glow.transform.localPosition = b.center;
                Renderer picture = glow.GetComponent<Renderer>();
                var light = new MaterialPropertyBlock();
                light.SetColor(EmissiveId, color * fx.GlowStrength);
                picture.SetPropertyBlock(light);
                picture.rendererPriority = 1;   // drawn after the glass round it, which is as far from the eye
                return glow.transform;
            }
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Glow";
            Remove(core.GetComponent<Collider>());
            core.transform.SetParent(holder, false);
            core.transform.localPosition = b.center;
            core.transform.localScale = Vector3.one * across * GlowCore;
            var r = core.GetComponent<Renderer>();
            RuntimeLit.Apply(r);
            r.shadowCastingMode = ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            block.SetColor(EmissiveId, color * 4f);
            r.SetPropertyBlock(block);
            return core.transform;
        }

        // A held model takes no hits and casts no shadow (it would fall across the whole room from the eye).
        private static void Strip(GameObject model)
        {
            foreach (Collider c in model.GetComponentsInChildren<Collider>()) Remove(c);
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void Remove(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        // Turns the model until its largest mesh's own axes are the space's: they run along the weapon
        // even when the file was saved with the weapon lying at an angle.
        private static void Square(Transform space, GameObject model)
        {
            Renderer biggest = null;
            float most = 0f;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                float size = Vector3.Scale(r.localBounds.size, r.transform.lossyScale).magnitude;
                if (size > most) { most = size; biggest = r; }
            }
            if (biggest == null) return;
            Turn(model.transform, Quaternion.Inverse(Quaternion.Inverse(space.rotation) * biggest.transform.rotation));
        }

        // Scales the model about the space's origin until its longest side is `length`.
        private static void Resize(Transform space, GameObject model, float length)
        {
            Vector3 s = Measure(space, model).size;
            float longest = Mathf.Max(s.x, s.y, s.z);
            if (longest <= 1e-5f) return;
            float k = length / longest;
            model.transform.localScale *= k;
            model.transform.localPosition *= k;
        }

        // Whether any active renderer's name contains the part fragment.
        private static bool Has(GameObject model, string part)
        {
            if (string.IsNullOrEmpty(part)) return false;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                if (r.name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        /// <summary>
        /// The tight bounds of the active renderers under <paramref name="model"/> (only those whose
        /// name contains <paramref name="part"/>, when given) in <paramref name="space"/>'s local space,
        /// from each mesh's own box, so a tilted view model does not inflate them as world boxes do. A glow, which is a picture
        /// that turns to the eye, is no part of it.
        /// </summary>
        public static Bounds Measure(Transform space, GameObject model, string part = null)
        {
            bool any = false;
            var b = new Bounds();
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (!string.IsNullOrEmpty(part) && r.name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (r.TryGetComponent(out Flipbook _)) continue;
                Bounds own = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var sign = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                    Vector3 local = space.InverseTransformPoint(r.transform.TransformPoint(own.center + Vector3.Scale(own.extents, sign)));
                    if (!any) b = new Bounds(local, Vector3.zero);
                    else b.Encapsulate(local);
                    any = true;
                }
            }
            return b;
        }

        // Turns a child about its parent's origin.
        private static void Turn(Transform t, Quaternion turn)
        {
            t.localRotation = turn * t.localRotation;
            t.localPosition = turn * t.localPosition;
        }
    }
}
