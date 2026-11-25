using UnityEditor;
using UnityEngine;
public static class CreateLakeNote
{
    [MenuItem("Tools/Whispers/Add E2 Note Beside Selected Rock")]
    static void Create()
    {
        Transform rock = Selection.activeTransform;
        if (rock == null || !rock.gameObject.scene.IsValid()) { EditorUtility.DisplayDialog("Select a rock", "Select the lakeshore rock in Hierarchy first.", "OK"); return; }
        Renderer renderer = rock.GetComponentInChildren<Renderer>();
        Bounds bounds = renderer != null ? renderer.bounds : new Bounds(rock.position, Vector3.one);
        Vector3 point = bounds.center + Vector3.right * (bounds.extents.x + .5f);
        Vector3 origin = new Vector3(point.x, bounds.max.y + 10, point.z);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1000, ~0, QueryTriggerInteraction.Ignore)) point = hit.point + Vector3.up * .025f;
        GameObject note = new GameObject("E2 - Lakeshore Note");
        Undo.RegisterCreatedObjectUndo(note, "Add E2 note");
        note.transform.position = point;
        note.AddComponent<LakeNoteInteraction>();
        Selection.activeGameObject = note;
        SceneView.lastActiveSceneView?.FrameSelected();
    }
}
