using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using nadena.dev.ndmf.preview;
using Object = UnityEngine.Object;

namespace net.nekobako.BlendShapeModifier.Editor
{
    using Runtime;

    internal class BlendShapeTransferExpressionProcessor : BlendShapeExpressionProcessor<BlendShapeTransferExpression>
    {
        // Minimum radius of the source surface referenced by each vertex, relative to the max distance
        private const float k_MinRadiusRate = 0.05f;
        // Source vertices with an influence less than this are ignored
        private const float k_MinInfluence = 0.01f;

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            Register(expression => new BlendShapeTransferExpressionProcessor(expression));
        }

        private BlendShapeTransferExpressionProcessor(BlendShapeTransferExpression expression) : base(expression)
        {
        }

        public override void Prepare(BlendShapeModifierProcessor.Context context)
        {
            if (!Expression.Renderer)
            {
                return;
            }

            context.ComputeContext.Observe(Expression.Renderer, x => x.sharedMesh);
            context.ComputeContext.Observe(Expression.Renderer, GetBlendShapeWeights, Enumerable.SequenceEqual);
            context.ComputeContext.ObserveTransformPosition(Expression.Renderer.transform);
        }

        public override void Process(BlendShapeModifierProcessor.Context context, Span<BlendShapeModifierProcessor.BlendShapeDelta> results)
        {
            var sourceMesh = Expression.Renderer ? Expression.Renderer.sharedMesh : null;
            var shapeIndex = sourceMesh ? sourceMesh.GetBlendShapeIndex(Expression.Name) : -1;
            if (shapeIndex < 0 || Expression.MaxDistance <= 0.0f)
            {
                return;
            }

            var source = new Source(Expression.Renderer, shapeIndex);
            var target = new Target(context.OriginalRenderer, context.VertexPositions);

            // Interpolate and extrapolate the frames in the same way as the sample expression
            var (prevFrame, nextFrame) = FindFrames(sourceMesh, shapeIndex, Expression.Weight);
            var prevWeight = prevFrame < 0 ? 0.0f : sourceMesh.GetBlendShapeFrameWeight(shapeIndex, prevFrame);
            var nextWeight = sourceMesh.GetBlendShapeFrameWeight(shapeIndex, nextFrame);
            if (prevWeight == nextWeight)
            {
                return;
            }

            var prevDeltas = prevFrame < 0 ? new BlendShapeModifierProcessor.BlendShapeDelta[results.Length] : Transfer(source, target, prevFrame);
            var nextDeltas = Transfer(source, target, nextFrame);
            var t = (Expression.Weight - prevWeight) / (nextWeight - prevWeight);
            for (var i = 0; i < results.Length; i++)
            {
                ref var result = ref results[i];
                result.Position = Vector3.LerpUnclamped(prevDeltas[i].Position, nextDeltas[i].Position, t);
                result.Normal = Vector3.LerpUnclamped(prevDeltas[i].Normal, nextDeltas[i].Normal, t);
                result.Tangent = Vector3.LerpUnclamped(prevDeltas[i].Tangent, nextDeltas[i].Tangent, t);
            }
        }

        public override void Dispose()
        {
        }

        private BlendShapeModifierProcessor.BlendShapeDelta[] Transfer(Source source, Target target, int frame)
        {
            var maxDistance = Expression.MaxDistance;
            var minRadius = maxDistance * k_MinRadiusRate;
            var (deltas, normals) = source.CalcFrame(frame);
            var results = new BlendShapeModifierProcessor.BlendShapeDelta[target.Positions.Length];

            Parallel.For(0, results.Length, () => new List<int>(), (i, _, indices) =>
            {
                var position = target.Positions[i];
                var distance = source.Tree.FindNearestDistance(position, maxDistance);
                if (distance >= maxDistance)
                {
                    return indices;
                }

                // Reference a wider area as the vertex gets further from the source surface,
                // so that loose clothes deform smoothly without following every detail of the source
                var radius = Mathf.Max(distance, minRadius);
                indices.Clear();
                source.Tree.FindInRadius(position, Mathf.Sqrt(distance * distance - 2.0f * radius * radius * Mathf.Log(k_MinInfluence)), indices);

                var total = 0.0f;
                var origin = Vector3.zero;
                var delta = Vector3.zero;
                var currentNormal = Vector3.zero;
                var baseNormal = Vector3.zero;
                var frameNormal = Vector3.zero;
                foreach (var index in indices)
                {
                    var influence = Mathf.Exp((distance * distance - (source.Positions[index] - position).sqrMagnitude) / (2.0f * radius * radius));
                    total += influence;
                    origin += source.Positions[index] * influence;
                    delta += deltas[index] * influence;
                    currentNormal += source.CurrentNormals[index] * influence;
                    baseNormal += source.BaseNormals[index] * influence;
                    frameNormal += normals[index] * influence;
                }
                if (total <= 0.0f)
                {
                    return indices;
                }

                // Rotate the vertex around the source surface as it tilts, to keep the gap between them
                var offset = position - origin / total;
                var baseRotation = Quaternion.FromToRotation(currentNormal, baseNormal);
                var frameRotation = Quaternion.FromToRotation(currentNormal, frameNormal);
                var strength = Mathf.SmoothStep(1.0f, 0.0f, distance / maxDistance * 2.0f - 1.0f);
                var worldToMesh = target.MeshToWorld[i].inverse;
                results[i] = new()
                {
                    Position = worldToMesh.MultiplyVector(delta / total + Rotate(offset)) * strength,
                    Normal = worldToMesh.MultiplyVector(Rotate(target.MeshToWorld[i].MultiplyVector(target.Normals[i]))) * strength,
                    Tangent = worldToMesh.MultiplyVector(Rotate(target.MeshToWorld[i].MultiplyVector(target.Tangents[i]))) * strength,
                };
                return indices;

                Vector3 Rotate(Vector3 vector)
                {
                    return frameRotation * vector - baseRotation * vector;
                }
            }, _ => { });

            return results;
        }

        private static (int prev, int next) FindFrames(Mesh mesh, int shapeIndex, float weight)
        {
            var count = mesh.GetBlendShapeFrameCount(shapeIndex);
            var minWeight = mesh.GetBlendShapeFrameWeight(shapeIndex, 0);
            if (weight <= minWeight)
            {
                return count == 1 || minWeight > 0.0f ? (-1, 0) : (0, 1);
            }

            var maxWeight = mesh.GetBlendShapeFrameWeight(shapeIndex, count - 1);
            if (weight >= maxWeight)
            {
                return count == 1 || maxWeight < 0.0f ? (-1, count - 1) : (count - 2, count - 1);
            }

            var next = Enumerable.Range(1, count - 1).First(x => weight <= mesh.GetBlendShapeFrameWeight(shapeIndex, x));
            return (next - 1, next);
        }

        private static float[] GetBlendShapeWeights(SkinnedMeshRenderer renderer)
        {
            return Enumerable.Range(0, renderer.sharedMesh ? renderer.sharedMesh.blendShapeCount : 0)
                .Select(renderer.GetBlendShapeWeight)
                .ToArray();
        }

        private static Matrix4x4[] CalcMeshToWorld(SkinnedMeshRenderer renderer, Mesh mesh)
        {
            var bones = renderer.bones;
            var bindposes = mesh.bindposes;
            var root = (bindposes.Length == 0 && renderer.rootBone ? renderer.rootBone : renderer.transform).localToWorldMatrix;
            var boneToWorld = bindposes
                .Select((x, i) => i < bones.Length && bones[i] ? bones[i].localToWorldMatrix * x : root)
                .ToArray();

            var matrices = new Matrix4x4[mesh.vertexCount];
            var boneWeightCounts = mesh.GetBonesPerVertex();
            var boneWeights = mesh.GetAllBoneWeights();
            var boneWeightIndex = 0;
            for (var i = 0; i < matrices.Length; i++)
            {
                var boneWeightCount = i < boneWeightCounts.Length ? boneWeightCounts[i] : 0;
                if (boneWeightCount == 0 || boneToWorld.Length == 0)
                {
                    matrices[i] = root;
                }
                for (var j = 0; j < boneWeightCount && boneToWorld.Length > 0; j++)
                {
                    var boneWeight = boneWeights[boneWeightIndex + j];
                    for (var k = 0; k < 16; k++)
                    {
                        matrices[i][k] += boneToWorld[boneWeight.boneIndex][k] * boneWeight.weight;
                    }
                }
                boneWeightIndex += boneWeightCount;
            }
            return matrices;
        }

        private class Target
        {
            public readonly Vector3[] Positions = null;
            public readonly Vector3[] Normals = null;
            public readonly Vector3[] Tangents = null;
            public readonly Matrix4x4[] MeshToWorld = null;

            public Target(SkinnedMeshRenderer renderer, IEnumerable<Vector3> positions)
            {
                var mesh = renderer.sharedMesh;
                var localToWorld = renderer.transform.localToWorldMatrix;
                Positions = positions.Select(localToWorld.MultiplyPoint3x4).ToArray();
                Normals = mesh.normals;
                Array.Resize(ref Normals, Positions.Length);
                Tangents = mesh.tangents.Select(x => (Vector3)x).ToArray();
                Array.Resize(ref Tangents, Positions.Length);
                MeshToWorld = CalcMeshToWorld(renderer, mesh);
            }
        }

        private class Source
        {
            // Positions and normals of the current appearance, which the target is assumed to fit
            public readonly Vector3[] Positions = null;
            public readonly Vector3[] CurrentNormals = null;
            public readonly PointTree Tree = null;
            // Normals when the blend shape is not applied
            public readonly Vector3[] BaseNormals = null;

            private readonly Mesh m_Mesh = null;
            private readonly int m_ShapeIndex = 0;
            private readonly Vector3[] m_BasePositions = null;
            private readonly Matrix4x4[] m_MeshToWorld = null;
            private readonly int[] m_Indices = null;
            private readonly int[] m_WeldedIndices = null;

            public Source(SkinnedMeshRenderer renderer, int shapeIndex)
            {
                m_Mesh = renderer.sharedMesh;
                m_ShapeIndex = shapeIndex;
                m_MeshToWorld = CalcMeshToWorld(renderer, m_Mesh);
                m_Indices = Enumerable.Range(0, m_Mesh.subMeshCount)
                    .Where(x => m_Mesh.GetTopology(x) == MeshTopology.Triangles)
                    .SelectMany(x => m_Mesh.GetIndices(x))
                    .ToArray();

                // Weld vertices split by UV seams or hard edges
                var firstIndices = new Dictionary<Vector3, int>();
                m_WeldedIndices = m_Mesh.vertices
                    .Select((x, i) => firstIndices.TryAdd(x, i) ? i : firstIndices[x])
                    .ToArray();

                var baked = new Mesh();
                renderer.BakeMesh(baked, true);
                Positions = baked.vertices
                    .Select(renderer.transform.localToWorldMatrix.MultiplyPoint3x4)
                    .ToArray();
                Object.DestroyImmediate(baked);

                m_BasePositions = Positions.ToArray();
                var weight = renderer.GetBlendShapeWeight(shapeIndex);
                if (weight != 0.0f)
                {
                    var (prevFrame, nextFrame) = FindFrames(m_Mesh, shapeIndex, weight);
                    var prevWeight = prevFrame < 0 ? 0.0f : m_Mesh.GetBlendShapeFrameWeight(shapeIndex, prevFrame);
                    var nextWeight = m_Mesh.GetBlendShapeFrameWeight(shapeIndex, nextFrame);
                    var prevDeltas = prevFrame < 0 ? new Vector3[Positions.Length] : CalcDeltas(prevFrame);
                    var nextDeltas = CalcDeltas(nextFrame);
                    var t = prevWeight == nextWeight ? 0.0f : (weight - prevWeight) / (nextWeight - prevWeight);
                    for (var i = 0; i < m_BasePositions.Length; i++)
                    {
                        m_BasePositions[i] -= Vector3.LerpUnclamped(prevDeltas[i], nextDeltas[i], t);
                    }
                }

                CurrentNormals = CalcNormals(Positions);
                BaseNormals = CalcNormals(m_BasePositions);
                Tree = new(Positions);
            }

            public (Vector3[] deltas, Vector3[] normals) CalcFrame(int frame)
            {
                var deltas = CalcDeltas(frame);
                var normals = CalcNormals(m_BasePositions.Zip(deltas, (x, y) => x + y).ToArray());
                return (deltas, normals);
            }

            private Vector3[] CalcDeltas(int frame)
            {
                var deltas = new Vector3[m_Mesh.vertexCount];
                m_Mesh.GetBlendShapeFrameVertices(m_ShapeIndex, frame, deltas, null, null);
                for (var i = 0; i < deltas.Length; i++)
                {
                    deltas[i] = m_MeshToWorld[i].MultiplyVector(deltas[i]);
                }
                return deltas;
            }

            // Many blend shapes have no normal deltas, so calculate normals from the deformed surface
            private Vector3[] CalcNormals(Vector3[] positions)
            {
                var normals = new Vector3[positions.Length];
                for (var i = 0; i < m_Indices.Length; i += 3)
                {
                    var (a, b, c) = (m_Indices[i], m_Indices[i + 1], m_Indices[i + 2]);
                    var normal = Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]);
                    normals[m_WeldedIndices[a]] += normal;
                    normals[m_WeldedIndices[b]] += normal;
                    normals[m_WeldedIndices[c]] += normal;
                }
                return m_WeldedIndices
                    .Select(x => normals[x].normalized)
                    .ToArray();
            }
        }
    }
}
