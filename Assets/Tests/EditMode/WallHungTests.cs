using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Game;
using Gravelight.Loot;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// What hangs on a wall touches it. The undercity's plan had its brick 35 cm further into the rooms than it stands, so
    /// every torch, the tapestry and the vault's door hung in the air in front of it (model pass, 2026-12-25). These are
    /// the maps as they are built.
    /// </summary>
    public sealed class WallHungTests
    {
        // The most air there may be behind a thing on a wall, how deep it may be set into what it hangs on, and how far behind it to look, metres.
        private const float Air = 0.05f, SetIn = 0.2f, Look = 2f;

        [TestCase("AshfordManorGreybox", 40)]
        [TestCase("UndercityGreybox", 25)]
        public void WhatHangsOnAWall_TouchesIt(string map, int atLeast)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            try
            {
                Transform root = scene.GetRootGameObjects().Select(g => g.transform).First(t => t.Find("Structure") != null);
                // The timbers of a wall stop nobody: here they are felt for, as they are drawn.
                foreach (MeshFilter part in root.Find("Structure").GetComponentsInChildren<MeshFilter>())
                    if (part.sharedMesh != null && !part.TryGetComponent(out Collider _) && part.TryGetComponent(out Renderer drawn) && drawn.enabled)
                        part.gameObject.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
                Physics.SyncTransforms();

                List<Transform> hung = Hung(root).ToList();
                Assert.GreaterOrEqual(hung.Count, atLeast, "things that hang on a wall");
                var wrong = new List<string>();
                foreach (Transform thing in hung)
                {
                    float behind = Behind(thing);
                    if (behind > Air) wrong.Add($"{thing.name} at {thing.position} hangs {behind * 100f:0} cm off its wall");
                    if (behind < -SetIn) wrong.Add($"{thing.name} at {thing.position} is {-behind * 100f:0} cm inside its wall");
                }
                Assert.IsEmpty(wrong, $"{wrong.Count} of {hung.Count}:\n" + string.Join("\n", wrong));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static IEnumerable<Transform> Hung(Transform root)
        {
            foreach (TorchFlicker fire in root.GetComponentsInChildren<TorchFlicker>())
                if (fire.transform.parent.name.StartsWith(LitMap.Torch)) yield return fire.transform.parent;
            foreach (LootInteractable loot in root.GetComponentsInChildren<LootInteractable>())
                if (loot.Kind == LootKind.RuneVault || (loot.Kind == LootKind.HiddenMechanism && !loot.name.ToLowerInvariant().Contains("book"))) yield return loot.transform;
            Transform decor = root.Find("Decor");
            if (decor == null) yield break;
            foreach (Transform piece in decor)
                if (WallHang.IsHung(piece.name) && WallHang.Hangs(piece)) yield return piece;
        }

        // The cupboard in the wall behind a hidden cache belongs to it, and so does what stops up a burrow; neither hangs on the wall.
        private static bool InTheHole(Transform part, Transform thing)
        {
            for (; part != null && part != thing; part = part.parent)
                if (part.name == WallNiche.Name || part.name == LootInteractable.PlugName) return true;
            return false;
        }

        // How much air there is between the back of a thing and the nearest of what is behind it, metres: less than none when it is set in.
        private static float Behind(Transform thing)
        {
            var solid = new Bounds();
            foreach (Renderer drawn in thing.GetComponentsInChildren<Renderer>())
            {
                if (!drawn.enabled || drawn.TryGetComponent(out FlamePicture _) || InTheHole(drawn.transform, thing)) continue;
                if (solid.size == Vector3.zero) solid = drawn.bounds;
                else solid.Encapsulate(drawn.bounds);
            }
            Vector3 ahead = thing.forward, across = thing.right;
            float Along(Vector3 axis) => Mathf.Abs(axis.x) * solid.extents.x + Mathf.Abs(axis.z) * solid.extents.z;
            float deep = Along(ahead), wide = Along(across), nearest = float.MaxValue;
            // Right out to its edges: a wide picture rests on the two posts behind them.
            for (int i = -3; i <= 3; i++)
                for (int j = -1; j <= 1; j++)
                {
                    Vector3 front = solid.center + ahead * deep + across * (i * wide * 0.325f) + Vector3.up * (j * solid.extents.y * 0.8f);
                    foreach (RaycastHit hit in Physics.RaycastAll(front, -ahead, deep * 2f + Look, ~0, QueryTriggerInteraction.Ignore))
                        if (!hit.collider.transform.IsChildOf(thing)) nearest = Mathf.Min(nearest, hit.distance - deep * 2f);
                }
            return nearest;
        }
    }
}
