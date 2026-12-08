using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent (typeof(Camera),typeof (Follow2D))]
public class FollowCamera2D : MonoBehaviour
{
    [SerializeField] private Tilemap boundingTilemap;

    private Camera viewCamera;
    private Follow2D follow2D;

    private float previousOrthoSize;
    private float previousAspect;

    private void Awake()
    {
        viewCamera = GetComponent<Camera>();
        follow2D = GetComponent<Follow2D>();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if(boundingTilemap != null)
        {
            boundingTilemap.CompressBounds();
            CalculateBounds();
        }
    }


    public void CalculateBounds()
    {
        if(boundingTilemap == null) return;

        previousOrthoSize = viewCamera.orthographicSize;
        previousAspect = viewCamera.aspect;

        float halfWidth = previousOrthoSize * previousAspect;
        float halfHeight = previousOrthoSize;

        Bounds bounds = boundingTilemap.localBounds;

        Vector3 worldMin = boundingTilemap.transform.TransformPoint(bounds.min);
        Vector3 worldMax = boundingTilemap.transform.TransformPoint(bounds.max);

        follow2D.LeftBound = worldMin.x + halfWidth;
        follow2D.RightBound = worldMax.x - halfWidth;
        follow2D.BottomBound = worldMin.y + halfHeight;
        follow2D.TopBound = worldMax.y - halfHeight;

        //if the tilemap is too narrow, center it.
        if(follow2D.LeftBound > follow2D.RightBound)
        {
            float center = (worldMin.x + worldMax.x) * 0.5f;

            follow2D.LeftBound = center;
            follow2D.RightBound = center;
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
