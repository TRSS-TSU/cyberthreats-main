using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SceneHierarchy
{
    public string sceneName;
    public List<GameObjectData> rootObjects = new List<GameObjectData>();
}

[Serializable]
public class PrefabHierarchy
{
    public string prefabName;
    public bool isPrefab = true;
    public GameObjectData rootObject;
}

[Serializable]
public class GameObjectData
{
    public string name;
    public string path;
    public string tag;
    public string layer;
    public bool isActive;
    public bool isStatic;
    public List<ComponentData> components = new List<ComponentData>();
    public List<GameObjectData> children = new List<GameObjectData>();
}

[Serializable]
public class ComponentData
{
    public string componentType;
    public bool isCustomScript;

    // Optional: Could add fields later like:
    // public Dictionary<string, string> serializedFields;
}

[Serializable]
public class FullHierarchyExport
{
    public List<SceneHierarchy> scenes = new List<SceneHierarchy>();
    public List<PrefabHierarchy> prefabs = new List<PrefabHierarchy>();
}
