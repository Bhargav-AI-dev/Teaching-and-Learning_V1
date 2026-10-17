using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>Explicit Inspector wiring through SerializedObject (fails loudly if a field name is wrong).</summary>
    public static class VelocityWiring
    {
        static SerializedProperty Find(SerializedObject so, Object target, string field)
        {
            var p = so.FindProperty(field);
            if (p == null) throw new InvalidOperationException("[Velocity] " + target.GetType().Name + " has no serialized field '" + field + "'");
            return p;
        }

        public static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            Find(so, target, field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetFloat(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            Find(so, target, field).floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            var p = Find(so, target, field);
            if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = value; else p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetBool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            Find(so, target, field).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetString(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            Find(so, target, field).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetColor(Object target, string field, Color value)
        {
            var so = new SerializedObject(target);
            Find(so, target, field).colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetVector3(Object target, string field, Vector3 value)
        {
            var so = new SerializedObject(target);
            Find(so, target, field).vector3Value = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var p = Find(so, target, field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetLayerMask(Object target, string field, int mask)
        {
            var so = new SerializedObject(target);
            Find(so, target, field).intValue = mask;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArraySize(Object target, string field, int size)
        {
            var so = new SerializedObject(target);
            Find(so, target, field).arraySize = size;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}