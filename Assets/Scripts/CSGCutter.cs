using UnityEngine;
using System.Collections.Generic;

public class CSGCutter : MonoBehaviour
{
    private struct VertexData
    {
        public Vector3 pos;
        public Vector2 uv;
    }

    /// <summary>
    /// Verilen 6 adet Dünya Uzayý (World Space) düzleminin oluþturduðu kapalý hacmi (Frustum) hedef mesh'ten çýkarýr.
    /// Düzlemlerin normalleri hacmin DIÞINA doðru bakmalýdýr.
    /// </summary>
    public void PerformFrustumCut(GameObject targetObject, Plane[] worldFrustumPlanes)
    {
        MeshFilter filter = targetObject.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) return;

        // Static objelerde sharedMesh kilitli olabilir, kopyasýný alarak kilidi açýyoruz
        Mesh originalMesh = filter.mesh;
        if (!originalMesh.isReadable) return;

        Vector3[] origVerts = originalMesh.vertices;
        Vector2[] origUVs = originalMesh.uv;
        bool hasUV = origUVs != null && origUVs.Length == origVerts.Length;

        List<VertexData> finalVerts = new List<VertexData>();
        int subMeshCount = originalMesh.subMeshCount;
        List<int>[] subMeshTris = new List<int>[subMeshCount];

        bool anyTriangleModified = false;

        for (int s = 0; s < subMeshCount; s++)
        {
            subMeshTris[s] = new List<int>();
            int[] origTris = originalMesh.GetTriangles(s);

            for (int i = 0; i < origTris.Length; i += 3)
            {
                int i0 = origTris[i];
                int i1 = origTris[i + 1];
                int i2 = origTris[i + 2];

                // Üçgen köþelerini Dünya Koordinatlarýna (World Space) çevir
                VertexData v0 = new VertexData
                {
                    pos = targetObject.transform.TransformPoint(origVerts[i0]),
                    uv = hasUV ? origUVs[i0] : Vector2.zero
                };
                VertexData v1 = new VertexData
                {
                    pos = targetObject.transform.TransformPoint(origVerts[i1]),
                    uv = hasUV ? origUVs[i1] : Vector2.zero
                };
                VertexData v2 = new VertexData
                {
                    pos = targetObject.transform.TransformPoint(origVerts[i2]),
                    uv = hasUV ? origUVs[i2] : Vector2.zero
                };

                List<VertexData[]> outsideTriangles = SubtractFrustumFromTriangle(v0, v1, v2, worldFrustumPlanes, out bool modified);
                if (modified) anyTriangleModified = true;

                foreach (var tri in outsideTriangles)
                {
                    int idx = finalVerts.Count;
                    for (int k = 0; k < 3; k++)
                    {
                        finalVerts.Add(new VertexData
                        {
                            pos = targetObject.transform.InverseTransformPoint(tri[k].pos),
                            uv = tri[k].uv
                        });
                    }

                    subMeshTris[s].Add(idx);
                    subMeshTris[s].Add(idx + 1);
                    subMeshTris[s].Add(idx + 2);
                }
            }
        }

        // Eðer bu objeye hiç býçak deðmediyse boþuna mesh yeniden oluþturma
        if (!anyTriangleModified) return;

        Mesh cutMesh = new Mesh();
        cutMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        Vector3[] newVertices = new Vector3[finalVerts.Count];
        Vector2[] newUVs = new Vector2[finalVerts.Count];
        for (int i = 0; i < finalVerts.Count; i++)
        {
            newVertices[i] = finalVerts[i].pos;
            newUVs[i] = finalVerts[i].uv;
        }

        cutMesh.vertices = newVertices;
        cutMesh.uv = newUVs;
        cutMesh.subMeshCount = subMeshCount;

        for (int s = 0; s < subMeshCount; s++)
        {
            cutMesh.SetTriangles(subMeshTris[s], s);
        }

        cutMesh.RecalculateNormals();
        cutMesh.RecalculateBounds();
        filter.mesh = cutMesh;

        // Fiziksel geçiþ için Collider güncellemesi (Eski BoxCollider varsa kaldýrýp MeshCollider koyar)
        BoxCollider oldBox = targetObject.GetComponent<BoxCollider>();
        if (oldBox != null) Destroy(oldBox);

        MeshCollider col = targetObject.GetComponent<MeshCollider>();
        if (col == null) col = targetObject.AddComponent<MeshCollider>();

        col.convex = false; // Ýçinden yürüyebilmek için Concave (oyuklu) olmalý
        col.sharedMesh = null;
        col.sharedMesh = cutMesh;
    }

    private List<VertexData[]> SubtractFrustumFromTriangle(VertexData v0, VertexData v1, VertexData v2, Plane[] planes, out bool wasModified)
    {
        wasModified = false;
        List<VertexData[]> result = new List<VertexData[]>();
        List<VertexData> currentPoly = new List<VertexData> { v0, v1, v2 };

        for (int p = 0; p < planes.Length; p++)
        {
            if (currentPoly.Count < 3) break;

            List<VertexData> insidePoly = new List<VertexData>();
            List<VertexData> outsidePoly = new List<VertexData>();

            ClipPolygonByPlane(currentPoly, planes[p], insidePoly, outsidePoly);

            if (outsidePoly.Count >= 3)
            {
                for (int i = 1; i < outsidePoly.Count - 1; i++)
                {
                    result.Add(new VertexData[] { outsidePoly[0], outsidePoly[i], outsidePoly[i + 1] });
                }
            }

            currentPoly = insidePoly;
        }

        // Eðer geriye içeride kalan (silinen) bir poligon kaldýysa üçgen kesilmiþ demektir
        if (currentPoly.Count >= 3)
        {
            wasModified = true;
        }

        return result;
    }

    private void ClipPolygonByPlane(List<VertexData> poly, Plane plane, List<VertexData> inside, List<VertexData> outside)
    {
        for (int i = 0; i < poly.Count; i++)
        {
            VertexData current = poly[i];
            VertexData next = poly[(i + 1) % poly.Count];

            // Plane normali DIÞARI baktýðý için <= 0 hacmin ÝÇÝ demektir
            float dCurr = plane.GetDistanceToPoint(current.pos);
            float dNext = plane.GetDistanceToPoint(next.pos);

            bool currIn = dCurr <= 0f;
            bool nextIn = dNext <= 0f;

            if (currIn) inside.Add(current);
            else outside.Add(current);

            if (currIn != nextIn)
            {
                float t = dCurr / (dCurr - dNext);
                VertexData intersect = new VertexData
                {
                    pos = Vector3.Lerp(current.pos, next.pos, t),
                    uv = Vector2.Lerp(current.uv, next.uv, t)
                };
                inside.Add(intersect);
                outside.Add(intersect);
            }
        }
    }
}