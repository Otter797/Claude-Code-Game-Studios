using System.Collections.Generic;
using Gravelight.Loot;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The puzzle box, shut, with a lid that comes off. "Small ornate container" (CC-BY, see CREDITS.md) is one mesh of a bowl
    /// with its lid leant beside it: it stood open on its pedestal before anyone had solved it. This parts the two and puts the
    /// lid on. The place 0 of each part is where its maker laid it, so an opened box is one with both of them there
    /// (<see cref="LootInteractable.TakeLidOff"/>). The file itself is untouched.
    /// </summary>
    public static class PuzzleBox
    {
        /// <summary>How wide the shut box is, metres.</summary>
        public const float Wide = 0.157f;
        /// <summary>Where the made box is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/puzzle_box.prefab";

        private const string Source = "Assets/Gravelight/Models/Decor/ornate_container.glb";
        // Raised whenever the recipe below changes, so the box is made again.
        private const string Stamp = "puzzle-box-v1";
        // How the lid leans, in the file's own measure (the bowl is 12 wide): its middle, which way its knob points, and how high
        // that middle is when the lid lies on the bowl.
        private static readonly Vector3 LidMiddle = new Vector3(-1.7114f, 5.0575f, 0f), LidUp = new Vector3(-0.70318f, 0.71101f, 0f);
        private const float LidSeat = 7.326f;

        /// <summary>The box, made when missing or out of date. Null when the bowl and its lid are not in the project.</summary>
        public static GameObject Build(bool force = false)
        {
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;
            var file = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            MeshFilter pair = file != null ? file.GetComponentInChildren<MeshFilter>(true) : null;
            if (pair == null || pair.sharedMesh == null) return null;
            List<Mesh> two = StoneTombs.Apart(pair.sharedMesh);
            if (two.Count != 2)
            {
                Debug.LogError($"[Gravelight] {Source} is {two.Count} separate pieces, not a bowl and its lid (has the model changed?).");
                return null;
            }
            // Leant against the bowl, the lid reaches higher.
            two.Sort((a, b) => a.bounds.max.y.CompareTo(b.bounds.max.y));
            Mesh bowl = two[0], lid = two[1];
            Bounds both = bowl.bounds;
            both.Encapsulate(lid.bounds);
            var ground = new Vector3(both.center.x, both.min.y, both.center.z);
            foreach (Mesh part in two)
            {
                part.vertices = System.Array.ConvertAll(part.vertices, p => p - ground);
                part.RecalculateBounds();
            }
            bowl.name = "puzzle_box_bowl";
            lid.name = "puzzle_box_lid";
            Quaternion upright = Quaternion.FromToRotation(LidUp, Vector3.up);
            Vector3 middle = new Vector3(-bowl.bounds.center.x, 0f, -bowl.bounds.center.z), seat = new Vector3(0f, LidSeat - ground.y, 0f) - upright * (LidMiddle - ground);
            Material[] paint = pair.GetComponent<MeshRenderer>().sharedMaterials;
            return MadeModel.SavePrefab(PrefabPath, Stamp,
                new MadeModel.Part(LootInteractable.BowlName, MadeModel.Save(bowl, MadeModel.Folder + "/puzzle_box_bowl_mesh.asset"), paint, middle, Quaternion.identity, Vector3.one),
                new MadeModel.Part(LootInteractable.LidName, MadeModel.Save(lid, MadeModel.Folder + "/puzzle_box_lid_mesh.asset"), paint, seat, upright, Vector3.one));
        }
    }
}
