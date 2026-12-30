using System.Linq;
using Gravelight.Loot;
using UnityEditor;
using UnityEngine;
using static Gravelight.EditorTools.LockStudio;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The pictures of the strongbox's lock for the screen on which it is worked (see <see cref="SafeLockView"/>): the front of the
    /// box close up, and its dial and the handle on it, each by itself on nothing, for they turn there. They are photographs of the
    /// model that stands in the house (see <see cref="Strongbox"/>), taken when they are missing or out of date.
    /// </summary>
    public static class LockPictures
    {
        /// <summary>Where the pictures are saved.</summary>
        public const string FrontPath = Dir + "strongbox_front.jpg", DialPath = Dir + "strongbox_dial.png", HandlePath = Dir + "strongbox_handle.png", ShadowPath = Dir + "strongbox_handle_shadow.png";

        private const string Dir = "Assets/Gravelight/Textures/Locks/";
        // Raised whenever the box, the light or the filming changes, so that they are taken again.
        private const string Stamp = "strongbox-lock-v6";

        // How many texels the pictures are wide, and how many there are round the handle's shadow for its soft edge.
        private const int FrontPixels = 1600, DialPixels = 1024, HandlePixels = 512, Room = 16;
        // Seen from as near as this, wood and iron show finer grain than their pictures hold: they are laid on this much smaller.
        private const float NearWood = 2.2f, NearIron = 1.4f;

        /// <summary>Takes the pictures when they are missing or out of date. False when there is no strongbox to take them of.</summary>
        public static bool Build(bool force = false)
        {
            if (!force && new[] { FrontPath, DialPath, HandlePath, ShadowPath }.All(path => ModelMaterials.IsMade(path, Stamp))) return true;
            GameObject box = Strongbox.Build();
            if (box == null || Blind) return false;
            using var studio = new LockStudio("LockPictures");
            Transform shown = studio.Bring(box);
            foreach (Renderer r in shown.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => Near(studio, m)).ToArray();
            Transform dial = shown.Find(Strongbox.DialName), handle = shown.Find(Strongbox.HandleName);
            dial.gameObject.SetActive(false);
            handle.gameObject.SetActive(false);
            int high = Mathf.RoundToInt(FrontPixels * SafeLockView.FrontSize.y / SafeLockView.FrontSize.x);
            Save(FrontPath, FrontPixels, high, false, studio.Film(shown, Strongbox.DialAt, Frame(SafeLockView.FrontSize), FrontPixels, high, false), Stamp);

            foreach (Transform part in shown) part.gameObject.SetActive(part == dial);
            Save(DialPath, DialPixels, DialPixels, true, studio.Film(shown, Strongbox.DialAt, Frame(Vector2.one * SafeLockView.DialSize), DialPixels, DialPixels, true), Stamp);
            foreach (Transform part in shown) part.gameObject.SetActive(part == handle);
            Color[] turned = studio.Film(shown, Strongbox.DialAt, Frame(Vector2.one * SafeLockView.HandleSize), HandlePixels, HandlePixels, true);
            Save(HandlePath, HandlePixels, HandlePixels, true, turned, Stamp);
            int across = ShadowPixels(HandlePixels, Room);
            Save(ShadowPath, across, across, true, Shadow(turned, HandlePixels, Room), Stamp);
            return true;
        }

        /// <summary>One of the pictures, or null.</summary>
        public static Sprite Of(string path) => LockStudio.Of(path);

        // So much of the screen round the middle of the dial, metres.
        private static Rect Frame(Vector2 size) => new Rect(size * (-0.5f / SafeLockView.PerMetre), size / SafeLockView.PerMetre);

        private static Material Near(LockStudio studio, Material of)
        {
            string path = AssetDatabase.GetAssetPath(of);
            Material near = studio.Near(of, path == Strongbox.OakPath ? NearWood : path == Strongbox.IronPath ? NearIron : 1f);
            if (path == Strongbox.BrassPath) near.SetColor("_BaseColor", Color.white);   // it is darkened only for the candle that burns before it in the house
            return near;
        }
    }
}
