using System;
using Backfranz.Playable;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class BackfranzEditablePlayCheck
{
    static double deadline;
    static BackfranzEditablePlayCheck() { EditorApplication.update += Tick; }

    [MenuItem("Tools/Backfranz/Pruebas/Mapa editable %&F9")]
    static void Run()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Detén Play antes de comprobar el mapa."); return; }
        if (!SceneManager.GetActiveScene().path.StartsWith("Assets/Scenes/MapasEditables/"))
        { Debug.LogWarning("Abre una escena editable para comprobarla."); return; }
        SessionState.SetBool("Backfranz.CheckEditable", true);
        EditorApplication.isPlaying = true;
    }

    static void Require(bool value, string message)
    { if (!value) throw new Exception("EDITABLE_CHECK_FAIL: " + message); }

    static void Tick()
    {
        if (!SessionState.GetBool("Backfranz.CheckEditable", false)) return;
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 45;
        var session = UnityEngine.Object.FindFirstObjectByType<SessionFlow>();
        if (!session || !session.Player || !session.World)
        {
            if (EditorApplication.timeSinceStartup < deadline) return;
            SessionState.SetBool("Backfranz.CheckEditable",false);
            Debug.LogError("EDITABLE_CHECK_FAIL: no se inició la partida");
            return;
        }
        SessionState.SetBool("Backfranz.CheckEditable",false);
        deadline = 0;
        try
        {
            Require(EditableMapPreview.Active, "contexto de mapa editable");
            Require(session.Room == EditableMapPreview.Room, "zona seleccionada");
            Require(!session.DialogueOpen, "entrada directa sin diálogo bloqueante");
            Require(session.World.CanStand(session.Player.Position), "inicio transitable");
            Require(Camera.main && Camera.main.orthographic, "cámara de la partida");
            Transform root = null;
            foreach (Transform child in session.World.transform)
                if(child.gameObject.activeSelf && child.name==CampusWorld.Title(session.Room)) { root = child; break; }
            Require(root, "mapa activo");
            var source = EditableMapPreview.Source;
            int compared = 0;
            foreach (Transform item in source)
            {
                int occurrence = 0;
                for (int i=0;i<item.GetSiblingIndex();i++) if(source.GetChild(i).name==item.name) occurrence++;
                Transform actual = null;
                foreach(Transform child in root)
                    if(child.name==item.name && occurrence--==0) { actual=child; break; }
                // NPCs y mecanismos conservan su animación y pueden moverse desde el primer fotograma.
                if(actual && actual.GetComponents<MonoBehaviour>().Length>0) continue;
                if(item.name=="Estudiante del campus") continue;
                if(actual && session.World.NearbyPerson(session.Room, actual.position)?.Name==item.name) continue;
                if (!actual || !item.TryGetComponent<SpriteRenderer>(out var expected) || !actual.TryGetComponent<SpriteRenderer>(out var displayed)) continue;
                Require(Vector3.Distance(actual.localPosition, item.localPosition) < .001f, "posición de " + item.name);
                Require(displayed.sprite == expected.sprite && displayed.color == expected.color, "apariencia de " + item.name);
                compared++;
            }
            Require(compared > 0, "escenografía copiada");
            var start = session.Player.Position;
            bool moved = false;
            foreach (var axis in new[]{Vector2.left,Vector2.right,Vector2.up,Vector2.down})
            {
                session.Player.Move(axis,.05f);
                if (Vector2.Distance(start,session.Player.Position) > .01f) { moved = true; break; }
            }
            Require(moved, "movimiento real del personaje");
            var pause = UnityEngine.Object.FindFirstObjectByType<BackfranzUI>();
            Require(pause, "interfaz de pausa");
            pause.Pause(); Require(Time.timeScale==0, "pausar");
            pause.Resume(); Require(Time.timeScale==1, "reanudar");
            Debug.Log("EDITABLE_CHECK_OK: zona " + session.Room + ", " + compared + " objetos, cámara, inicio y movimiento verificados. Play permanece abierto.");
        }
        catch (Exception error) { Debug.LogException(error); }
    }
}
