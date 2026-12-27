using Gravelight.EditorTools;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The flames on torches, candles and in lanterns (model audit, 2026-12-25): they were plain glowing eggs, and a
    /// candle's hung in the air over its wick.
    /// </summary>
    public sealed class FlamePictureTests
    {
        private const int Size = 24, Frames = FlameSheet.Columns * FlameSheet.Rows;
        // The last step of a ring of frames may be this much bigger than its usual step.
        private const float SeamAllowed = 1.6f;

        private LitMap _map;

        [SetUp]
        public void SetUp() => _map = new LitMap();

        [TearDown]
        public void TearDown() => _map.Clear();

        [TestCase(LitMap.Lantern, false)]
        [TestCase(LitMap.Candle, false)]
        [TestCase(LitMap.Torch, true)]
        public void AFire_BurnsWithTheMovingPictureOfAFlame(string named, bool torch)
        {
            Transform fire = _map.Fire(named), drop = LitMap.Flame(fire);
            Assert.IsNotNull(FxLibrary.Instance, "there is no effect library");
            Material expected = torch ? FxLibrary.Instance.TorchFlame : FxLibrary.Instance.CandleFlame;
            Assert.IsNotNull(expected, "the effect library has no picture of this flame");
            Assert.IsTrue(drop.TryGetComponent(out FlamePicture picture), "the flame is a plain egg and stays one");
            Bounds egg = drop.GetComponent<Renderer>().bounds;

            Flipbook flame = picture.Kindle();

            Assert.IsNotNull(flame);
            Assert.AreSame(expected, flame.Material);
            Assert.AreEqual(Frames, flame.FrameCount);
            Assert.AreSame(drop.parent, flame.transform.parent);
            Assert.AreEqual(egg.min.y, flame.transform.position.y, 0.001f, "it stands where the drop's lowest point was");
            Assert.AreEqual(egg.size.y, flame.transform.localScale.y * (FlamePicture.Tip - FlamePicture.Foot), 0.001f, "and is as tall");
            Assert.IsFalse(drop.TryGetComponent(out Renderer _), "the egg is still there");
        }

        [TestCase(LitMap.Candle)]
        [TestCase(LitMap.Torch)]
        public void AFlame_StandsInWhatHoldsIt_NotInTheAirOverIt(string named)
        {
            Transform fire = _map.Fire(named);
            float top = float.NegativeInfinity;
            foreach (Renderer r in LitMap.Holder(fire)) top = Mathf.Max(top, r.bounds.max.y);

            Bounds flame = LitMap.Flame(fire).GetComponent<Renderer>().bounds;

            Assert.Less(flame.min.y, top, "there is air between the flame and what holds it");
            Assert.Greater(flame.max.y, top + flame.size.y * 0.5f, "most of the flame is over it");
        }

        private static System.Func<float, float, float, Color> Painter(FlamePicture.Kind kind) =>
            kind == FlamePicture.Kind.Torch ? FlameSheet.TorchAt : kind == FlamePicture.Kind.Hearth ? FlameSheet.HearthAt : (System.Func<float, float, float, Color>)FlameSheet.CandleAt;

        // One frame of a sheet, from its bottom left.
        private static Color32[] Frame(Color32[] sheet, int frame)
        {
            var texels = new Color32[Size * Size];
            int left = frame % FlameSheet.Columns * Size, bottom = (FlameSheet.Rows - 1 - frame / FlameSheet.Columns) * Size;
            for (int y = 0; y < Size; y++)
                System.Array.Copy(sheet, (bottom + y) * Size * FlameSheet.Columns + left, texels, y * Size, Size);
            return texels;
        }

        [TestCase(FlamePicture.Kind.Torch)]
        [TestCase(FlamePicture.Kind.Candle)]
        [TestCase(FlamePicture.Kind.Hearth)]
        public void EveryFrame_HoldsAWholeFlame(FlamePicture.Kind kind)
        {
            Color32[] sheet = FlameSheet.Paint(Painter(kind), Size);
            for (int f = 0; f < Frames; f++)
            {
                Color32[] texels = Frame(sheet, f);
                int drawn = 0, top = 0;
                for (int i = 0; i < texels.Length; i++)
                {
                    int x = i % Size, y = i / Size;
                    if (x == 0 || x == Size - 1 || y == Size - 1) Assert.AreEqual(0, texels[i].a, $"frame {f} is cut off at its edge ({x}, {y})");
                    if (texels[i].a < 128) continue;
                    drawn++;
                    top = Mathf.Max(top, y);
                }
                Assert.Greater(drawn, texels.Length / 40, $"frame {f} has next to no flame");
                Assert.Greater(top, Size / 3, $"frame {f}'s flame has gone out");
            }
        }

        // A flame is drawn brighter than white. Its red is as bright as a screen can show long before its green is, so the
        // brighter, the greener: one painted the yellow that fire looks came out a pale green against the walls it lit.
        [TestCase(FlamePicture.Kind.Torch)]
        [TestCase(FlamePicture.Kind.Candle)]
        [TestCase(FlamePicture.Kind.Hearth)]
        public void AFlame_IsNoGreener_ThanFireDrawnThatBright(FlamePicture.Kind kind)
        {
            Color[] flame = System.Array.ConvertAll(Frame(FlameSheet.Paint(Painter(kind), Size), 0), c => ((Color)c).linear);
            int hot = 0;
            for (int i = 0; i < flame.Length; i++)
            {
                Color c = flame[i];
                float up = ((i / Size + 0.5f) / Size - FlamePicture.Foot) / (FlamePicture.Tip - FlamePicture.Foot);
                if (c.a < 0.5f || up < 0.3f) continue;   // its thin edge, and the blue at a candle's foot
                hot++;
                Assert.Less(c.g, c.r * 0.62f, "green against red, as light");
                Assert.Less(c.b, c.g * 0.4f, "blue against green");
            }
            Assert.Greater(hot, 5, "the flame has a hot middle");
        }

        // The wall behind a torch is lit nearly as bright as a screen can show, and so is the fire: one that was as bright to its
        // very edge could not be told from the wall, and the torch looked burnt out.
        [TestCase(FlamePicture.Kind.Torch)]
        [TestCase(FlamePicture.Kind.Candle)]
        [TestCase(FlamePicture.Kind.Hearth)]
        public void AFlame_HasARim_MuchDarkerThanItsMiddle(FlamePicture.Kind kind)
        {
            const int size = 48;   // fine enough for a rim to be more than a texel wide
            Color32[] sheet = FlameSheet.Paint(Painter(kind), size);
            float middle = 0f;   // the brightest it ever burns: that, and the wall, stay as they are while the flame flickers
            foreach (Color32 c in sheet) if (c.a >= 128) middle = Mathf.Max(middle, ((Color)c).linear.grayscale);
            for (int f = 0; f < Frames; f++)
            {
                int left = f % FlameSheet.Columns * size, bottom = (FlameSheet.Rows - 1 - f / FlameSheet.Columns) * size;
                float rim = 0f;
                int rows = 0;
                for (int y = 0; y < size; y++)
                {
                    float up = ((y + 0.5f) / size - FlamePicture.Foot) / (FlamePicture.Tip - FlamePicture.Foot);
                    if (up < 0.3f || up > 0.75f) continue;   // the blue at a candle's foot, and the tongues that tear off
                    float first = -1f, last = 0f;
                    int drawn = 0;
                    for (int x = 0; x < size; x++)
                    {
                        Color c = sheet[(bottom + y) * size * FlameSheet.Columns + left + x];
                        if (c.a < 0.5f) continue;
                        float light = c.linear.grayscale;
                        if (first < 0f) first = light;
                        last = light;
                        drawn++;
                    }
                    if (drawn < 3) continue;
                    rim += (first + last) * 0.5f;
                    rows++;
                }
                Assert.Greater(rows, 2, $"frame {f} has next to no flame");
                Assert.Less(rim / rows / middle, 0.4f, $"frame {f}: its rim's light against its middle's");
            }
        }

        [TestCase(FlamePicture.Kind.Torch)]
        [TestCase(FlamePicture.Kind.Candle)]
        [TestCase(FlamePicture.Kind.Hearth)]
        public void TheLastFrame_RunsOnIntoTheFirst(FlamePicture.Kind kind)
        {
            Color32[] sheet = FlameSheet.Paint(Painter(kind), Size);
            float usual = 0f, last = 0f;
            for (int f = 0; f < Frames; f++)
            {
                Color32[] a = Frame(sheet, f), b = Frame(sheet, (f + 1) % Frames);
                float change = 0f;
                for (int i = 0; i < a.Length; i++) change += Mathf.Abs(a[i].a - b[i].a);
                if (f == Frames - 1) last = change;
                else usual += change / (Frames - 1);
            }
            Assert.Greater(usual, 0f, "the flame does not move");
            Assert.Less(last, usual * SeamAllowed, "the flame jumps when its picture starts again");
        }
    }
}
