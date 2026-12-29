using System.Collections.Generic;
using UnityEngine;

namespace Curlaway.UI
{
    // On a screen wider than a phone (an unfolded foldable, a tablet), keeps a menu in a centred 9:16 column.
    // It narrows the anchors of the direct children; full-width ones (decoration) and ones pinned to a point
    // (the back button) stay where they are.
    [RequireComponent(typeof(RectTransform))]
    public sealed class WideScreenColumn : MonoBehaviour
    {
        const float MaxAspect = 9f / 16f;

        // Each child's anchors as built, so unfolding and folding again never narrows twice.
        readonly Dictionary<RectTransform, Vector2> built = new Dictionary<RectTransform, Vector2>();
        Vector2 appliedSize;
        int appliedChildren;

        void OnEnable() => Apply();

        void LateUpdate()
        {
            if (((RectTransform)transform).rect.size != appliedSize || transform.childCount != appliedChildren) Apply();
        }

        public void Apply()
        {
            appliedSize = ((RectTransform)transform).rect.size;
            appliedChildren = transform.childCount;
            if (appliedSize.x <= 0f || appliedSize.y <= 0f) return;

            float scale = Mathf.Min(1f, appliedSize.y * MaxAspect / appliedSize.x);
            foreach (Transform childTransform in transform)
            {
                var child = (RectTransform)childTransform;
                if (!built.TryGetValue(child, out Vector2 x))
                {
                    x = new Vector2(child.anchorMin.x, child.anchorMax.x);
                    built.Add(child, x);
                }
                if (x.x == x.y || (x.x <= 0f && x.y >= 1f)) continue;
                child.anchorMin = new Vector2(0.5f + (x.x - 0.5f) * scale, child.anchorMin.y);
                child.anchorMax = new Vector2(0.5f + (x.y - 0.5f) * scale, child.anchorMax.y);
            }
        }
    }
}
