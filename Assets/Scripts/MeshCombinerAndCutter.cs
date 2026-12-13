using UnityEngine;
using System.Collections.Generic;

public class MeshCombinerAndCutter : MonoBehaviour
{
    public GameObject CombineMeshesInVolume(List<GameObject> targetObjects)
    {
        if (targetObjects == null || targetObjects.Count == 0) return null;

        List<CombineInstance> combineList = new List<CombineInstance>();
        foreach (GameObject obj in targetObjects)
        {
            MeshFilter meshFilter = obj.GetComponent<MeshFilter>();
            if (meshFilter == null || meshFilter.sharedMesh == null) continue;
            CombineInstance combineInstance = new CombineInstance();
            combineInstance.mesh = meshFilter.sharedMesh;
            combineInstance.transform = obj.transform.localToWorldMatrix;
            combineList.Add(combineInstance);
            obj.SetActive(false);
        }
        Mesh combinedMesh = new Mesh();
        combinedMesh.name = "Combined_Environment_Mesh";
        combinedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        combinedMesh.CombineMeshes(combineList.ToArray(), true, true);
        GameObject combinedObject = new GameObject("CombinedMesh_For_Cutting");
        combinedObject.transform.position = Vector3.zero;
        combinedObject.transform.rotation = Quaternion.identity;

        MeshFilter newFilter = combinedObject.AddComponent<MeshFilter>();
        newFilter.sharedMesh = combinedMesh;

        MeshRenderer newRenderer = combinedObject.AddComponent<MeshRenderer>();
        newRenderer.material = targetObjects[0].GetComponent<MeshRenderer>().sharedMaterial;

        MeshCollider newCollider = combinedObject.AddComponent<MeshCollider>();
        newCollider.sharedMesh = combinedMesh;

        return combinedObject;
    }
}
