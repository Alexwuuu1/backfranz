using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Backfranz.Playable;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Conserva una copia editable de los escenarios construidos por CampusWorld.
public static class BackfranzEditableMaps
{
    const string Maps = "Assets/Scenes/MapasEditables";
    const string Assets = "Assets/MapasEditables/Recursos";
    static readonly Dictionary<int, Sprite> sprites = new();
    static readonly Dictionary<int, Tile> tiles = new();
    static readonly Dictionary<string, Object> created = new();

    [Serializable] sealed class MapEntry
    {
        public int id;
        public string nombre, escena;
    }
    [Serializable] sealed class MapList
    {
        public string origen = "CampusWorld";
        public List<MapEntry> mapas = new();
    }

    [MenuItem("Tools/Backfranz/Escenas/Generar mapas editables")]
    public static void Generate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Detén Play antes de generar las escenas editables.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Maps);
        Directory.CreateDirectory(Assets);
        AssetDatabase.Refresh();
        sprites.Clear(); tiles.Clear(); created.Clear();
        var manifest = new MapList();
        var context = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(context, Assets + "/ConstruccionTemporal.unity");
        var builder = new GameObject("Construcción de mapas");
        var world = builder.AddComponent<CampusWorld>();
        try
        {
            for (int room = 0; room < CampusWorld.TotalRooms; room++)
            {
                if (CampusWorld.IsFormerReception(room)) continue;
                EditorUtility.DisplayProgressBar("Escenas editables", CampusWorld.Title(room), (float)room / CampusWorld.TotalRooms);
                world.Show(room);
                Transform source = null;
                foreach (Transform child in builder.transform)
                    if (child.gameObject.activeSelf) { source = child; break; }
                if (!source) throw new InvalidOperationException("No se construyó la zona " + room);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                var map = Object.Instantiate(source.gameObject);
                map.name = CampusWorld.Title(room);
                SceneManager.MoveGameObjectToScene(map, scene);
                map.transform.position -= (Vector3)world.Offset(room);
                // Los controladores de la partida pertenecen a Nivel01. Esta escena conserva la escenografía.
                foreach (var behaviour in map.GetComponentsInChildren<MonoBehaviour>(true))
                    Object.DestroyImmediate(behaviour);
                foreach (var renderer in map.GetComponentsInChildren<SpriteRenderer>(true))
                    if (renderer.sprite) renderer.sprite = PersistSprite(renderer.sprite);
                foreach (var image in map.GetComponentsInChildren<Image>(true))
                    if (image.sprite) image.sprite = PersistSprite(image.sprite);
                var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Backfranz/BackfranzPixel.ttf");
                foreach (var text in map.GetComponentsInChildren<Text>(true))
                    if (font) text.font = font;
                foreach (var tilemap in map.GetComponentsInChildren<Tilemap>(true))
                    foreach (var cell in tilemap.cellBounds.allPositionsWithin)
                        if (tilemap.GetTile(cell) is Tile tile) tilemap.SetTile(cell, PersistTile(tile));
                var bounds = world.CameraBounds(room);
                var center = bounds.center - world.Offset(room);
                var camera = new GameObject("Cámara del mapa").AddComponent<Camera>();
                camera.tag = "MainCamera";
                camera.orthographic = true;
                camera.transform.position = new Vector3(center.x, center.y, -10);
                camera.orthographicSize = Mathf.Max(bounds.height / 2f + 1, bounds.width / (2f * 16f / 9f) + 1);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = CampusWorld.IsDark(room) ? new Color(.025f, .035f, .045f) : new Color(.12f, .17f, .2f);
                var path = Maps + "/" + room.ToString("00") + "-" + FileName(CampusWorld.Title(room)) + ".unity";
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("No se pudo guardar " + path);
                Validate(map);
                EditorSceneManager.CloseScene(scene, true);
                SceneManager.SetActiveScene(context);
                manifest.mapas.Add(new MapEntry { id = room, nombre = CampusWorld.Title(room), escena = path });
            }
            File.WriteAllText(Maps + "/Mapas.json", JsonUtility.ToJson(manifest, true), Encoding.UTF8);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            Object.DestroyImmediate(builder);
        }
        // Reabrir las escenas verifica que las referencias sobreviven a su guardado.
        foreach (var entry in manifest.mapas)
        {
            var check = EditorSceneManager.OpenScene(entry.escena, OpenSceneMode.Additive);
            foreach (var root in check.GetRootGameObjects()) Validate(root);
            EditorSceneManager.CloseScene(check, true);
        }
        string ground = manifest.mapas.Find(m => m.id == CampusWorld.Ground).escena;
        EditorSceneManager.OpenScene(ground, OpenSceneMode.Single);
        AssetDatabase.DeleteAsset(Assets + "/ConstruccionTemporal.unity");
        FrameMap();
        Debug.Log("EDITABLE_MAPS_OK: " + manifest.mapas.Count + " escenas guardadas y reabiertas con recursos persistentes.");
    }

    [MenuItem("Tools/Backfranz/Escenas/Encuadrar mapa abierto")]
    public static void FrameMap()
    {
        var bounds = new Bounds();
        bool found = false;
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (!found) { bounds = renderer.bounds; found = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
        EditorWindow.FocusWindowIfItsOpen<SceneView>();
        if (SceneView.lastActiveSceneView && found)
        {
            SceneView.lastActiveSceneView.in2DMode = true;
            SceneView.lastActiveSceneView.Frame(bounds, true);
        }
    }

    static string FileName(string name)
    {
        foreach (char invalid in Path.GetInvalidFileNameChars()) name = name.Replace(invalid, '-');
        return name.Replace(' ', '-').Replace('·', '-');
    }
    static string Hash(byte[] bytes)
    {
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
    }
    static Sprite PersistSprite(Sprite source)
    {
        if (EditorUtility.IsPersistent(source)) return source;
        if (sprites.TryGetValue(source.GetInstanceID(), out var saved)) return saved;
        var texture = source.texture;
        string textureKey = AssetDatabase.GetAssetPath(texture);
        if (string.IsNullOrEmpty(textureKey))
        {
            var readable = texture.isReadable ? texture : ReadTexture(texture);
            textureKey = Assets + "/Textura-" + Hash(readable.EncodeToPNG()) + ".asset";
            var persistentTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(textureKey);
            if (!persistentTexture)
            {
                persistentTexture = Object.Instantiate(readable);
                persistentTexture.name = "Textura de escenario";
                AssetDatabase.CreateAsset(persistentTexture, textureKey);
            }
            if (readable != texture) Object.DestroyImmediate(readable);
            texture = persistentTexture;
        }
        var key = textureKey + "|" + source.rect + "|" + source.pivot + "|" + source.pixelsPerUnit + "|" + source.border;
        string path = Assets + "/Sprite-" + Hash(Encoding.UTF8.GetBytes(key)) + ".asset";
        if (created.TryGetValue(path, out var existing)) saved = (Sprite)existing;
        else
        {
            saved = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!saved)
            {
                var pivot = new Vector2(source.pivot.x / source.rect.width, source.pivot.y / source.rect.height);
                saved = Sprite.Create(texture, source.rect, pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect, source.border);
                saved.name = source.name;
                AssetDatabase.CreateAsset(saved, path);
            }
            created[path] = saved;
        }
        sprites[source.GetInstanceID()] = saved;
        return saved;
    }
    static Texture2D ReadTexture(Texture2D source)
    {
        var previous = RenderTexture.active;
        var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
        try
        {
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            var result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            result.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            result.Apply();
            result.filterMode = source.filterMode;
            return result;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
        }
    }
    static Tile PersistTile(Tile source)
    {
        if (EditorUtility.IsPersistent(source)) return source;
        if (tiles.TryGetValue(source.GetInstanceID(), out var tile)) return tile;
        var sprite = PersistSprite(source.sprite);
        string path = Assets + "/Baldosa-" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(sprite)) + ".asset";
        tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (!tile)
        {
            tile = Object.Instantiate(source);
            tile.sprite = sprite;
            AssetDatabase.CreateAsset(tile, path);
        }
        tiles[source.GetInstanceID()] = tile;
        return tile;
    }
    static void Validate(GameObject root)
    {
        foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            if (renderer.sprite && (!EditorUtility.IsPersistent(renderer.sprite) || !EditorUtility.IsPersistent(renderer.sprite.texture)))
                throw new InvalidOperationException("Sprite sin guardar en " + renderer.name);
        foreach (var tilemap in root.GetComponentsInChildren<Tilemap>(true))
            foreach (var cell in tilemap.cellBounds.allPositionsWithin)
                if (tilemap.GetTile(cell) is Tile tile && (!EditorUtility.IsPersistent(tile) || !tile.sprite || !EditorUtility.IsPersistent(tile.sprite)))
                    throw new InvalidOperationException("Baldosa sin guardar en " + tilemap.name);
    }
}
