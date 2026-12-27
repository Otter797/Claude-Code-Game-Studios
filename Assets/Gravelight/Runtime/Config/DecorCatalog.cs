using System;
using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>One piece of furniture or decor standing in a room.</summary>
    [Serializable]
    public struct DecorSpot
    {
        [Tooltip("Which model (an id from the decor catalogue).")]
        public string Id;
        [Tooltip("Where its base stands. Y lifts it (a picture on a wall, a chandelier).")]
        public Vector3 Position;
        [Tooltip("Degrees about Y. At 0 the model's front faces +Z.")]
        public float Yaw;
        [Tooltip("On = it is set down on whatever is under the spot (a table top), ignoring Position.y.")]
        public bool Rest;
        [Tooltip("On = it is moved straight back until it stands against what is behind it (a wall). A piece with flames stays on its spot: they would burn the wall white.")]
        public bool AgainstWall;
        [Tooltip("On = it is moved up to the walls of the corner it stands near, whichever way it is turned. Not a piece with flames, as above.")]
        public bool InCorner;

        public DecorSpot(string id, float x, float z, float yaw, float y = 0f, bool rest = false)
        {
            Id = id;
            Position = new Vector3(x, y, z);
            Yaw = yaw;
            Rest = rest;
            AgainstWall = InCorner = false;
        }

        public DecorSpot(string id, Vector3 position, float yaw, bool rest = false, bool againstWall = false, bool inCorner = false)
        {
            Id = id;
            Position = position;
            Yaw = yaw;
            Rest = rest;
            AgainstWall = againstWall;
            InCorner = inCorner;
        }
    }

    /// <summary>Water that stands on a floor.</summary>
    [Serializable]
    public struct PuddleSpot
    {
        [Tooltip("Its middle, on the floor.")]
        public Vector3 Position;
        [Tooltip("How wide the square is that it lies in, metres. The water fills about two thirds of that.")]
        public float Size;
        [Tooltip("Degrees about Y.")]
        public float Yaw;
        [Tooltip("Which of the shapes on the water's picture, 0 to 3.")]
        public int Shape;

        public PuddleSpot(Vector3 position, float size, float yaw, int shape)
        {
            Position = position;
            Size = size;
            Yaw = yaw;
            Shape = shape;
        }
    }

    /// <summary>Replaces those of a placed model's materials whose name contains <see cref="Named"/>.</summary>
    [Serializable]
    public struct MaterialSwap
    {
        [Tooltip("A fragment of the names of the materials to replace (any case).")]
        public string Named;
        public Material With;
    }

    /// <summary>The light that a piece's own flames give: the candles of a stand, the embers of a forge.</summary>
    [Serializable]
    public struct DecorFire
    {
        [Tooltip("Where the light is, in shares of the piece as it is fitted: 0 to 1 across, up, and from its back to its front.")]
        public Vector3 At;
        [Tooltip("How much light it gives the room, lumens (one candle gives about 12). 0 = none.")]
        [Min(0f)] public float Lumens;
        [Tooltip("How far that reaches, metres.")]
        [Min(0.1f)] public float Range;
        [Tooltip("How much of it falls on the piece itself, lumens: its flames are too close to it for the full light, which would draw it plain white.")]
        [Min(0f)] public float OwnLumens;
        public Color Color;
        [Tooltip("For a wood fire: where each of its moving flames has its foot, in shares of the piece as above, and (w) how tall it is, metres. A candle's flames are part of its model.")]
        public Vector4[] Flames;
        [Tooltip("What glows under the flames, put down as it was made.")]
        public GameObject Embers;
        [Tooltip("Where the embers lie, in shares of the piece as above.")]
        public Vector3 EmbersAt;
        [Tooltip("On = the piece holds its light in but for its opening, and what stands before it throws a shadow, as at a hearth. Off = the light goes through everything, which does for a few candles.")]
        public bool Shadows;
    }

    /// <summary>One model of the catalogue and how it is fitted.</summary>
    [Serializable]
    public struct DecorEntry
    {
        public string Id;
        public GameObject Model;
        [Tooltip("Name fragments of the parts to keep from a pack (see ModelFit.Matches). Empty keeps all.")]
        public string Part;
        [Tooltip("Which side of the model Size sets.")]
        public ModelFit.Measure Measure;
        [Min(0.01f)] public float Size;
        [Tooltip("Turns the model so its front faces +Z, degrees.")]
        public float Yaw;
        [Tooltip("Lays the model down or stands it up before the yaw, degrees.")]
        public Vector3 Tilt;
        [Tooltip("How much of its height is set under the floor, 0..1: hides the patch of ground a scanned model stands on.")]
        [Range(0f, 0.9f)] public float Sink;
        [Tooltip("On = it blocks movement (a box around it).")]
        public bool Solid;
        [Tooltip("For a thing that is walked on, like a carpet: how high its surface lies, metres. It then carries whoever stands on it and what falls there. 0 = nothing of it stops anything, unless it is solid.")]
        [Min(0f)] public float Underfoot;
        [Tooltip("Materials replaced on the placed model: clear glass for a pane that draws black, a painting for a blank canvas.")]
        public MaterialSwap[] Swaps;
        [Tooltip("The light its flames give.")]
        public DecorFire Fire;
    }

    /// <summary>
    /// The furniture and decor models a map can place (credits in CREDITS.md), written by the
    /// editor's decor step. A map's <see cref="DecorSpot"/>s name entries by id; a spot whose id is
    /// missing here, or whose model is not in the project, is skipped.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Decor Catalog", fileName = "DecorCatalog")]
    public sealed class DecorCatalog : ScriptableObject
    {
        public DecorEntry[] Entries = new DecorEntry[0];
        [Tooltip("Decor is hidden beyond this distance, metres.")]
        [Min(4f)] public float CullDistance = 30f;

        [Tooltip("What water that stands on a floor does to the stones under it: an HDRP decal, with four shapes of puddles on its picture. Empty = the floors are dry.")]
        public Material Water;

        /// <summary>The entry called <paramref name="id"/>; false when there is none.</summary>
        public bool TryFind(string id, out DecorEntry entry)
        {
            if (Entries != null)
                foreach (DecorEntry e in Entries)
                    if (e.Id == id)
                    {
                        entry = e;
                        return true;
                    }
            entry = default;
            return false;
        }
    }
}
