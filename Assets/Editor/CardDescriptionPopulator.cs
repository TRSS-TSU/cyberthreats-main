#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class CardDescriptionPopulator
{
    [MenuItem("Tools/Populate Card Descriptions")]
    public static void PopulateDescriptions()
    {
        string[] guids = AssetDatabase.FindAssets("t:CardBase");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            CardBase card = AssetDatabase.LoadAssetAtPath<CardBase>(path);

            if (CardDescriptionsLibrary.Descriptions.TryGetValue(card.cardName, out string desc))
            {
                Undo.RecordObject(card, "Update Card Description");
                card.description = desc;
                EditorUtility.SetDirty(card);
                Debug.Log($"✅ Updated: {card.cardName}");
            }
            else
            {
                Debug.LogWarning($"⚠️ No description found for: {card.cardName}");
            }
        }

        AssetDatabase.SaveAssets();
    }
}
#endif