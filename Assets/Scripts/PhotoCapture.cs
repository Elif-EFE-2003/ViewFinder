using UnityEngine;

public class PhotoCapture : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Renderer displayQuadRenderer;

    [Header("Fotoðraf Ayarlarý")]
    [SerializeField] private int photoWidth = 1920;
    [SerializeField] private int photoHeight = 1080;

    private Texture2D LastCapturedPhoto;
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            TakeSnapshot();
        } 
    }

    private void TakeSnapshot()
    {
        RenderTexture rt=new RenderTexture(photoWidth, photoHeight, 24);
        mainCamera.targetTexture = rt;
        LastCapturedPhoto=new Texture2D(photoWidth, photoHeight, TextureFormat.RGB24, false);
        mainCamera.Render();
        RenderTexture.active = rt;
        LastCapturedPhoto.ReadPixels(new Rect(0, 0, photoWidth, photoHeight), 0, 0);
        LastCapturedPhoto.Apply();
        mainCamera.targetTexture = null;
        RenderTexture.active = null;
        Destroy(rt);

        ApplyPhotoToQuad();

    }

    private void ApplyPhotoToQuad()
    {
        if (displayQuadRenderer != null && LastCapturedPhoto != null)
        {
            displayQuadRenderer.material.mainTexture = LastCapturedPhoto;
        }
    }
}
