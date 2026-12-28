using System;
using UnityEngine;
using UnityEngine.Animations;

namespace net.nekobako.BlendShapeModifier.Runtime
{
    [Serializable, BlendShapeExpression(BlendShapeExpressionType.Transfer, "Transfer")]
    internal class BlendShapeTransferExpression : IBlendShapeExpression
    {
        [SerializeField, NotKeyable]
        public SkinnedMeshRenderer Renderer = null;

        [SerializeField, NotKeyable, BlendShapeName(nameof(Renderer))]
        public string Name = string.Empty;

        [SerializeField, NotKeyable]
        public float Weight = 100.0f;

        [SerializeField, NotKeyable, Min(0.0f)]
        public float MaxDistance = 0.05f;

        public IBlendShapeExpression Clone()
        {
            return new BlendShapeTransferExpression
            {
                Renderer = Renderer,
                Name = Name,
                Weight = Weight,
                MaxDistance = MaxDistance,
            };
        }

        public bool Equals(IBlendShapeExpression other)
        {
            return other is BlendShapeTransferExpression expression
                && Renderer == expression.Renderer
                && Name.Equals(expression.Name)
                && Weight.Equals(expression.Weight)
                && MaxDistance.Equals(expression.MaxDistance);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as IBlendShapeExpression);
        }

        public override int GetHashCode()
        {
            var hash = 0;
            hash = HashCode.Combine(hash, Renderer);
            hash = HashCode.Combine(hash, Name);
            hash = HashCode.Combine(hash, Weight);
            hash = HashCode.Combine(hash, MaxDistance);
            return hash;
        }
    }
}
