using System.Collections.Generic;
using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// A breadcrumb polyline of the exact path Rudolph has travelled (including jump arcs).
    /// Santa moves along it by distance, so he can only go where Rudolph has gone: he never takes
    /// shortcuts, never teleports ahead and cannot get stuck on geometry.
    /// </summary>
    public class PursuitTrail
    {
        private readonly List<Vector3> points = new List<Vector3>(2048);
        private readonly List<float> cumulative = new List<float>(2048);

        public int Count => points.Count;
        public float Length => cumulative.Count > 0 ? cumulative[cumulative.Count - 1] : 0f;
        public Vector3 LastPoint => points.Count > 0 ? points[points.Count - 1] : Vector3.zero;

        public void Clear()
        {
            points.Clear();
            cumulative.Clear();
        }

        public void Add(Vector3 point)
        {
            if (points.Count == 0)
            {
                cumulative.Add(0f);
            }
            else
            {
                cumulative.Add(Length + Vector3.Distance(LastPoint, point));
            }
            points.Add(point);
        }

        /// <summary>Returns the position at <paramref name="distance"/> along the trail.</summary>
        public Vector3 Sample(float distance, out Vector3 tangent)
        {
            tangent = Vector3.forward;
            int count = points.Count;
            if (count == 0) return Vector3.zero;
            if (count == 1 || distance <= 0f)
            {
                if (count > 1) tangent = (points[1] - points[0]).normalized;
                return points[0];
            }
            if (distance >= Length)
            {
                tangent = (points[count - 1] - points[count - 2]).normalized;
                return points[count - 1];
            }

            // Binary search for the segment containing the distance.
            int low = 0, high = count - 1;
            while (high - low > 1)
            {
                int mid = (low + high) >> 1;
                if (cumulative[mid] <= distance) low = mid;
                else high = mid;
            }
            float segmentLength = cumulative[high] - cumulative[low];
            float t = segmentLength > 0.0001f ? (distance - cumulative[low]) / segmentLength : 0f;
            Vector3 a = points[low];
            Vector3 b = points[high];
            if (segmentLength > 0.0001f) tangent = (b - a) / segmentLength;
            return Vector3.LerpUnclamped(a, b, t);
        }

        /// <summary>
        /// Drops points that lie well behind <paramref name="distance"/> to keep the list small.
        /// Returns the amount of distance removed from the front (callers subtract it from their own offsets).
        /// </summary>
        public float TrimBefore(float distance, int keepBehind = 8)
        {
            if (points.Count < 1024) return 0f;
            int index = 0;
            while (index < points.Count - 2 && cumulative[index + 1] < distance) index++;
            int removeCount = index - keepBehind;
            if (removeCount <= 0) return 0f;

            float removed = cumulative[removeCount];
            points.RemoveRange(0, removeCount);
            cumulative.RemoveRange(0, removeCount);
            for (int i = 0; i < cumulative.Count; i++) cumulative[i] -= removed;
            return removed;
        }
    }
}
