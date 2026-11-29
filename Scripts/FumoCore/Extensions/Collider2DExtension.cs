using UnityEngine;

namespace rinCore
{
    public static class Collider2DExtension
    {
        public static bool TryBoxcastBottom(this BoxCollider2D collider, float distance, LayerMask layerMask, out RaycastHit2D hit)
        {
            hit = default;
            if (collider == null) return false;

            Vector2 worldCenter = collider.transform.TransformPoint(collider.offset);
            Vector2 worldSize = Vector2.Scale(collider.size, collider.transform.lossyScale);

            Vector2 boxSize = new Vector2(worldSize.x * 0.95f, worldSize.y * 0.1f);

            Vector2 origin = worldCenter + Vector2.down * (worldSize.y * 0.5f - boxSize.y * 0.5f);

            hit = Physics2D.BoxCast(
                origin,
                boxSize,
                collider.transform.eulerAngles.z,
                Vector2.down,
                distance,
                layerMask
            );

            return hit.collider != null;
        }
        /// <summary>
        /// Approximate radius based on a min/max bias with the Square Bounds of the collider.
        /// Circle Collider 2D Returns its correct radius.
        /// </summary>
        /// <param name="collider"></param>
        /// <param name="minmaxBias">0 = full min bias. 0.5 = inbetween. 1 = full max bias.</param>
        /// <returns></returns>
        public static float RadiusIsh(this Collider2D collider, float minmaxBias = 0.5f)
        {
            if (collider == null)
            {
                return 0.25f;
            }

            if (collider is CircleCollider2D c)
            {
                return c.radius;
            }

            Vector3 ext = collider.bounds.extents;
            float minRadius = Mathf.Min(ext.x, ext.y);
            float maxRadius = Mathf.Max(ext.x, ext.y);

            return Mathf.Lerp(minRadius, maxRadius, Mathf.Clamp01(minmaxBias));
        }
    }
}
