using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Skills;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>What a spell lights as it flies and strikes, and how the effects meet the floor, the walls and whoever they hold.</summary>
    public sealed class EffectLightTests : EffectStage
    {
        // More light than this on a floor or a wall is a white patch in the picture, and less than this is not noticed, lux.
        private const float Burnt = 900f, Seen = 25f;

        private static readonly string[] Spells = { "WandConfig", "SpellOrbConfig", "CultistBolt", nameof(SkillId.Fireball), nameof(SkillId.FrostNova), nameof(SkillId.ChainLightning) };

        // The light of "lights" on a spot whose surface faces "outward". One without HDRP's own part gives none.
        private static float Lux(IEnumerable<Light> lights, Vector3 at, Vector3 outward)
        {
            float sum = 0f;
            foreach (Light l in lights)
            {
                if (l == null || !l.isActiveAndEnabled || !l.TryGetComponent(out HDAdditionalLightData hd)) continue;
                Vector3 to = l.transform.position - at;
                float far = to.magnitude, near = Mathf.Clamp01(1f - Mathf.Pow(far / l.range, 4f));
                sum += l.intensity * Mathf.Max(0f, Vector3.Dot(to / far, outward)) * near * near / (far * far + hd.shapeRadius * hd.shapeRadius);
            }
            return sum;
        }

        // The brightest spot of the floor and of the wall.
        private static float Brightest(List<Light> lights)
        {
            float most = 0f;
            if (lights.Count == 0) return most;
            for (float x = -3f; x <= 3f; x += 0.2f)
                for (float y = 0f; y <= 4f; y += 0.2f)
                    most = Mathf.Max(most, Lux(lights, new Vector3(x, 0f, y), Vector3.up), Lux(lights, new Vector3(x, y, WallAt - 0.2f), Vector3.back));
            return most;
        }

        private static List<Light> Lights(ICollection<Light> before) => Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => !before.Contains(l)).ToList();

        [UnityTest]
        public IEnumerator ASpell_LightsWhatIsNear_AndBurnsNothingWhite([ValueSource(nameof(Spells))] string spell)
        {
            bool skill = System.Enum.TryParse(spell, out SkillId id);
            Build(PlayerClass.Wizard, skill ? new[] { id } : new SkillId[0], skill ? new[] { new Vector3(0f, 0f, 3.4f), new Vector3(1.7f, 0f, 3.8f) } : new Vector3[0]);
            Wall(0f);
            yield return null;
            List<Light> before = Lights(new Light[0]);
            if (skill) Keys.PressSkill(0);
            else if (spell == "CultistBolt") EnemyBolt.Launch(null, null, new Vector3(0f, 1.4f, 1f), new Vector3(0f, 1.4f, WallAt), 9f, 0f, new BanditConfigColor().Bolt);
            else Shoot("Weapons/" + spell);
            float most = 0f;
            for (float until = Time.time + 1f; Time.time < until;)
            {
                yield return null;
                most = Mathf.Max(most, Brightest(Lights(before)));
            }
            Assert.That(most, Is.InRange(Seen, Burnt), "the most light on any spot of the floor and the wall, lux");
        }

        // A cultist's bolt has the colour of the settings a cultist starts with.
        private readonly struct BanditConfigColor
        {
            public Color Bolt
            {
                get
                {
                    var config = ScriptableObject.CreateInstance<BanditConfig>();
                    Color color = config.BoltColor;
                    Object.Destroy(config);
                    return color;
                }
            }
        }

        [UnityTest]
        public IEnumerator AFireball_LightsItsWay()
        {
            Build(PlayerClass.Wizard, new[] { SkillId.Fireball });
            yield return null;
            List<Light> before = Lights(new Light[0]);
            Keys.PressSkill(0);
            FireballProjectile ball = null;
            for (float until = Time.time + 1f; Time.time < until && ball == null; ball = Object.FindFirstObjectByType<FireballProjectile>()) yield return null;
            yield return null;
            Vector3 under = Vector3.ProjectOnPlane(ball.transform.position, Vector3.up);
            Assert.That(Lux(Lights(before), under, Vector3.up), Is.InRange(Seen, Burnt), "on the floor under it, lux");
        }

        [UnityTest]
        public IEnumerator AFireballsBurst_LiesOnTheFloor_AndLooksAsItWouldWithoutOne()
        {
            Build(PlayerClass.Wizard, new[] { SkillId.Fireball }, new Vector3(0f, 0f, 8f));
            yield return null;
            Keys.PressSkill(0);
            Flipbook old = FireballProjectile.LastExplosion;
            for (float until = Time.time + 2f; Time.time < until && (FireballProjectile.LastExplosion == old || FireballProjectile.LastExplosion == null);) yield return null;
            Flipbook burst = FireballProjectile.LastExplosion;
            Assert.IsTrue(burst != null, "it bursts");
            yield return null;
            Transform card = burst.transform, eye = Camera.main.transform;
            List<Vector3> points = Points(burst.gameObject, null);
            Assert.Greater(points.Min(p => p.y), 0f, "none of it is under the floor, which would cut it off in a line");
            float ahead = Vector3.Dot(card.position - eye.position, eye.forward);
            Assert.Less(points.Max(p => Vector3.Dot(p - eye.position, eye.forward)), ahead - 1f, "it is drawn at the near side of its cloud, clear of a wall behind it");
            foreach (Vector2 corner in new[] { new Vector2(-0.5f, -0.5f), new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, -0.5f) })
            {
                Vector2 flat = Camera.main.WorldToViewportPoint(card.TransformPoint(corner));
                Assert.Less(points.Min(p => ((Vector2)Camera.main.WorldToViewportPoint(p) - flat).magnitude), 0.003f, $"its corner {corner} is seen where that of a flat card would be");
            }
        }

        [UnityTest]
        public IEnumerator AFlash_IsNotCutOffByTheWallItStrikes([Values("WandConfig", "SpellOrbConfig")] string weapon)
        {
            Build(PlayerClass.Wizard, new SkillId[0]);
            var wall = Wall(40f).GetComponent<Collider>();   // it turns away from the eye
            yield return null;
            Shoot("Weapons/" + weapon);
            GameObject flash = null;
            for (float until = Time.time + 1f; Time.time < until && flash == null; flash = GameObject.Find("GlowFlash")) yield return null;
            Assert.IsNotNull(flash, "it flashes where it strikes");
            yield return null;
            MeshFilter glow = flash.GetComponentInChildren<MeshFilter>();
            Vector3[] points = glow.sharedMesh.vertices;
            Vector2[] picture = glow.sharedMesh.uv;
            int[] corners = glow.sharedMesh.triangles;
            Vector3 eye = Camera.main.transform.position;
            int all = 0, hidden = 0;
            for (int i = 0; i < corners.Length; i += 3)
                for (float a = 0.05f; a < 1f; a += 0.1f)
                    for (float b = 0.05f; a + b < 1f; b += 0.1f)
                    {
                        Vector2 at = picture[corners[i]] * (1f - a - b) + picture[corners[i + 1]] * a + picture[corners[i + 2]] * b;
                        if ((at - Vector2.one * 0.5f).magnitude > 0.35f) continue;   // there is next to nothing to see of the glow
                        Vector3 sight = glow.transform.TransformPoint(points[corners[i]] * (1f - a - b) + points[corners[i + 1]] * a + points[corners[i + 2]] * b) - eye;
                        all++;
                        if (wall.Raycast(new Ray(eye, sight), out _, sight.magnitude)) hidden++;
                    }
            Assert.Greater(all, 20, "points of the glow looked at");
            Assert.Less(hidden / (float)all, 0.02f, "how much of the glow is behind the wall, which ends it in a straight line");
        }

        // A staff in the wizard's hand, leaning as the game holds one. Its head is at 0.8 up its half.
        private Transform Staff()
        {
            Transform eyes = Arena.Player.Eyes;
            foreach (Transform old in eyes.GetComponentsInChildren<Transform>().Where(t => t.name == HeldModel.HolderName)) old.name = "Before";
            GameObject staff = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(staff.GetComponent<Collider>());
            Transform holder = new GameObject(HeldModel.HolderName).transform;
            holder.SetParent(eyes, false);
            holder.localPosition = LongswordAttack.RestPosition();
            holder.localRotation = LongswordAttack.RestRotation;
            staff.transform.SetParent(holder, false);
            staff.transform.localScale = new Vector3(0.05f, 0.5f, 0.05f);
            return staff.transform;
        }

        // Where a point of a thing was when the last frame was drawn. A test goes on in the middle of the next one, when the wizard may have
        // moved on already: he settles on the floor by up to 8 cm in one frame, and the stroke then seemed to have left the staff.
        private sealed class AsDrawn : MonoBehaviour
        {
            private Transform _thing;
            private Vector3 _point;
            public Vector3 At { get; private set; }

            public static AsDrawn Watch(Transform thing, Vector3 point)
            {
                AsDrawn watch = thing.gameObject.AddComponent<AsDrawn>();
                (watch._thing, watch._point) = (thing, point);
                return watch;
            }

            private void LateUpdate() => At = _thing.TransformPoint(_point);
        }

        [UnityTest]
        public IEnumerator Lightning_ComesOutOfTheStaffsHead_AndStaysOnIt()
        {
            Build(PlayerClass.Wizard, new[] { SkillId.ChainLightning }, new Vector3(0f, 0f, 4f));
            yield return null;
            Transform eyes = Arena.Player.Eyes;
            AsDrawn staff = AsDrawn.Watch(Staff(), Vector3.up * 0.8f);
            Keys.PressSkill(0);
            GameObject stroke = null;
            for (float until = Time.time + 1f; Time.time < until && stroke == null; stroke = GameObject.Find("Lightning")) yield return null;
            Assert.IsNotNull(stroke, "it strikes");
            yield return null;   // drawn once
            int seen = 0;
            for (float yaw = 0f; stroke != null; yaw += 6f)
            {
                Vector3 head = staff.At;
                Assert.Less(Points(stroke, null).Min(p => (p - head).magnitude), 0.01f, $"metres from the staff's head to where the stroke begins, {yaw} degrees on");
                if (seen++ == 0)
                {
                    Vector3 at = eyes.InverseTransformPoint(head);
                    float asSeen = Points(stroke, eyes).Where(p => p.z > 0.1f && p.z < 1f && Mathf.Abs(p.x - at.x) < 0.4f).Max(p => Mathf.Abs(p.y - at.y));
                    Assert.Less(asSeen, 0.35f, "it is a thread before the eyes and not a band across the view");
                }
                Arena.Player.SetViewAngles(yaw + 6f, 0f);   // the wizard looks about while it flashes
                yield return null;
            }
            Assert.Greater(seen, 3, "frames in which it was looked at");
        }

        [UnityTest]
        public IEnumerator ATail_FadesAtItsHeadToo_OnceItsBallIsGone()
        {
            Build(PlayerClass.Wizard, new SkillId[0]);
            Wall(0f);
            yield return null;
            ArrowProjectile shot = Shoot("Weapons/WandConfig");
            for (float until = Time.time + 1f; Time.time < until && shot != null;) yield return null;
            yield return null;
            GameObject tail = GameObject.Find("GlowTail");
            Assert.IsNotNull(tail, "the light lingers behind it");
            // Across the ribbon it shows the round glow from rim to rim: through its middle (0.5) where it is bright, at its rim (1) where it is not seen.
            Vector2[] picture = tail.GetComponent<MeshFilter>().sharedMesh.uv;
            Assert.Greater(picture.Length, 4);
            Assert.Greater(picture[0].x, 0.95f, "its head does not end in a hard edge");
            Assert.Less(picture.Min(p => p.x), 0.7f, "the rest of it is bright");
        }

        [UnityTest]
        public IEnumerator Frost_CoversACarpetBesideTheWizard()
        {
            // It lay under the great hall's: one flat picture a hair's breadth over the floor.
            Build(PlayerClass.Wizard, new SkillId[0]);
            GameObject carpet = GameObject.CreatePrimitive(PrimitiveType.Cube), chest = GameObject.CreatePrimitive(PrimitiveType.Cube);
            carpet.transform.SetParent(Arena.Root.transform, false);
            carpet.transform.localScale = new Vector3(2.6f, 0.024f, 5.5f);   // half of it under the floor
            carpet.transform.position = new Vector3(2.2f, 0f, 0f);
            chest.transform.SetParent(Arena.Root.transform, false);
            chest.transform.localScale = new Vector3(1f, 0.5f, 0.6f);
            chest.transform.position = new Vector3(-2f, 0.25f, 0f);
            Physics.SyncTransforms();
            Assert.IsTrue(IceRing.Rise(Vector3.zero, 3.5f, Color.cyan));
            yield return null;
            Transform frost = Object.FindFirstObjectByType<IceRing>().transform.Find("Frost");
            Assert.IsNotNull(frost, "the frost is there");
            Assert.That(frost.position.y, Is.InRange(0.013f, 0.05f), "over the carpet, and not up on the chest");
        }

        [UnityTest]
        public IEnumerator ASnare_StaysOnTheLegItHolds()
        {
            Build(PlayerClass.Ranger, new SkillId[0], new Vector3(0f, 0f, 4f));
            yield return null;
            BanditAI caught = BanditAI.Living[0];
            SnareTrap.Place(new Vector3(0.1f, 0f, 3.9f), 0.6f, 3f, 10f);
            for (float until = Time.time + 1f; Time.time < until && Object.FindFirstObjectByType<SprungSnare>() == null;) yield return null;
            SprungSnare snare = Object.FindFirstObjectByType<SprungSnare>();
            Assert.IsNotNull(snare, "it shuts");
            yield return new WaitForSeconds(0.2f);
            Vector3 was = caught.transform.position;
            caught.transform.position += new Vector3(0.2f, 0f, -0.1f);   // the leg goes on to where the held one stands
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.4f);
            Assert.Greater((caught.transform.position - was).magnitude, 0.15f, "the leg has moved");
            Vector3 off = Vector3.ProjectOnPlane(snare.transform.position - caught.transform.position, Vector3.up);
            Assert.Less(off.magnitude, 0.03f, "metres from the leg");
            Assert.AreEqual(0f, snare.transform.position.y, 0.01f, "it stays on the floor");
        }
    }
}
