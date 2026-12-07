using System;
using Backfranz.Playable;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Abre la partida real de forma aditiva; al detener Play, Unity restaura la escena editada.
[InitializeOnLoad]
public static class BackfranzEditablePlay
{
    static BackfranzEditablePlay()
    {
        EditorApplication.playModeStateChanged += Changed;
    }

    static void Changed(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode) { EditableMapPreview.Clear(); return; }
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        var scene = SceneManager.GetActiveScene();
        if (!scene.path.StartsWith("Assets/Scenes/MapasEditables/", StringComparison.Ordinal)) return;
        if (!int.TryParse(scene.name.Split('-')[0], out int room)) return;
        Transform map = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<Camera>()) { root.SetActive(false); continue; }
            if (root.name == "Inicio del jugador")
            { EditableMapPreview.Spawn = root.transform.position; root.SetActive(false); continue; }
            if (!map && root.GetComponentInChildren<SpriteRenderer>(true)) map = root.transform;
        }
        if (!map) { Debug.LogError("La escena editable no contiene un mapa."); return; }
        EditableMapPreview.Room = room;
        EditableMapPreview.Source = map;
        EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/Nivel01.unity", new LoadSceneParameters(LoadSceneMode.Additive));
    }

    [MenuItem("Tools/Backfranz/Escenas/Añadir inicio del jugador")]
    static void AddSpawn()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.path.StartsWith("Assets/Scenes/MapasEditables/", StringComparison.Ordinal) || !int.TryParse(scene.name.Split('-')[0], out int room))
        { Debug.LogWarning("Abre primero una escena de MapasEditables."); return; }
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "Inicio del jugador") { Selection.activeGameObject = root; return; }
        var marker = new GameObject("Inicio del jugador");
        Undo.RegisterCreatedObjectUndo(marker, "Añadir inicio del jugador");
        var helper = new GameObject("Consulta de entrada").AddComponent<CampusWorld>();
        marker.transform.position = helper.Entry(room) - helper.Offset(room);
        UnityEngine.Object.DestroyImmediate(helper.gameObject);
        Selection.activeGameObject = marker;
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
