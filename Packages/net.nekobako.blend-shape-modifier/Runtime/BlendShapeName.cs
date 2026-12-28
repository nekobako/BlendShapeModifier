using System;
using UnityEngine;

namespace net.nekobako.BlendShapeModifier.Runtime
{
    [AttributeUsage(AttributeTargets.Field)]
    internal class BlendShapeNameAttribute : PropertyAttribute
    {
        // Name of the sibling field that has the renderer, or empty to use the target renderer of the modifier
        public readonly string RendererFieldName = string.Empty;

        public BlendShapeNameAttribute(string rendererFieldName = "")
        {
            RendererFieldName = rendererFieldName;
        }
    }
}
