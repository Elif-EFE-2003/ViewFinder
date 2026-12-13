using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PhotoCaptureManager : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Transform photoDisplayQuad;

    [Header("Fotoðraf ve Kesim Ayarlarý")]
    [SerializeField] private int photoWidth = 1920;
    [SerializeField] private int photoHeight = 1080;
    [SerializeField] private float placementDistance = 3f;
    [SerializeField] private float maxCutDepth = 50f; // Fotoðrafýn ne kadar uzaðýna kadar keseceði (Z derinliði)

    private Texture2D lastCapturedPhoto;
    private Renderer quadRenderer;
    private bool isHoldingPhoto = false;

    private void Start()
    {
        if (photoDisplayQuad != null)
        {
            quadRenderer = photoDisplayQuad.GetComponent<Renderer>();
            photoDisplayQuad.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && !isHoldingPhoto)
        {
            TakeSnapshot();
        }

        if (isHoldingPhoto)
        {
            PositionPhotoInFrontOfCamera();

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                PlacePhotoAndCutWorld();
            }
        }
    }

    private void TakeSnapshot()
    {
        RenderTexture rt = new RenderTexture(photoWidth, photoHeight, 24);
        mainCamera.targetTexture = rt;
        lastCapturedPhoto = new Texture2D(photoWidth, photoHeight, TextureFormat.RGB24, false);

        mainCamera.Render();

        RenderTexture.active = rt;
        lastCapturedPhoto.ReadPixels(new Rect(0, 0, photoWidth, photoHeight), 0, 0);
        lastCapturedPhoto.Apply();

        mainCamera.targetTexture = null;
        RenderTexture.active = null;
        Destroy(rt);

        if (quadRenderer != null)
        {
            quadRenderer.material.mainTexture = lastCapturedPhoto;
            photoDisplayQuad.gameObject.SetActive(true);
            isHoldingPhoto = true;
        }
    }

    private void PositionPhotoInFrontOfCamera()
    {
        photoDisplayQuad.position = mainCamera.transform.position + (mainCamera.transform.forward * placementDistance);
        photoDisplayQuad.rotation = mainCamera.transform.rotation;
    }

    private void PlacePhotoAndCutWorld()
    {
        isHoldingPhoto = false;
        ExecuteFrustumCut();
    }

    private void ExecuteFrustumCut()
    {
        Vector3 eyePos = mainCamera.transform.position;
        Vector3 quadCenter = photoDisplayQuad.position;
        Vector3 right = photoDisplayQuad.right * (photoDisplayQuad.lossyScale.x * 0.5f);
        Vector3 up = photoDisplayQuad.up * (photoDisplayQuad.lossyScale.y * 0.5f);

        Vector3 topLeft = quadCenter - right + up;
        Vector3 topRight = quadCenter + right + up;
        Vector3 bottomRight = quadCenter + right - up;
        Vector3 bottomLeft = quadCenter - right - up;

        // Düzlemlerin normalleri piramidin DIÞINA bakar (GetDistanceToPoint <= 0 -> ÝÇERÝSÝ)
        Plane[] frustumPlanes = new Plane[6];
        frustumPlanes[0] = new Plane(eyePos, topLeft, topRight);       // Üst (Normal yukarý/dýþarý)
        frustumPlanes[1] = new Plane(eyePos, bottomRight, bottomLeft); // Alt (Normal aþaðý/dýþarý)
        frustumPlanes[2] = new Plane(eyePos, bottomLeft, topLeft);     // Sol (Normal sola/dýþarý)
        frustumPlanes[3] = new Plane(eyePos, topRight, bottomRight);   // Sað (Normal saða/dýþarý)
        frustumPlanes[4] = new Plane(-photoDisplayQuad.forward, quadCenter); // Ön Kapak (Normal kameraya/dýþarý)
        frustumPlanes[5] = new Plane(photoDisplayQuad.forward, quadCenter + photoDisplayQuad.forward * maxCutDepth); // Arka Kapak (Normal ileri/dýþarý)

        MeshRenderer[] allRenderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int cutCount = 0;

        foreach (var renderer in allRenderers)
        {
            if (renderer.gameObject == photoDisplayQuad.gameObject) continue;
            if (renderer.gameObject.name.Contains("Skyline")) continue;

            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;

            // Kendi düzlem yönümüze uygun AABB (Sýnýr Kutusu) kesiþim testi
            if (IsBoundsInsideOutwardFrustum(frustumPlanes, renderer.bounds))
            {
                CSGCutter cutter = renderer.GetComponent<CSGCutter>();
                if (cutter == null) cutter = renderer.gameObject.AddComponent<CSGCutter>();

                cutter.PerformFrustumCut(renderer.gameObject, frustumPlanes);
                cutCount++;
            }
        }

        Debug.Log($"ViewFinder Frustum Kesimi Tamamlandý! Ýþlenen obje sayýsý: {cutCount}");
    }

    // Normalleri dýþarý bakan 6 düzlemli hacim ile Bounds kesiþim kontrolü
    private bool IsBoundsInsideOutwardFrustum(Plane[] planes, Bounds bounds)
    {
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;

        for (int i = 0; i < planes.Length; i++)
        {
            Plane p = planes[i];
            // Düzlemin normaline en ters (piramidin en içine yakýn) köþeyi bul
            Vector3 negativeVertex = new Vector3(
                p.normal.x >= 0 ? min.x : max.x,
                p.normal.y >= 0 ? min.y : max.y,
                p.normal.z >= 0 ? min.z : max.z
            );

            // En içteki köþe bile düzlemin dýþýndaysa (> 0), obje bu hacimle hiç kesiþmiyor demektir
            if (p.GetDistanceToPoint(negativeVertex) > 0f)
            {
                return false;
            }
        }

        return true;
    }

    // Scene görünümünde kesici piramidi (Frustum) çiz
    private void OnDrawGizmos()
    {
        if (mainCamera == null || photoDisplayQuad == null) return;

        Gizmos.color = Color.cyan;
        Vector3 eyePos = mainCamera.transform.position;
        Vector3 quadCenter = photoDisplayQuad.position;
        Vector3 right = photoDisplayQuad.right * (photoDisplayQuad.lossyScale.x * 0.5f);
        Vector3 up = photoDisplayQuad.up * (photoDisplayQuad.lossyScale.y * 0.5f);

        Vector3 tl = quadCenter - right + up;
        Vector3 tr = quadCenter + right + up;
        Vector3 br = quadCenter + right - up;
        Vector3 bl = quadCenter - right - up;

        // Ön çerçeve
        Gizmos.DrawLine(tl, tr);
        Gizmos.DrawLine(tr, br);
        Gizmos.DrawLine(br, bl);
        Gizmos.DrawLine(bl, tl);

        // Derinliðe uzanan piramit ýþýnlarý
        Vector3 dirTL = (tl - eyePos).normalized * maxCutDepth;
        Vector3 dirTR = (tr - eyePos).normalized * maxCutDepth;
        Vector3 dirBR = (br - eyePos).normalized * maxCutDepth;
        Vector3 dirBL = (bl - eyePos).normalized * maxCutDepth;

        Gizmos.DrawLine(tl, tl + dirTL);
        Gizmos.DrawLine(tr, tr + dirTR);
        Gizmos.DrawLine(br, br + dirBR);
        Gizmos.DrawLine(bl, bl + dirBL);
    }
}