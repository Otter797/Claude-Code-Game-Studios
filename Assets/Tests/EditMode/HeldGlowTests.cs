using System.Collections.Generic;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The light inside a held orb: a soft glow that faces the eye, not a ball lit flat.</summary>
    public class HeldGlowTests
    {
        private const float BallWidth = 0.2f;
        private const float Tolerance = 1e-4f;
        private const float GlowSize = 1.1f;
        private const float GlowStrength = 2f;
        private static readonly Vector3 BallAt = new Vector3(0.1f, 0.3f, 0f);
        private static readonly Color Tint = new Color(0.9f, 0.4f, 1f);
        private static readonly int EmissiveId = Shader.PropertyToID("_EmissiveColor");

        private readonly List<Object> _made = new List<Object>();
        private Transform _holder;

        [SetUp]
        public void SetUp()
        {
            // An orb as the game holds it: a glass ball on a stand, under the holder.
            _holder = new GameObject(HeldModel.HolderName).transform;
            _made.Add(_holder.gameObject);
            Part(PrimitiveType.Sphere, "Ball", BallAt, Vector3.one * BallWidth);
            Part(PrimitiveType.Cube, "Stand", BallAt + Vector3.down * 0.15f, new Vector3(0.12f, 0.1f, 0.12f));
        }

        [TearDown]
        public void TearDown()
        {
            // A flipbook's mesh is its own, and nothing else frees it outside play.
            foreach (Flipbook picture in _holder.GetComponentsInChildren<Flipbook>())
                Object.DestroyImmediate(picture.GetComponent<MeshFilter>().sharedMesh);
            foreach (Object o in _made)
                if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        private void Part(PrimitiveType shape, string name, Vector3 at, Vector3 size)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(_holder, false);
            part.transform.localPosition = at;
            part.transform.localScale = size;
        }

        private FxLibrary Library()
        {
            var fx = ScriptableObject.CreateInstance<FxLibrary>();
            fx.Glow = new Material(Shader.Find("HDRP/Unlit"));
            fx.GlowSize = GlowSize;
            fx.GlowStrength = GlowStrength;
            _made.Add(fx.Glow);
            _made.Add(fx);
            return fx;
        }

        [Test]
        public void TheGlow_IsAPictureThatFacesTheEye_InTheMiddleOfTheGlass()
        {
            FxLibrary fx = Library();

            Transform glow = HeldModel.Glow(_holder, "Ball", Tint, fx);

            Assert.IsNotNull(glow);
            var picture = glow.GetComponent<Flipbook>();
            Assert.IsNotNull(picture, "a lit ball inside the glass draws as a flat disc; the glow is a picture that turns to the eye");
            Assert.AreSame(fx.Glow, picture.Material);
            Assert.AreEqual(1, picture.FrameCount, "one still picture");
            Assert.AreSame(_holder, glow.parent);
            Assert.Less(Vector3.Distance(BallAt, glow.localPosition), Tolerance, "in the middle of the glass");
            Assert.AreEqual(BallWidth * GlowSize, glow.localScale.x, Tolerance, "as wide as the library says, against the glass");
        }

        [Test]
        public void TheGlow_IsLitInTheClassColour_AsBrightAsTheLibrarySays()
        {
            Transform glow = HeldModel.Glow(_holder, "Ball", Tint, Library());

            var block = new MaterialPropertyBlock();
            glow.GetComponent<Renderer>().GetPropertyBlock(block);
            Color lit = block.GetColor(EmissiveId);
            Assert.AreEqual(Tint.r * GlowStrength, lit.r, Tolerance);
            Assert.AreEqual(Tint.g * GlowStrength, lit.g, Tolerance);
            Assert.AreEqual(Tint.b * GlowStrength, lit.b, Tolerance);
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, glow.GetComponent<Renderer>().shadowCastingMode);
        }

        [Test]
        public void WithNoGlowPicture_APlainLitBallWellInsideTheGlassStandsIn()
        {
            Transform glow = HeldModel.Glow(_holder, "Ball", Tint, null);

            Assert.IsNotNull(glow);
            Assert.IsNull(glow.GetComponent<Flipbook>());
            Assert.AreEqual(BallWidth * HeldModel.GlowCore, glow.localScale.x, Tolerance);
            Assert.Less(Vector3.Distance(BallAt, glow.localPosition), Tolerance);
        }

        [Test]
        public void APartTheModelDoesNotHave_GetsNoGlow()
        {
            Assert.IsNull(HeldModel.Glow(_holder, "Lens", Tint, Library()));
            Assert.AreEqual(2, _holder.childCount, "nothing was added");
        }
    }
}
