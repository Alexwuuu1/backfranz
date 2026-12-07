using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Backfranz.Playable
{
    // Contexto temporal de prueba: nunca escribe la escena ni modifica una partida guardada.
    public static class EditableMapPreview
    {
        public static int Room = -1;
        public static Transform Source;
        public static Vector2? Spawn;
        public static bool Active => Application.isEditor && Source && Room >= 0;
        public static void Clear() { Room = -1; Source = null; Spawn = null; }
    }

    public sealed partial class CampusWorld
    {
        void ApplyEditablePreview(int room)
        {
            if (!EditableMapPreview.Active || EditableMapPreview.Room != room) return;
            var data = rooms[room];
            var source = EditableMapPreview.Source;
            var destination = data.Root.transform;
            var links = new Dictionary<Transform, Transform>();
            Pair(destination, source, links);
            // Conserva las colisiones ligadas a los muebles al moverlos o escalarlos.
            for (int i = data.Obstacles.Count - 1; i >= 0; i--)
            {
                var rect = data.Obstacles[i];
                Transform owner = null;
                float score = float.MaxValue;
                foreach (var renderer in destination.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (renderer.sortingOrder <= -900) continue;
                    var bounds = renderer.bounds;
                    var area = new Rect(bounds.min, bounds.size);
                    if (!area.Contains(rect.center)) continue;
                    float candidate = area.width * area.height;
                    if (candidate < score) { score = candidate; owner = renderer.transform; }
                }
                if (!owner) continue;
                if (!links.TryGetValue(owner, out var edited) || !edited.gameObject.activeSelf)
                { data.Obstacles.RemoveAt(i); continue; }
                Vector2 a = edited.TransformPoint(owner.InverseTransformPoint(rect.min));
                Vector2 b = edited.TransformPoint(owner.InverseTransformPoint(rect.max));
                a += Offset(room); b += Offset(room);
                data.Obstacles[i] = Rect.MinMaxRect(Mathf.Min(a.x,b.x), Mathf.Min(a.y,b.y), Mathf.Max(a.x,b.x), Mathf.Max(a.y,b.y));
            }
            Copy(destination, source);
            data.Surface = destination.GetComponentInChildren<Tilemap>(true);
            Debug.Log("EDITABLE_PREVIEW_APPLIED: zona " + room);
        }

        static string ChildKey(Transform child)
        {
            int occurrence = 0;
            for (int i = 0; i < child.GetSiblingIndex(); i++)
                if (child.parent.GetChild(i).name == child.name) occurrence++;
            return child.name + "#" + occurrence;
        }

        static void Pair(Transform target, Transform source, Dictionary<Transform,Transform> links)
        {
            links[target] = source;
            var children = new Dictionary<string,Transform>();
            foreach (Transform child in source) children[ChildKey(child)] = child;
            foreach (Transform child in target)
                if (children.TryGetValue(ChildKey(child), out var match)) Pair(child, match, links);
        }

        static void Copy(Transform target, Transform source)
        {
            var children = new Dictionary<string,Transform>();
            foreach (Transform child in source) children[ChildKey(child)] = child;
            var matched = new HashSet<Transform>();
            foreach (Transform child in target)
            {
                if (!children.TryGetValue(ChildKey(child), out var edited)) { child.gameObject.SetActive(false); continue; }
                matched.Add(edited);
                child.localPosition = edited.localPosition;
                child.localRotation = edited.localRotation;
                child.localScale = edited.localScale;
                child.gameObject.SetActive(edited.gameObject.activeSelf);
                if (child.TryGetComponent<SpriteRenderer>(out var renderer) && edited.TryGetComponent<SpriteRenderer>(out var image))
                {
                    renderer.sprite = image.sprite; renderer.color = image.color;
                    renderer.flipX = image.flipX; renderer.flipY = image.flipY;
                    renderer.sortingOrder = image.sortingOrder; renderer.sortingLayerID = image.sortingLayerID;
                    renderer.drawMode = image.drawMode; renderer.size = image.size;
                    renderer.enabled = true;
                }
                if (child.TryGetComponent<Tilemap>(out var map) && edited.TryGetComponent<Tilemap>(out var tiles))
                {
                    map.ClearAllTiles(); map.color = tiles.color;
                    foreach (var cell in tiles.cellBounds.allPositionsWithin)
                    {
                        map.SetTile(cell, tiles.GetTile(cell));
                        map.SetTileFlags(cell, TileFlags.None);
                        map.SetColor(cell, tiles.GetColor(cell));
                        map.SetTransformMatrix(cell, tiles.GetTransformMatrix(cell));
                    }
                }
                if (child.TryGetComponent<UnityEngine.UI.Text>(out var text) && edited.TryGetComponent<UnityEngine.UI.Text>(out var label))
                { text.text = label.text; text.color = label.color; text.font = label.font; text.fontSize = label.fontSize; }
                Copy(child, edited);
            }
            foreach (Transform child in source)
            {
                if (matched.Contains(child)) continue;
                var added = Object.Instantiate(child.gameObject, target, false);
                added.name = child.name;
                foreach (var renderer in added.GetComponentsInChildren<Renderer>(true)) renderer.enabled = true;
            }
        }
    }
}
