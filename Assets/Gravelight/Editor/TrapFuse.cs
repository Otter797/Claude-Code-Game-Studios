using System.Collections.Generic;
using Gravelight.Game;
using Gravelight.Loot;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// What sets off the trapped coffer, made here in code: a slow match that lies on the coffer's upper ledge under three staples, and at
    /// its end a small iron pot of powder, strapped to the ledge, with its cover up. It is laid out about the middle of the coffer's foot,
    /// at the size that the coffer has in the game (1.1 m wide), its front to +Z: who stands before it sees the match burn from left to right.
    /// </summary>
    public static class TrapFuse
    {
        /// <summary>Where it is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/trap_match.prefab";
        /// <summary>How far out the face of the ledge is that the pot is strapped to, metres: measured on the coffer.</summary>
        public const float LedgeFace = 0.2895f;
        /// <summary>From where to where the match lies, metres: the end that is lit, and the pot.</summary>
        public const float LitAt = 0.36f, PotAt = -0.405f;
        /// <summary>Half the match's thickness, metres.</summary>
        public const float Radius = Off + Strand;

        private const string Stamp = "trap-match-v4";
        // The match is laid of three strands, as the cords are: a strand's radius, how far its middle is from the match's, one turn, metres.
        private const float Strand = 0.0019f, Off = 0.0018f, Pitch = 0.017f, AshRadius = 0.0011f;
        private const int Strands = 3, Around = 5, PerTurn = 6;
        // How far out the match lies: on the flat of the ledge, and before the plate of the lock, which reaches so far to each side; and how far it strays, metres.
        private const float OnFlat = 0.2655f, BeforeLock = 0.2714f, LockReach = 0.066f, RoundLock = 0.045f, Strays = 0.0008f;
        // The pot: its foot, how far out its middle is, how far its belly and its mouth reach, and how high its mouth and the powder in it are, metres.
        private const float PotFoot = 0.546f, Belly = 0.0285f, Mouth = 0.0262f, PotHigh = 0.061f, PowderHigh = 0.05f, PotOut = LedgeFace + Belly + 0.0008f;
        // The strap: how high it is on the pot, how wide and how thick it is, and how far its ears reach from the pot's middle, metres.
        private const float StrapHigh = 0.028f, StrapWide = 0.0115f, StrapThick = 0.0017f, Ears = 0.057f;
        // The cover is this wide (half) and stands open so far, degrees.
        private const float CoverReach = 0.0275f, CoverUp = 106f;
        private const int Round = 28;
        // The ledge is no more even than any old wood. Its height is felt this often, from so high down to so low, and the match lies as high as
        // the ledge is on the whole this far to each side; metres.
        private const float Felt = 0.004f, FeltFrom = 0.68f, FeltTo = 0.5f, Together = 0.009f;

        /// <summary>The match and the pot for <paramref name="coffer"/>, made when missing or out of date.</summary>
        /// <param name="yaw">How the coffer is turned in the game, degrees.</param>
        public static GameObject Build(GameObject coffer, float yaw, bool force = false)
        {
            if (coffer == null) return null;
            Strongbox.Build();   // whose iron this is
            Material iron = AssetDatabase.LoadAssetAtPath<Material>(Strongbox.IronPath);
            Material hemp = Step1GreyboxMenu.MaterialAsset("Slow_Match", new Color(0.44f, 0.37f, 0.26f), 0f, 0.1f), ash = Step1GreyboxMenu.MaterialAsset("Match_Ash", new Color(0.3f, 0.29f, 0.28f), 0f, 0.05f);
            Material powder = Step1GreyboxMenu.MaterialAsset("Black_Powder", new Color(0.022f, 0.021f, 0.022f), 0f, 0.22f);
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;
            var ledge = new Ledge(coffer, yaw);
            Mesh Saved(Mesh mesh, string name) => MadeModel.Save(mesh, $"{MadeModel.Folder}/trap_{name}.asset");
            MadeModel.Part Part(string name, Mesh mesh, Material of) => new MadeModel.Part(name, mesh, new[] { of }, Vector3.zero, Quaternion.identity, Vector3.one);
            return MadeModel.SavePrefab(PrefabPath, Stamp,
                Part(TrapRig.MatchPart, Saved(Match(ledge), "match"), hemp),
                Part("Ash", Saved(Ash(ledge), "match_ash"), ash),
                Part("Pot", Saved(Pot(ledge), "powder_pot"), iron),
                Part("Powder", Saved(Powder(), "powder"), powder),
                new MadeModel.Part(TrapRig.CoverPart, Saved(Cover(), "powder_cover"), new[] { iron }, new Vector3(PotAt - CoverReach, PotFoot + PotHigh + 0.001f, PotOut), Quaternion.Euler(0f, 0f, CoverUp), Vector3.one));
        }

        // The coffer's ledge under the match: how high it is all along, felt on the coffer as it stands in the game.
        private sealed class Ledge
        {
            private readonly List<Vector2> _felt = new List<Vector2>();   // where, and how high

            internal Ledge(GameObject coffer, float yaw)
            {
                var stand = new GameObject("TrapFuse");
                try
                {
                    using var surface = new ModelSurface(ModelFit.Place(coffer, stand.transform, ModelFit.Measure.LongestHorizontal, LootBuilder.CofferWide, yaw));
                    for (float x = PotAt; x < LitAt + Together; x += Felt)
                        if (surface.Meets(new Vector3(x, FeltFrom, LiesOut(x)), Vector3.down, FeltFrom - FeltTo, out RaycastHit wood)) _felt.Add(new Vector2(x, wood.point.y));
                }
                finally
                {
                    Object.DestroyImmediate(stand);
                }
                if (_felt.Count == 0) throw new System.InvalidOperationException("the coffer has no ledge for the trap's match");
            }

            internal float High(float x)
            {
                float sum = 0f, count = 0f;
                Vector2 nearest = _felt[0];
                foreach (Vector2 felt in _felt)
                {
                    if (Mathf.Abs(felt.x - x) < Mathf.Abs(nearest.x - x)) nearest = felt;
                    if (Mathf.Abs(felt.x - x) > Together) continue;
                    sum += felt.y;
                    count++;
                }
                return count > 0f ? sum / count : nearest.y;
            }
        }

        private static float LiesOut(float x) => Mathf.Lerp(BeforeLock, OnFlat, Mathf.SmoothStep(0f, 1f, (Mathf.Abs(x) - LockReach) / RoundLock)) + Strays * Mathf.Sin(x * 41f);

        // The middle line of the match: along the ledge and round the lock, then over the mouth of the pot and into the powder.
        private static List<Vector3> Lies(Ledge ledge, float over)
        {
            const float Step = Pitch / PerTurn;
            float high = ledge.High(PotAt + 0.05f) + over;
            var through = new List<Vector3>();
            for (float x = LitAt; x > PotAt + 0.06f; x -= 0.015f) through.Add(new Vector3(x, ledge.High(x) + over, LiesOut(x)));
            through.AddRange(new[]
            {
                new Vector3(PotAt + 0.05f, high + 0.0005f, LiesOut(PotAt + 0.05f) + 0.002f), new Vector3(PotAt + 0.031f, high + 0.0055f, PotOut - Mouth * 1.5f),
                new Vector3(PotAt + 0.015f, PotFoot + PotHigh + over + 0.0012f, PotOut - Mouth * 0.93f), new Vector3(PotAt + 0.006f, PotFoot + PotHigh - 0.0005f, PotOut - 0.0125f),
                new Vector3(PotAt + 0.002f, PotFoot + PowderHigh - 0.002f, PotOut - 0.004f),
            });
            // A smooth line through them, in even steps.
            var fine = new List<Vector3>();
            for (int i = 0; i + 1 < through.Count; i++)
            {
                Vector3 a = through[Mathf.Max(i - 1, 0)], b = through[i], c = through[i + 1], d = through[Mathf.Min(i + 2, through.Count - 1)];
                for (int k = 0; k < 12; k++)
                {
                    float t = k / 12f;
                    fine.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t)));
                }
            }
            fine.Add(through[through.Count - 1]);
            var even = new List<Vector3> { fine[0] };
            float since = 0f;
            for (int i = 1; i < fine.Count; i++)
            {
                Vector3 from = fine[i - 1];
                float left = (fine[i] - from).magnitude;
                while (since + left >= Step)
                {
                    from = Vector3.MoveTowards(from, fine[i], Step - since);
                    left = (fine[i] - from).magnitude;
                    since = 0f;
                    even.Add(from);
                }
                since += left;
            }
            return even;
        }

        private static Mesh Match(Ledge ledge)
        {
            List<Vector3> line = Lies(ledge, Radius);
            var pen = new MeshPen();
            for (int s = 0; s < Strands; s++)
            {
                var path = new List<Vector3>();
                var thick = new List<float>();
                for (int i = 0; i < line.Count; i++)
                {
                    Vector3 along = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized, side = Vector3.Cross(along, Vector3.up).normalized, up = Vector3.Cross(side, along);
                    float turn = (s / (float)Strands + i / (float)PerTurn) * 2f * Mathf.PI;
                    path.Add(line[i] + (side * Mathf.Cos(turn) + up * Mathf.Sin(turn)) * Off);
                    thick.Add(Strand);
                }
                pen.Tube(path, thick, Around);
            }
            Mesh mesh = pen.ToMesh("SlowMatch");
            // How far along it each point is: it burns away by this.
            var burns = new Vector2[mesh.vertexCount];
            for (int i = 0; i < burns.Length; i++) burns[i] = new Vector2(i / Around % line.Count / (line.Count - 1f), 0f);
            mesh.uv2 = burns;
            return mesh;
        }

        // The thread of ash that a match leaves where it lay: hidden in it until it has burnt.
        private static Mesh Ash(Ledge ledge)
        {
            var pen = new MeshPen();
            List<Vector3> line = Lies(ledge, AshRadius).FindAll(p => p.x > PotAt + 0.05f);
            pen.Tube(line, line.ConvertAll(p => AshRadius * (0.8f + 0.4f * Mathf.PerlinNoise(p.x * 300f, 0.5f))), Around);
            return pen.ToMesh("MatchAsh");
        }

        // The pot, its strap and the nails of that, and the staples over the match.
        private static Mesh Pot(Ledge ledge)
        {
            var pen = new MeshPen();
            var foot = new Vector3(PotAt, PotFoot, PotOut);
            pen.Turned(foot, new[]
            {
                new Vector2(0.0004f, 0f), new Vector2(0.0145f, 0f), new Vector2(0.0205f, 0.0045f), new Vector2(0.0262f, 0.0135f), new Vector2(Belly, 0.0245f), new Vector2(0.0278f, 0.035f),
                new Vector2(0.0246f, 0.0455f), new Vector2(0.0226f, 0.0515f), new Vector2(0.0232f, 0.0555f), new Vector2(Mouth, 0.0582f), new Vector2(Mouth, PotHigh - 0.0008f),
                new Vector2(Mouth - 0.001f, PotHigh), new Vector2(0.0222f, PotHigh), new Vector2(0.0205f, 0.0575f), new Vector2(0.0205f, PowderHigh - 0.003f),
            }, Round);

            var strap = new List<Vector3>();
            float high = PotFoot + StrapHigh, out_ = LedgeFace + StrapThick * 0.5f + 0.0002f, about = Belly + StrapThick * 0.5f;
            strap.Add(new Vector3(PotAt + Ears, high, out_));
            strap.Add(new Vector3(PotAt + about + 0.004f, high, out_));
            for (int i = 0; i <= 18; i++)
            {
                float a = Mathf.Lerp(-28f, 208f, i / 18f) * Mathf.Deg2Rad;
                strap.Add(new Vector3(PotAt + Mathf.Cos(a) * about, high, PotOut + Mathf.Sin(a) * about));
            }
            strap.Add(new Vector3(PotAt - about - 0.004f, high, out_));
            strap.Add(new Vector3(PotAt - Ears, high, out_));
            Smithy.From(pen, 3);
            pen.Bar(strap, Vector3.up, StrapThick, StrapWide, 0.0004f);
            int nail = 0;
            foreach (float side in new[] { -1f, 1f }) Smithy.Nail(pen, new Vector3(PotAt + side * (Ears - 0.0075f), high, out_ + StrapThick * 0.5f), Vector3.forward, 0.0052f, nail++);

            foreach (float x in new[] { 0.255f, -0.035f, -0.27f })
            {
                const int Bend = 9;
                const float Half = 0.0058f, Wire = 0.0013f, Foot = 0.012f;
                float line = LiesOut(x), wood = ledge.High(x), rise = 2f * Radius + Wire + 0.0006f;
                var path = new List<Vector3> { new Vector3(x, wood - Foot, line + Half) };
                for (int i = 0; i <= Bend; i++)
                {
                    float a = Mathf.PI * i / Bend;
                    path.Add(new Vector3(x, wood + Radius * 0.8f + Mathf.Sin(a) * (rise - Radius * 0.8f), line + Mathf.Cos(a) * Half));
                }
                path.Add(new Vector3(x, wood - Foot, line - Half));
                pen.Tube(path, path.ConvertAll(_ => Wire), 6);
            }
            return pen.ToMesh("PowderPot");
        }

        // A low heap of coarse grains.
        private static Mesh Powder()
        {
            var pen = new MeshPen();
            const int Rings = 7, Turns = 24;
            Vector3 At(int ring, int turn)
            {
                float share = ring / (float)Rings, a = 2f * Mathf.PI * (turn % Turns) / Turns, grain = Smithy.Chance(ring * Turns + turn % Turns, 3) - 0.5f;
                return new Vector3(PotAt + Mathf.Cos(a) * 0.0206f * share, PotFoot + PowderHigh - 0.0022f * share * share + (ring == 0 ? 0f : grain * 0.0011f), PotOut + Mathf.Sin(a) * 0.0206f * share);
            }
            for (int r = 0; r < Rings; r++)
                for (int t = 0; t < Turns; t++)
                {
                    pen.Face(Vector3.up, At(r, t), At(r + 1, t), At(r + 1, t + 1));
                    if (r > 0) pen.Face(Vector3.up, At(r, t), At(r + 1, t + 1), At(r, t + 1));
                }
            return pen.ToMesh("Powder");
        }

        // The cover as it lies on the pot; its hinge is at 0, and the pot's middle beside it, to +X.
        private static Mesh Cover()
        {
            var pen = new MeshPen();
            pen.Turned(new Vector3(CoverReach, 0f, 0f), new[]
            {
                new Vector2(0.0004f, 0f), new Vector2(0.0265f, 0f), new Vector2(0.0272f, 0.0007f), new Vector2(0.0272f, 0.002f), new Vector2(0.0262f, 0.0028f), new Vector2(0.015f, 0.0042f), new Vector2(0.0056f, 0.0048f),
                new Vector2(0.0036f, 0.0062f), new Vector2(0.0037f, 0.0078f), new Vector2(0.0056f, 0.0096f), new Vector2(0.0054f, 0.0118f), new Vector2(0.0032f, 0.0132f), new Vector2(0.0004f, 0.0135f),
            }, Round);
            pen.Rod(new Vector3(0f, 0.0008f, -0.008f), new Vector3(0f, 0.0008f, 0.008f), 0.0023f, 0.0004f, 10);
            return pen.ToMesh("PowderCover");
        }
    }
}
