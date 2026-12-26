using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// Looking up in a room of the manor, one sees the ceiling that was made for it. The storey the city puts on top of the house
    /// was one block over each room: its flat underside hid the vaults of the crypt, the chapel and the treasury and the boards
    /// between the coffers, and nobody noticed for a fortnight (model audit, 2026-12-25). This is the manor as it is built.
    /// </summary>
    public sealed class CeilingSightTests
    {
        // How far apart the places are, how far they keep from the walls, and how high up one looks from: above the furniture, metres.
        private const float Apart = 1.5f, FromWalls = 1f, From = 3.5f, Far = 20f;
        // How much lower than its crown a vault may be where it is looked at, and how far coffers are let into the ceiling, metres.
        private const float NearCrown = 0.35f, Coffer = 0.25f;

        [Test]
        public void LookingUp_OneSeesTheCeilingMadeForTheRoom()
        {
            var layout = AssetDatabase.LoadAssetAtPath<ManorConfig>("Assets/Gravelight/Config/ManorConfig.asset");
            string[] open = AssetDatabase.LoadAssetAtPath<AtmosphereConfig>("Assets/Gravelight/Config/AtmosphereConfig.asset").OpenRooms;
            var built = new BuiltBlocks("AshfordManorGreybox", "ManorConfig");
            try
            {
                var wrong = new List<string>();
                int rooms = 0;
                foreach (ManorRoom room in layout.Rooms)
                {
                    if (System.Array.IndexOf(open, room.Name) >= 0) continue;
                    rooms++;
                    float highest = float.MinValue;
                    var seen = new HashSet<string>();
                    Vector2 half = room.Size * 0.5f - Vector2.one * FromWalls;
                    for (float x = -half.x; x <= half.x; x += Apart)
                        for (float z = -half.y; z <= half.y; z += Apart)
                        {
                            RaycastHit[] over = Physics.RaycastAll(new Vector3(room.Center.x + x, From, room.Center.y + z), Vector3.up, Far, ~0, QueryTriggerInteraction.Ignore);
                            // Of what is over the room: chandeliers and the tops of pillars are not the ceiling.
                            foreach (RaycastHit hit in over.OrderBy(h => h.distance))
                            {
                                Transform roof = Over(hit.transform, "Roof_" + room.Name);
                                if (roof == null) continue;
                                if (roof.parent != null && roof.parent.name == "ManorRoofs") seen.Add(hit.transform.name);
                                highest = Mathf.Max(highest, hit.point.y);
                                break;
                            }
                        }
                    RoomCeiling ceiling = layout.CeilingFor(room.Name);
                    bool vault = ceiling.Style == CeilingStyle.Barrel || ceiling.Style == CeilingStyle.Groin;
                    bool coffers = ceiling.Style == CeilingStyle.Coffered || ceiling.Style == CeilingStyle.Plaster;
                    float least = layout.WallHeight + (vault ? ceiling.Rise - NearCrown : coffers ? Coffer : -0.01f);
                    if (seen.Count > 0) wrong.Add($"{room.Name}: under its {ceiling.Style} ceiling hangs the city's {string.Join(", ", seen)}");
                    if (highest < least) wrong.Add($"{room.Name}: its {ceiling.Style} ceiling is seen up to {highest:0.00} m, not to {least:0.00} m");
                }
                Assert.GreaterOrEqual(rooms, 7, "rooms looked at");
                Assert.IsEmpty(wrong, string.Join("\n", wrong));
            }
            finally
            {
                built.Close();
            }
        }

        [Test]
        public void NoRoof_HangsIntoTheRoomNextDoor()
        {
            var layout = AssetDatabase.LoadAssetAtPath<ManorConfig>("Assets/Gravelight/Config/ManorConfig.asset");
            string[] open = AssetDatabase.LoadAssetAtPath<AtmosphereConfig>("Assets/Gravelight/Config/AtmosphereConfig.asset").OpenRooms;
            var built = new BuiltBlocks("AshfordManorGreybox", "ManorConfig");
            try
            {
                // The slates over the hall came through the chapel's vault, half a metre out of its end wall (2026-12-26).
                foreach (MeshFilter end in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                    if (end.name == "EndWalls" || end.name == "Cornice") end.gameObject.AddComponent<MeshCollider>().sharedMesh = end.sharedMesh;   // these hide what is behind them too
                Physics.SyncTransforms();
                var seen = new Dictionary<string, (int count, Vector3 at)>();
                const int ways = 1500;
                foreach (ManorRoom room in layout.Rooms)
                {
                    if (System.Array.IndexOf(open, room.Name) >= 0) continue;
                    Vector2 half = room.Size * 0.5f - Vector2.one * layout.WallThickness * 0.5f;
                    for (float x = FromWalls - half.x; x < half.x; x += Apart * 2f)
                        for (float z = FromWalls - half.y; z < half.y; z += Apart * 2f)
                            for (int i = 0; i < ways; i++)
                            {
                                float up = (i + 0.5f) / ways, round = i * 2.39996323f, across = Mathf.Sqrt(1f - up * up);
                                var way = new Vector3(Mathf.Cos(round) * across, up, Mathf.Sin(round) * across);
                                if (!Physics.Raycast(new Vector3(room.Center.x + x, 1.65f, room.Center.y + z), way, out RaycastHit hit, Far, ~0, QueryTriggerInteraction.Ignore)) continue;
                                if (Mathf.Abs(hit.point.x - room.Center.x) > half.x || Mathf.Abs(hit.point.z - room.Center.y) > half.y || Over(hit.transform, "ManorRoofs") == null) continue;
                                string what = $"{room.Name}: {hit.transform.parent.parent.name}/{hit.transform.name}";
                                seen.TryGetValue(what, out (int count, Vector3 at) known);
                                seen[what] = (known.count + 1, hit.point);
                            }
                }
                Assert.IsEmpty(seen, string.Join("\n", seen.Select(s => $"{s.Key} seen {s.Value.count} times, last at {s.Value.at}")));
            }
            finally
            {
                built.Close();
            }
        }

        [Test]
        public void TheOldRoof_IsNowhereToBeSeen()
        {
            var built = new BuiltBlocks("AshfordManorGreybox", "ManorConfig");
            try
            {
                // The ends of the slate roofs are not blocks, and hide what is behind them all the same.
                foreach (MeshFilter gable in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                    if (gable.name == "Gable") gable.gameObject.AddComponent<MeshCollider>().sharedMesh = gable.sharedMesh;
                Physics.SyncTransforms();
                var seen = new List<string>();
                int looked = 0;
                Assert.IsTrue(built.All.Any(r => r.name == "Band" && built.InSight(r.bounds.center + Vector3.back * r.bounds.extents.z, Vector3.back)),
                    "the storey that hides it can be seen from the yard");
                foreach (Renderer block in built.All)
                {
                    if (block.name != "Slab" && !block.name.StartsWith("Parapet_")) continue;
                    looked++;
                    Bounds b = block.bounds;
                    foreach (Vector3 way in new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward, Vector3.up })
                    {
                        // Only the sides that face away from its room: the inner ones are the ceiling's to hide.
                        Vector3 room = Over(block.transform, block.transform.parent.name).position;
                        Vector3 face = b.center + Vector3.Scale(way, b.extents);
                        if (way != Vector3.up && Vector3.Dot(face - room, way) < 0f) continue;
                        Vector3 along = way.x != 0f ? Vector3.forward : Vector3.right, up = way.y != 0f ? Vector3.forward : Vector3.up;
                        for (float s = -0.98f; s <= 0.98f; s += 0.14f)
                            foreach (float v in new[] { -0.9f, 0f, 0.9f })
                            {
                                Vector3 at = face + Vector3.Scale(along * s + up * v, b.extents);
                                if (built.InSight(at, way)) seen.Add($"{block.transform.parent.name}/{block.name} at {at}, facing {way}");
                            }
                    }
                }
                Assert.GreaterOrEqual(looked, 7, "pieces of the old roof looked at");
                Assert.IsEmpty(seen, $"{seen.Count} places where it shows:\n" + string.Join("\n", seen));
            }
            finally
            {
                built.Close();
            }
        }

        private static Transform Over(Transform of, string name)
        {
            for (Transform t = of; t != null; t = t.parent)
                if (t.name == name) return t;
            return null;
        }
    }
}
