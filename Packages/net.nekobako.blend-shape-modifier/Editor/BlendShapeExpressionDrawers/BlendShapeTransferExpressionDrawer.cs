using UnityEditor;
using UnityEngine;

namespace net.nekobako.BlendShapeModifier.Editor
{
    using Runtime;

    internal class BlendShapeTransferExpressionDrawer : BlendShapeExpressionDrawer<BlendShapeTransferExpression>
    {
        private readonly SerializedProperty m_RendererProperty = null;
        private readonly SerializedProperty m_NameProperty = null;
        private readonly SerializedProperty m_WeightProperty = null;
        private readonly SerializedProperty m_MaxDistanceProperty = null;

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            Register(x => new BlendShapeTransferExpressionDrawer(x));
        }

        private BlendShapeTransferExpressionDrawer(SerializedProperty property) : base(property)
        {
            m_RendererProperty = property.FindPropertyRelative(nameof(BlendShapeTransferExpression.Renderer));
            m_NameProperty = property.FindPropertyRelative(nameof(BlendShapeTransferExpression.Name));
            m_WeightProperty = property.FindPropertyRelative(nameof(BlendShapeTransferExpression.Weight));
            m_MaxDistanceProperty = property.FindPropertyRelative(nameof(BlendShapeTransferExpression.MaxDistance));
        }

        protected override void OnDrawInspectorGUI(Rect rect)
        {
            rect = GUIUtils.Line(rect, EditorGUI.GetPropertyHeight(m_RendererProperty, GUIUtils.TrText("transfer-expression-renderer"), true), true);
            EditorGUI.PropertyField(rect, m_RendererProperty, GUIUtils.TrText("transfer-expression-renderer"), true);

            rect = GUIUtils.Line(rect, EditorGUI.GetPropertyHeight(m_NameProperty, GUIUtils.TrText("transfer-expression-name"), true));
            EditorGUI.PropertyField(rect, m_NameProperty, GUIUtils.TrText("transfer-expression-name"), true);

            rect = GUIUtils.Line(rect, EditorGUI.GetPropertyHeight(m_WeightProperty, GUIUtils.TrText("transfer-expression-weight"), true));
            var propertyContent = EditorGUI.BeginProperty(rect, GUIUtils.TrText("transfer-expression-weight"), m_WeightProperty);

            // Prevent input in DelayedFloatField from being applied to the wrong property when selecting an element in a ReorderableList
            GUIUtility.GetControlID(m_WeightProperty.propertyPath.GetHashCode(), FocusType.Passive);

            var propertyRect = EditorGUI.PrefixLabel(rect, propertyContent);
            EditorGUI.DelayedFloatField(propertyRect, m_WeightProperty, GUIContent.none);

            EditorGUI.EndProperty();

            rect = GUIUtils.Line(rect, EditorGUI.GetPropertyHeight(m_MaxDistanceProperty, GUIUtils.TrText("transfer-expression-max-distance"), true));
            EditorGUI.PropertyField(rect, m_MaxDistanceProperty, GUIUtils.TrText("transfer-expression-max-distance"), true);
        }

        protected override float OnCalcInspectorHeight()
        {
            var rect = GUIUtils.Line(default, EditorGUI.GetPropertyHeight(m_RendererProperty, GUIUtils.TrText("transfer-expression-renderer"), true), true);

            rect = GUIUtils.Line(rect, EditorGUI.GetPropertyHeight(m_NameProperty, GUIUtils.TrText("transfer-expression-name"), true));

            rect = GUIUtils.Line(rect, EditorGUI.GetPropertyHeight(m_WeightProperty, GUIUtils.TrText("transfer-expression-weight"), true));

            rect = GUIUtils.Line(rect, EditorGUI.GetPropertyHeight(m_MaxDistanceProperty, GUIUtils.TrText("transfer-expression-max-distance"), true));

            return rect.yMax;
        }

        protected override void OnDrawSceneGUI()
        {
        }

        protected override void OnDispose()
        {
        }
    }
}
