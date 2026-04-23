using UnityEngine;
using UnityEngine.UI;

namespace TechDemo.EletricPanel
{

    public static class GenericExtensions
    {
        public static bool TryGetComponentInParent<T>(this GameObject gameObject, out T component)
        {
            component = default;

            Transform current = gameObject.transform;
            while (current != null)
            {
                if (current.TryGetComponent(out T c))
                {
                    component = c;
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        public static void RebuildRect(this RectTransform rect)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        }

        public static void DestroyAllChildren(this Transform transform)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(transform.GetChild(i).gameObject);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(transform.GetChild(i).gameObject);
                }
            }
        }

        public static string PaintText(this string text, string colorName)
        {
            return $"<color=\"{colorName}\">{text}</color>";
        }

        public static Bounds GetCombinedBounds(this Transform transform)
        {
            Renderer[] renderers = transform.GetComponentsInChildren<Renderer>();

            if (renderers.Length == 0)
                return new Bounds(transform.position, Vector3.zero);

            Bounds combinedBounds = renderers[0].bounds;

            foreach (Renderer renderer in renderers)
            {
                combinedBounds.Encapsulate(renderer.bounds);
            }

            return combinedBounds;
        }

        public static Bounds GetColliderBounds(this Transform transform)
        {
            Collider[] colliders = transform.GetComponentsInChildren<Collider>();

            if (colliders.Length == 0)
                return new Bounds(transform.position, Vector3.zero);

            Bounds combinedBounds = colliders[0].bounds;

            foreach (Collider col in colliders)
            {
                combinedBounds.Encapsulate(col.bounds);
            }

            return combinedBounds;
        }

        public static Bounds GetCombinedWorldBounds(this GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();

            if (renderers.Length == 0)
                return new Bounds(root.transform.position, Vector3.zero);

            bool init = false;
            Bounds bounds = default;

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].GetComponent<CableSpawner>())
                    continue;

                if (!init)
                {
                    bounds = renderers[i].bounds;
                    init = true;
                    continue;
                }

                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        public static void DestroyAllColliders(this GameObject gameObject)
        {
            var colliders3D = gameObject.GetComponentsInChildren<Collider>(true);
            foreach (var col in colliders3D)
            {
                Object.Destroy(col);
            }
        }
    }
}