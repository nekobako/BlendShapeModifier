using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace net.nekobako.BlendShapeModifier.Editor
{
    // K-d tree for looking up nearby points. Lookups are thread-safe.
    internal class PointTree
    {
        private readonly Vector3[] m_Points = null;
        private readonly int[] m_Indices = null;
        private readonly byte[] m_Axes = null;

        public PointTree(Vector3[] points)
        {
            m_Points = points;
            m_Indices = Enumerable.Range(0, points.Length).ToArray();
            m_Axes = new byte[points.Length];
            Build(0, points.Length, new float[points.Length]);
        }

        // Returns float.PositiveInfinity if there are no points within the max distance
        public float FindNearestDistance(Vector3 position, float maxDistance)
        {
            var sqrDistance = maxDistance * maxDistance;
            return FindNearest(position, 0, m_Indices.Length, ref sqrDistance) ? Mathf.Sqrt(sqrDistance) : float.PositiveInfinity;
        }

        public void FindInRadius(Vector3 position, float radius, List<int> results)
        {
            FindInRadius(position, 0, m_Indices.Length, radius, results);
        }

        private void Build(int start, int end, float[] keys)
        {
            if (end - start <= 1)
            {
                return;
            }

            var min = m_Points[m_Indices[start]];
            var max = min;
            for (var i = start + 1; i < end; i++)
            {
                min = Vector3.Min(min, m_Points[m_Indices[i]]);
                max = Vector3.Max(max, m_Points[m_Indices[i]]);
            }

            var size = max - min;
            var axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            for (var i = start; i < end; i++)
            {
                keys[i] = m_Points[m_Indices[i]][axis];
            }
            Array.Sort(keys, m_Indices, start, end - start);

            var middle = (start + end) / 2;
            m_Axes[middle] = (byte)axis;
            Build(start, middle, keys);
            Build(middle + 1, end, keys);
        }

        private bool FindNearest(Vector3 position, int start, int end, ref float sqrDistance)
        {
            if (start >= end)
            {
                return false;
            }

            var middle = (start + end) / 2;
            var offset = position - m_Points[m_Indices[middle]];
            var found = offset.sqrMagnitude <= sqrDistance;
            if (found)
            {
                sqrDistance = offset.sqrMagnitude;
            }

            var side = offset[m_Axes[middle]];
            found |= side < 0.0f ? FindNearest(position, start, middle, ref sqrDistance) : FindNearest(position, middle + 1, end, ref sqrDistance);
            if (side * side <= sqrDistance)
            {
                found |= side < 0.0f ? FindNearest(position, middle + 1, end, ref sqrDistance) : FindNearest(position, start, middle, ref sqrDistance);
            }
            return found;
        }

        private void FindInRadius(Vector3 position, int start, int end, float radius, List<int> results)
        {
            if (start >= end)
            {
                return;
            }

            var middle = (start + end) / 2;
            var offset = position - m_Points[m_Indices[middle]];
            if (offset.sqrMagnitude <= radius * radius)
            {
                results.Add(m_Indices[middle]);
            }

            var side = offset[m_Axes[middle]];
            if (side <= radius)
            {
                FindInRadius(position, start, middle, radius, results);
            }
            if (side >= -radius)
            {
                FindInRadius(position, middle + 1, end, radius, results);
            }
        }
    }
}
