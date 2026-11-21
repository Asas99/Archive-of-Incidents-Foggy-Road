using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(VenetianBlind))]
internal sealed class VenetianBlindEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var blind = (VenetianBlind)target;
        var slatReference = serializedObject.FindProperty("slats");
        Object originalSlats = slatReference.objectReferenceValue;
        var previous = blind.StartingLayout;
        bool settingsChanged = DrawDefaultInspector();
        if (Application.isPlaying) return;

        var slats = slatReference.objectReferenceValue as Transform;
        if (slats == null || slats.childCount == 0) return;
        if (slats != originalSlats) previous = blind.StartingLayout;

        EditorGUILayout.Space();
        int count = Mathf.Clamp(EditorGUILayout.DelayedIntField("Çıta sayısı", slats.childCount), 1, 64);
        if (count != slats.childCount)
        {
            if (count < slats.childCount && !EditorUtility.DisplayDialog(
                "Çıta sayısını azalt", "Fazla çıtalar sondan kaldırılacak. Ctrl+Z ile geri alabilirsin.", "Azalt", "Vazgeç"))
                return;
            ResizeSlats(slats, count, previous);
            settingsChanged = true;
        }

        var next = blind.StartingLayout;
        if (settingsChanged && !previous.Equals(next))
        {
            var movingParts = slats.Cast<Transform>().ToList();
            movingParts.Add(serializedObject.FindProperty("liftCords").objectReferenceValue as Transform);
            movingParts.Add(serializedObject.FindProperty("bottomRail").objectReferenceValue as Transform);
            Undo.RecordObjects(movingParts.Where(part => part != null).ToArray(), "Jaluzi yerleşimi");
            blind.ApplyLayoutChange(previous, next);
        }
    }

    private static void ResizeSlats(Transform slats, int count, VenetianBlind.Layout previous)
    {
        while (slats.childCount > count)
            Undo.DestroyObjectImmediate(slats.GetChild(slats.childCount - 1).gameObject);

        while (slats.childCount < count)
        {
            int index = slats.childCount;
            Transform first = slats.GetChild(0);
            GameObject copy = Instantiate(first.gameObject, slats);
            copy.name = $"Çıta {index + 1:00}";
            previous.PlaceNewSlat(first, copy.transform, index);
            Undo.RegisterCreatedObjectUndo(copy, "Jaluzi çıtası ekle");
        }
    }
}
