using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[CustomEditor(typeof(inventoryUI))]
public class InventoryUIEditor : Editor
{
    public override void OnInspectorGUI()
    {
        if (DrawDefaultInspector())
            ((inventoryUI)target).ApplySkin(SetSprite);
    }

    static void SetSprite(Image image, Sprite sprite)
    {
        if (image.sprite == sprite) return;
        using (var targetImage = new SerializedObject(image))
        {
            targetImage.FindProperty("m_Sprite").objectReferenceValue = sprite;
            targetImage.ApplyModifiedProperties();
        }
    }
}
