using UnityEngine;

[DefaultExecutionOrder(100)]
public class ParallaxLayer : MonoBehaviour
{
    public Camera viewCamera;
    public Vector2 parallaxFactor = new(0.5f, 0f);

    private Vector3 cameraStartPos;
    private Vector3 layerStartPos;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if(viewCamera == null)
            viewCamera = Camera.main;

        if(viewCamera == null)
        {
            Debug.LogWarning("ParallaxLayer requires an active camera.");
            enabled = false;
            return;
        }

        cameraStartPos = viewCamera.transform.position;
        layerStartPos = transform.position;
    }

    private void LateUpdate()
    {
        Vector2 cameraDelta = viewCamera.transform.position - cameraStartPos;
        Vector3 layerDelta = Vector3.Scale(cameraDelta, parallaxFactor);

        transform.position = layerStartPos + layerDelta;
    }
}
