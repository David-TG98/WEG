using System;
using System.Reflection;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

// The attribute definition
[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public class OnValueChangeAttribute : PropertyAttribute
{
    public readonly string CallbackName;

    public OnValueChangeAttribute(string callbackName)
    {
        CallbackName = callbackName;
    }
}


#if UNITY_EDITOR
// Custom property drawer for fields with the OnValueChange attribute
[CustomPropertyDrawer(typeof(OnValueChangeAttribute))]
public class OnValueChangeDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginChangeCheck();

        // Draw the property field as usual
        EditorGUI.PropertyField(position, property, label);

        // Check if the value was changed
        if (EditorGUI.EndChangeCheck())
        {
            // Get the OnValueChange attribute
            OnValueChangeAttribute onValueChange = attribute as OnValueChangeAttribute;

            // Get the target object that contains this property
            object targetObject = property.serializedObject.targetObject;

            // Find the callback method by name
            MethodInfo callbackMethod = targetObject.GetType().GetMethod(
                onValueChange.CallbackName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            if (callbackMethod != null)
            {
                // Apply the property modification so the new value is set
                property.serializedObject.ApplyModifiedProperties();

                // Invoke the callback method
                // Check parameter count and pass appropriate values
                ParameterInfo[] parameters = callbackMethod.GetParameters();

                if (parameters.Length == 0)
                {
                    // No parameters, just call the method
                    callbackMethod.Invoke(targetObject, null);
                }
                else if (parameters.Length == 1)
                {
                    // One parameter, pass the property value
                    // Get the actual value from the property
                    object value = GetPropertyValue(property);
                    callbackMethod.Invoke(targetObject, new[] { value });
                }
                else if (parameters.Length == 2)
                {
                    // Two parameters, pass property name and value
                    object value = GetPropertyValue(property);
                    callbackMethod.Invoke(targetObject, new[] { property.name, value });
                }
            }
            else
            {
                Debug.LogWarning($"Callback method '{onValueChange.CallbackName}' not found in {targetObject.GetType().Name}");
            }
        }
    }

    // Helper method to extract the actual value from a SerializedProperty
    private object GetPropertyValue(SerializedProperty property)
    {
        switch (property.propertyType)
        {
            case SerializedPropertyType.Integer:
                return property.intValue;
            case SerializedPropertyType.Boolean:
                return property.boolValue;
            case SerializedPropertyType.Float:
                return property.floatValue;
            case SerializedPropertyType.String:
                return property.stringValue;
            case SerializedPropertyType.Color:
                return property.colorValue;
            case SerializedPropertyType.ObjectReference:
                return property.objectReferenceValue;
            case SerializedPropertyType.Vector2:
                return property.vector2Value;
            case SerializedPropertyType.Vector3:
                return property.vector3Value;
            case SerializedPropertyType.Vector4:
                return property.vector4Value;
            case SerializedPropertyType.Rect:
                return property.rectValue;
            case SerializedPropertyType.Quaternion:
                return property.quaternionValue;
            default:
                return null;
        }
    }
}
#endif