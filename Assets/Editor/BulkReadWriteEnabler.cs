using UnityEditor;
using UnityEngine;

public class BulkReadWriteEnabler : EditorWindow
{
    [MenuItem("Tools/Tum Modellerin Read-Write Ayarini Ac")]
    public static void EnableReadWriteForAllModels()
    {
        // Projedeki tüm 3D model dosyalarýnýn (FBX, OBJ vb.) GUID'lerini bul
        string[] modelGuids = AssetDatabase.FindAssets("t:Model");
        int updatedCount = 0;

        try
        {
            AssetDatabase.StartAssetEditing();

            for (int i = 0; i < modelGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(modelGuids[i]);
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;

                if (importer != null && !importer.isReadable)
                {
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                    updatedCount++;
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.Refresh();
        }

        Debug.Log($"TAMAMLANDI! Toplam {updatedCount} adet modelin Read/Write ayarý açýldý.");
    }
    [MenuItem("Tools/Eksi Scale BoxCollider Uyarilarini Temizle")]
    public static void FixNegativeBoxColliders()
    {
        BoxCollider[] boxes = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int fixedCount = 0;

        foreach (var box in boxes)
        {
            Vector3 s = box.transform.lossyScale;
            if (s.x < 0 || s.y < 0 || s.z < 0 || box.size.x < 0 || box.size.y < 0 || box.size.z < 0)
            {
                GameObject go = box.gameObject;
                Undo.DestroyObjectImmediate(box);
                MeshCollider mc = Undo.AddComponent<MeshCollider>(go);
                mc.convex = false;
                fixedCount++;
            }
        }

        Debug.Log($"Toplam {fixedCount} adet eksi ölçekli BoxCollider, MeshCollider ile deðiþtirildi!");
    }
}