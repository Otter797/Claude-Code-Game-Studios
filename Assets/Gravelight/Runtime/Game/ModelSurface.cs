using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// The true surfaces of a placed model, for rays to meet: colliders in its own shapes that last until this is disposed.
    /// For building maps, which happens in the editor, where every model's shape can be read.
    /// <example><code>
    /// using (var wood = new ModelSurface(chest))
    ///     if (wood.Meets(inFront, -chest.transform.forward, 1f, out RaycastHit hit)) cord.position = hit.point;
    /// </code></example>
    /// </summary>
    public sealed class ModelSurface : IDisposable
    {
        private readonly List<MeshCollider> _parts = new List<MeshCollider>();

        /// <summary>Takes the surfaces of all that shows of <paramref name="model"/>; parts that are switched off have none.</summary>
        public ModelSurface(GameObject model)
        {
            foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>())
            {
                if (part.sharedMesh == null || !part.TryGetComponent(out Renderer shown) || !shown.enabled) continue;
                var surface = part.gameObject.AddComponent<MeshCollider>();
                surface.sharedMesh = part.sharedMesh;
                _parts.Add(surface);
            }
            Physics.SyncTransforms();
        }

        /// <summary>True when a ray meets the model within <paramref name="reach"/> metres; <paramref name="hit"/> is then the first place it does.</summary>
        public bool Meets(Vector3 from, Vector3 along, float reach, out RaycastHit hit)
        {
            hit = default;
            bool any = false;
            var ray = new Ray(from, along);
            foreach (MeshCollider part in _parts)
            {
                if (!part.Raycast(ray, out RaycastHit found, reach) || (any && found.distance >= hit.distance)) continue;
                hit = found;
                any = true;
            }
            return any;
        }

        /// <summary>Takes the colliders away again.</summary>
        public void Dispose()
        {
            foreach (MeshCollider part in _parts)
                if (part != null) UnityEngine.Object.DestroyImmediate(part);
            _parts.Clear();
        }
    }
}
