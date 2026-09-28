using UnityEngine;
using UnityEngine.InputSystem;

public class PhotoCapture : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Renderer displayQuadRenderer;
    [SerializeField] private Transform photoDisplayQuad;

    [Header("Fotoðraf Ayarlarý")]
    [SerializeField] private int photoWidth = 1920;
    [SerializeField] private int photoHeight = 1080;
    [SerializeField] private float placementDistance = 3f;

    private Texture2D LastCapturedPhoto;
    private Renderer quadRenderer;
    private bool isHandingPhoto = false;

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
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            TakeSnapshot();
        }

        if (isHandingPhoto)
        {
            PositionPhotoInFrontOfCamera();
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                PlacePhotoInWorld();
            }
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

        if (quadRenderer != null)
        {
            quadRenderer.material.mainTexture = LastCapturedPhoto;
            photoDisplayQuad.gameObject.SetActive(true);
            isHandingPhoto = true; 
        }

    }

    private void ApplyPhotoToQuad()
    {
        if (displayQuadRenderer != null && LastCapturedPhoto != null)
        {
            displayQuadRenderer.material.mainTexture = LastCapturedPhoto;
        }
    }

    private void PositionPhotoInFrontOfCamera()
    {
        photoDisplayQuad.position = mainCamera.transform.position + (mainCamera.transform.forward * placementDistance);
        photoDisplayQuad.rotation = mainCamera.transform.rotation;
    }

    private void PlacePhotoInWorld()
    {
        isHandingPhoto = false;

    }
}
