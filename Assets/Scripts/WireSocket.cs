using UnityEngine;

public class WireSocket : MonoBehaviour
{
    [Header("Socket References")]
    public Transform snapPoint;
    public Renderer socketTrimRenderer;

    [Header("State")]
    public WireColor socketColor { get; private set; }
    [HideInInspector] public bool isOccupied;

    // Called by WireBoxManager at Start to assign randomized color & material
    public void Initialize(WireColor color, Material mat)
    {
        socketColor = color;
        isOccupied = false;

        if (socketTrimRenderer != null)
        {
            socketTrimRenderer.material = mat;
        }
    }
}