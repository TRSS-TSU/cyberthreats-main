using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections.Generic;

public class HierarchyExporter : EditorWindow
{
    [MenuItem("Tools/Export Hierarchy")]
    public static void ExportHierarchy()
    {
        var export = new FullHierarchyExport();

        // Step 1: Export all open scenes
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
        {
            var scene = EditorSceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;

            var sceneHierarchy = new SceneHierarchy { sceneName = scene.name };

            foreach (var root in scene.GetRootGameObjects())
            {
                var rootData = ProcessGameObject(root);
                sceneHierarchy.rootObjects.Add(rootData);
            }

            export.scenes.Add(sceneHierarchy);
        }

        // Step 2: Export prefabs from multiple folders
        string[] prefabFolders = new[]
 {
    "Assets/Cards/Prefabs",
    "Assets/Devices/Prefabs",
    "Assets/Player/Prefabs",
    "Assets/GamePlay/Prefabs"
};

        foreach (string folder in prefabFolders)
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });

            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

                if (prefab != null)
                {
                    var prefabHierarchy = new PrefabHierarchy
                    {
                        prefabName = prefab.name,
                        isPrefab = true,
                        rootObject = ProcessGameObject(prefab)
                    };

                    export.prefabs.Add(prefabHierarchy);
                }
            }
        }


        // Step 3: Write to file
        string json = JsonUtility.ToJson(export, true);
        string outputPath = Path.Combine(Application.dataPath, "../SceneHierarchy.json");

        File.WriteAllText(outputPath, json);
    }

    private static GameObjectData ProcessGameObject(GameObject obj, string parentPath = "")
    {
        string currentPath = string.IsNullOrEmpty(parentPath) ? obj.name : $"{parentPath}/{obj.name}";

        var data = new GameObjectData
        {
            name = obj.name,
            path = currentPath,
            tag = obj.tag,
            layer = LayerMask.LayerToName(obj.layer),
            isActive = obj.activeSelf,
            isStatic = obj.isStatic
        };

        foreach (var component in obj.GetComponents<Component>())
        {
            if (component == null) continue;

            var type = component.GetType();
            var componentData = new ComponentData
            {
                componentType = type.FullName,
                isCustomScript = type.Namespace == null || !type.Namespace.StartsWith("UnityEngine")
            };

            data.components.Add(componentData);
        }

        foreach (Transform child in obj.transform)
        {
            var childData = ProcessGameObject(child.gameObject, currentPath);
            data.children.Add(childData);
        }

        return data;
    }

}
