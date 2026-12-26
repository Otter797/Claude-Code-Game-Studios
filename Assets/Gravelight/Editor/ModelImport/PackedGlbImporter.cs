using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GLTFast;
using GLTFast.Logging;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Gravelight.ModelImport
{
    /// <summary>
    /// Brings a downloaded model (.glb) into the project the way the glTFast package does, and packs its pictures for the graphics
    /// card on the way. The package leaves them as they lie in the file, four bytes a pixel, and has no setting for it: the game was
    /// 5.3 GB of pictures, 704 MB of them for one shield.
    /// </summary>
    /// <remarks>
    /// Every part of a model is given the name the package gives it, so all that refers to one still finds it. It stands in an assembly
    /// of its own, so that a mistake elsewhere in the project's code never keeps the models out.
    /// </remarks>
    [ScriptedImporter(Version, null, new[] { "glb" })]
    public sealed class PackedGlbImporter : ScriptedImporter
    {
        // Raised whenever something below makes another thing of a model, so that all are brought in anew.
        private const int Version = 3;

        /// <summary>How a picture is packed: one byte a pixel, and to the eye the same as the four it had.</summary>
        public const TextureFormat Packing = TextureFormat.BC7;

        // The first two are called as the package's importer calls its own, and mean the same.
        [SerializeField] private ImportSettings importSettings = new ImportSettings
        {
            NodeNameMethod = NameImportMethod.OriginalUnique, GenerateMipMaps = true, AnimationMethod = AnimationMethod.Mecanim,
        };
        [SerializeField] private InstantiationSettings instantiationSettings = new InstantiationSettings();
        [SerializeField, Tooltip("No picture of this model is kept wider or higher than this, pixels.")]
        private int largestPicture = 2048;
        [SerializeField, Tooltip("Which of its shapes are shaded smoothly over their edges. None: all are as they lie in the file.")]
        private Smooth[] smoothed = Array.Empty<Smooth>();

        /// <summary>The shapes of a model whose names begin with <see cref="Part"/> are shaded smoothly over edges that bend by less than <see cref="UpTo"/> degrees.</summary>
        [Serializable]
        public struct Smooth
        {
            public string Part;
            public float UpTo;
        }

        /// <summary>No picture of this model is kept wider or higher than this, pixels.</summary>
        public int LargestPicture => largestPicture;

        /// <inheritdoc />
        public override void OnImportAsset(AssetImportContext ctx)
        {
            var log = new CollectingLogger();
            var model = new GltfImport(null, new UninterruptedDeferAgent(), null, log);
            // They can only be packed while they can be read. That is no setting of the model's, so it goes into a copy.
            ImportSettings settings = JsonUtility.FromJson<ImportSettings>(JsonUtility.ToJson(importSettings));
            settings.TexturesReadable = true;
            byte[] file = File.ReadAllBytes(ctx.assetPath);
            if (Now(() => model.Load(file, new Uri(Path.GetFullPath(ctx.assetPath)), settings))) Keep(ctx, model, log);
            else ctx.LogImportError($"{ctx.assetPath} could not be read as a model.");
            if (log.Count == 0) return;
            foreach (LogItem item in log.Items)
                if (item.Type == LogType.Error || item.Type == LogType.Exception) ctx.LogImportError($"{ctx.assetPath}: {item}");
        }

        // The model's parts in the package's order: two of one name are told apart by a number, and so by which comes first.
        private void Keep(AssetImportContext ctx, GltfImport model, ICodeLogger log)
        {
            var names = new HashSet<string>();
            var kept = new HashSet<UnityEngine.Object>();
            void Add(string name, UnityEngine.Object part)
            {
                if (part == null || !kept.Add(part)) return;
                string own = name;
                for (int i = 0; !names.Add(own); i++) own = $"{name}_{i}";
                ctx.AddObjectToAsset(own, part);
            }

            AnimationClip[] clips = model.GetAnimationClips();
            bool moves = importSettings.AnimationMethod != AnimationMethod.None && (instantiationSettings.Mask & ComponentType.Animation) != 0 && clips != null && clips.Length > 0;
            for (int i = 0; i < model.SceneCount; i++)
            {
                var root = new GameObject(model.GetSceneName(i));
                int scene = i;
                if (!Now(() => model.InstantiateSceneAsync(new GameObjectInstantiator(model, root.transform, log, instantiationSettings), scene)))
                {
                    ctx.LogImportError($"{ctx.assetPath}: its scene {i} could not be set up.");
                    continue;
                }
                // A scene with one thing in it is that thing, unless something in it moves: then the movement's paths begin at the scene.
                bool alone = instantiationSettings.SceneObjectCreation == SceneObjectCreation.WhenMultipleRootNodes && model.GetSourceScene(i).nodes.Length == 1;
                GameObject whole = alone && moves ? root : root.transform.GetChild(0).gameObject;
                Add($"scenes/{model.GetSceneName(i)}", whole);
                if (i == model.DefaultSceneIndex) ctx.SetMainObject(whole);
            }
            for (int i = 0; i < model.TextureCount; i++)
            {
                Texture2D picture = model.GetTexture(i);
                if (picture == null || kept.Contains(picture)) continue;
                Pack(picture, largestPicture);
                Add($"textures/{picture.name}", picture);
            }
            for (int i = 0; i < model.MaterialCount; i++) Look(model.GetMaterial(i));
            Look(model.defaultMaterial);
            void Look(Material look)
            {
                if (look == null) return;
                look.doubleSidedGI = true;
                Add($"materials/{look.name}", look);
            }
            if (model.Meshes != null)
                foreach (Mesh mesh in model.Meshes)
                {
                    if (mesh == null) continue;
                    foreach (Smooth shape in smoothed)
                        if (!kept.Contains(mesh) && mesh.name.StartsWith(shape.Part, StringComparison.Ordinal)) Smoothing.Apply(mesh, shape.UpTo);
                    Add($"meshes/{mesh.name}", mesh);
                }
            if (clips == null) return;
            foreach (AnimationClip clip in clips)
            {
                if (clip == null) continue;
                if (importSettings.AnimationMethod == AnimationMethod.Mecanim)
                {
                    AnimationClipSettings played = AnimationUtility.GetAnimationClipSettings(clip);
                    played.loopTime = true;
                    AnimationUtility.SetAnimationClipSettings(clip, played);
                }
                Add($"animations/{clip.name}", clip);
            }
        }

        /// <summary>Halves <paramref name="picture"/> until it is no larger than <paramref name="largest"/>, then packs it for the graphics card. It has to be readable, and is not afterwards.</summary>
        public static void Pack(Texture2D picture, int largest)
        {
            int halved = 0;
            while (Mathf.Max(picture.width, picture.height) >> halved > largest) halved++;
            if (halved > 0 && picture.mipmapCount > halved)
            {
                // The smaller pictures of it are already there: they are what is seen of it from further off.
                var smaller = new List<byte[]>();
                for (int m = halved; m < picture.mipmapCount; m++) smaller.Add(picture.GetPixelData<byte>(m).ToArray());
                GraphicsFormat format = picture.graphicsFormat;
                picture.Reinitialize(picture.width >> halved, picture.height >> halved, format, true);
                for (int m = 0; m < smaller.Count; m++) picture.SetPixelData(smaller[m], m);
                picture.Apply(false, false);
            }
            // Packed in squares of four by four pixels: one of another size stays as it is.
            if (picture.width % 4 == 0 && picture.height % 4 == 0) EditorUtility.CompressTexture(picture, Packing, TextureCompressionQuality.Normal);
            picture.Apply(false, true);
        }

        // The package's work is written to be waited for, but an importer has to be done when it returns: this does it to its end, step by step.
        private static T Now<T>(Func<Task<T>> work)
        {
            SynchronizationContext before = SynchronizationContext.Current;
            var steps = new Steps();
            SynchronizationContext.SetSynchronizationContext(steps);
            try
            {
                Task<T> task = work();
                while (!task.IsCompleted) steps.DoNext();
                return task.GetAwaiter().GetResult();
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(before);
            }
        }

        private sealed class Steps : SynchronizationContext
        {
            private readonly BlockingCollection<(SendOrPostCallback Do, object With)> _waiting = new BlockingCollection<(SendOrPostCallback, object)>();

            public override void Post(SendOrPostCallback d, object state) => _waiting.Add((d, state));

            public override void Send(SendOrPostCallback d, object state) => throw new NotSupportedException();

            public override SynchronizationContext CreateCopy() => this;

            public void DoNext()
            {
                if (_waiting.TryTake(out (SendOrPostCallback Do, object With) step, 50)) step.Do(step.With);
            }
        }
    }
}
