using Gravelight.Config;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// A first-person weapon built from simple shapes, for weapons with no model yet: a grip, a blade
    /// or shaft, a head (mace, axe, spear tip, crossbow limbs, orb), and a shield or a second knife in
    /// the other hand. Sized from <see cref="WeaponVisual"/>; y runs up the blade from the fist.
    /// Main thread only.
    /// <example><code>
    /// Transform standIn = WeaponStandIn.Build(classConfig.Visual, viewModel);
    /// </code></example>
    /// </summary>
    public static class WeaponStandIn
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissiveId = Shader.PropertyToID("_EmissiveColor");
        private static readonly Color Leather = new Color(0.3f, 0.19f, 0.1f);
        private static readonly Color Wood = new Color(0.42f, 0.28f, 0.15f);

        /// <summary>Where the second of a pair sits from the first, on the view model (the other fist).</summary>
        internal static readonly Vector3 TwinOffset = new Vector3(-0.55f, 0f, 0.05f);
        /// <summary>How the second of a pair is turned from the first, degrees.</summary>
        internal static readonly Vector3 TwinEuler = new Vector3(0f, 0f, 25f);
        /// <summary>Where the other hand's shield hangs, in the view's frame (it does not swing with the weapon).</summary>
        internal static readonly Vector3 ShieldOffset = new Vector3(-0.42f, -0.36f, 0.62f);
        /// <summary>How the shield is turned in the view's frame, degrees.</summary>
        internal static readonly Vector3 ShieldEuler = new Vector3(0f, 18f, 0f);

        /// <summary>Builds the stand-in under <paramref name="viewModel"/> and returns its root.</summary>
        public static Transform Build(WeaponVisual v, Transform viewModel)
        {
            var root = new GameObject("WeaponStandIn").transform;
            root.SetParent(viewModel, false);
            One(v, root, Vector3.zero);
            if (v.Twin)
            {
                var second = new GameObject("Twin").transform;
                second.SetParent(root, false);
                second.localPosition = TwinOffset;
                second.localRotation = Quaternion.Euler(TwinEuler);
                One(v, second, Vector3.zero);
            }
            if (v.Shield)
            {
                // In the left hand, fixed to the view (it does not swing with the axe); it goes with the stand-in.
                Transform view = viewModel.parent != null ? viewModel.parent : viewModel;
                var shield = new GameObject("Shield").transform;
                shield.SetParent(view, false);
                shield.localPosition = ShieldOffset;
                shield.localRotation = Quaternion.Euler(ShieldEuler);
                Part(PrimitiveType.Cylinder, "Board", shield, Vector3.zero, new Vector3(0.5f, 0.02f, 0.5f), Quaternion.Euler(90f, 0f, 0f), Wood);
                Part(PrimitiveType.Cylinder, "Boss", shield, new Vector3(0f, 0f, -0.02f), new Vector3(0.12f, 0.03f, 0.12f), Quaternion.Euler(90f, 0f, 0f), v.HeadTint);
                root.gameObject.AddComponent<Companion>().Other = shield.gameObject;
            }
            return root;
        }

        // Destroys another object along with this one (the shield, which hangs off the camera).
        internal sealed class Companion : MonoBehaviour
        {
            public GameObject Other;
            private void OnDisable() { if (Other != null) Other.SetActive(false); }
            private void OnEnable() { if (Other != null) Other.SetActive(true); }
            private void OnDestroy() { if (Other != null) Destroy(Other); }
        }

        private static void One(WeaponVisual v, Transform parent, Vector3 at)
        {
            Part(PrimitiveType.Cube, "Grip", parent, at + new Vector3(0f, -v.GripLength * 0.5f, 0f), new Vector3(0.035f, v.GripLength, 0.035f),
                Quaternion.identity, Leather);
            if (v.Crossguard)
                Part(PrimitiveType.Cube, "Crossguard", parent, at + new Vector3(0f, 0.02f, 0f), new Vector3(Mathf.Max(0.12f, v.BladeWidth * 3.5f), 0.03f, 0.045f),
                    Quaternion.identity, v.Tint * 0.8f);
            if (v.BladeLength > 0.06f)
                Part(PrimitiveType.Cube, "Blade", parent, at + new Vector3(0f, 0.04f + v.BladeLength * 0.5f, 0f),
                    new Vector3(v.BladeWidth, v.BladeLength, v.BladeThickness), Quaternion.identity, v.Tint);

            Vector3 top = at + new Vector3(0f, 0.04f + v.BladeLength, 0f);
            Vector3 size = v.HeadSize == Vector3.zero ? Vector3.one * 0.1f : v.HeadSize;
            switch (v.Head)
            {
                case WeaponHead.Mace:
                    Part(PrimitiveType.Sphere, "Head", parent, top, size, Quaternion.identity, v.HeadTint);
                    for (int i = 0; i < 4; i++)
                        Part(PrimitiveType.Cube, "Flange", parent, top, new Vector3(size.x * 1.35f, size.y * 0.9f, 0.02f),
                            Quaternion.Euler(0f, 45f * i, 0f), v.HeadTint * 0.8f);
                    break;
                case WeaponHead.Axe:
                    Part(PrimitiveType.Cube, "Head", parent, top + new Vector3(size.x * 0.5f, -size.y * 0.4f, 0f), size, Quaternion.identity, v.HeadTint);
                    break;
                case WeaponHead.SpearTip:
                    Part(PrimitiveType.Cube, "Head", parent, top + new Vector3(0f, size.y * 0.5f, 0f), size, Quaternion.Euler(0f, 0f, 0f), v.HeadTint);
                    Part(PrimitiveType.Cube, "Point", parent, top + new Vector3(0f, size.y, 0f), new Vector3(size.x * 0.7f, size.x * 0.7f, size.z),
                        Quaternion.Euler(0f, 0f, 45f), v.HeadTint);
                    break;
                case WeaponHead.Crossbow:
                    Part(PrimitiveType.Cube, "Limbs", parent, top - new Vector3(0f, size.y * 2f, 0f), size, Quaternion.identity, v.HeadTint);
                    Part(PrimitiveType.Cube, "String", parent, top - new Vector3(0f, size.y * 2f + 0.06f, 0f),
                        new Vector3(size.x * 0.95f, 0.006f, 0.006f), Quaternion.identity, new Color(0.85f, 0.82f, 0.72f));
                    break;
                case WeaponHead.Orb:
                    Transform orb = Part(PrimitiveType.Sphere, "Head", parent, top + new Vector3(0f, size.y * 0.5f, 0f), size, Quaternion.identity, v.HeadTint);
                    Glow(orb, v.HeadTint);
                    break;
            }
        }

        private static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Quaternion rotation, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Gravelight.Game.RuntimeLit.Apply(go.GetComponent<Renderer>());
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            r.SetPropertyBlock(block);
            return go.transform;
        }

        private static void Glow(Transform t, Color color)
        {
            var r = t.GetComponent<Renderer>();
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(EmissiveId, color * 4f);
            r.SetPropertyBlock(block);
        }
    }
}
