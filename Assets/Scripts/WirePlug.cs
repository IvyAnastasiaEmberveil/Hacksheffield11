using UnityEngine;

public enum WireColor { Red, Blue, Yellow, Green }

public class WirePlug : MonoBehaviour
{
    [Header("Wire References")]
    public Transform startPoint;
    public LineRenderer lineRenderer;
    public Renderer plugMeshRenderer;

    [Header("Settings")]
    public float retractSpeed = 12f;
    public bool lockOnConnect = true;

    [Header("State")]
    public WireColor wireColor { get; private set; }
    public bool isConnected { get; private set; }

    private WireBoxManager boxManager;
    private WireSocket hoveredSocket;
    private Vector3 initialLocalPos;
    private Quaternion initialLocalRot;
    private bool isGrabbed;

    void Awake()
    {
        initialLocalPos = transform.localPosition;
        initialLocalRot = transform.localRotation;

        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 2;
            lineRenderer.useWorldSpace = true;
        }
    }

    // Called by WireBoxManager at Start to assign randomized color & material
    public void Initialize(WireColor color, Material mat, WireBoxManager manager)
    {
        wireColor = color;
        boxManager = manager;
        isConnected = false;
        isGrabbed = false;
        hoveredSocket = null;

        transform.localPosition = initialLocalPos;
        transform.localRotation = initialLocalRot;

        if (lineRenderer != null) lineRenderer.material = mat;
        if (plugMeshRenderer != null) plugMeshRenderer.material = mat;
    }

    void Update()
    {
        // Stretch visual wire between the left start anchor and this plug
        if (lineRenderer != null && startPoint != null)
        {
            lineRenderer.SetPosition(0, startPoint.position);
            lineRenderer.SetPosition(1, transform.position);
        }

        // Smoothly pull back to start slot if dropped in open air or wrong socket
        if (!isGrabbed && !isConnected)
        {
            transform.localPosition = Vector3.Lerp(transform.localPosition, initialLocalPos, Time.deltaTime * retractSpeed);
            transform.localRotation = Quaternion.Lerp(transform.localRotation, initialLocalRot, Time.deltaTime * retractSpeed);
        }
    }

    // Hook this to your VR Grab component's "On Grab / Select Entered" event
    public void OnGrab()
    {
        if (isConnected && lockOnConnect) return;

        isGrabbed = true;

        // If unplugged after previously connecting, free up the old socket
        if (isConnected)
        {
            isConnected = false;
            if (hoveredSocket != null)
            {
                hoveredSocket.isOccupied = false;
            }
        }
    }

    // Hook this to your VR Grab component's "On Release / Select Exited" event
    public void OnRelease()
    {
        isGrabbed = false;

        if (hoveredSocket != null && hoveredSocket.socketColor == wireColor && !hoveredSocket.isOccupied)
        {
            ConnectToSocket(hoveredSocket);
        }
    }

    private void ConnectToSocket(WireSocket socket)
    {
        isConnected = true;
        socket.isOccupied = true;

        // Snap cleanly to the socket's SnapPoint transform
        Transform target = socket.snapPoint != null ? socket.snapPoint : socket.transform;
        transform.position = target.position;
        transform.rotation = target.rotation;

        // Optional: Disable your VR grab script so the player cannot pull it back out
        if (lockOnConnect)
        {
            // Example for XR Interaction Toolkit:
            // var grab = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            // if (grab != null) grab.enabled = false;
        }

        if (boxManager != null)
        {
            boxManager.CheckAllWires();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out WireSocket socket))
        {
            hoveredSocket = socket;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent(out WireSocket socket) && hoveredSocket == socket)
        {
            hoveredSocket = null;
        }
    }
}
