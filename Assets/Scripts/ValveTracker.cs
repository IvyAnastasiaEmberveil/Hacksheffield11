using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SocialPlatforms;

public class ValveTaskTracker : MonoBehaviour
{
    private static float targetDegrees = 360f;

    [Tooltip("If enabled, spinning either clockwise or counter-clockwise counts toward the goal.")]
    public bool allowEitherDirection = true;

    [Header("References")]
    public Behaviour grabInteractable;

    private float totalAngle;
    private bool isCompleted;

    [Header("Events")]
    public UnityEvent onTaskCompleted;

    private HingeJoint hinge;
    private Rigidbody rb;
    private Vector3 localAxis;
    private Vector3 localReference;
    private Vector3 previousWorldReference;

    public bool IsCompleted => isCompleted;
    public float Progress01 => Mathf.Clamp01(Mathf.Abs(totalAngle) / Mathf.Max(0.01f, Mathf.Abs(targetDegrees)));

    void Awake()
    {
        hinge = GetComponent<HingeJoint>();
        rb = GetComponent<Rigidbody>();


        targetDegrees = Random.Range(360, 360 * 3);

        // Auto-find XRGrabInteractable if left empty in the Inspector
        if (grabInteractable == null)
        {
            foreach (Behaviour component in GetComponents<Behaviour>())
            {
                if (component.GetType().Name.Contains("GrabInteractable"))
                {
                    grabInteractable = component;
                    break;
                }
            }
        }
    }

    void Start()
    {
        localAxis = hinge.axis.normalized;

        // Build a stable reference vector perpendicular to the hinge spin axis
        Vector3 fallback = Mathf.Abs(Vector3.Dot(localAxis, Vector3.up)) < 0.9f ? Vector3.up : Vector3.forward;
        localReference = Vector3.Cross(localAxis, fallback).normalized;
        previousWorldReference = transform.TransformDirection(localReference);
    }

    void FixedUpdate()
    {
        if (isCompleted) return;

        Vector3 worldAxis = transform.TransformDirection(localAxis).normalized;
        Vector3 currentWorldReference = transform.TransformDirection(localReference);

        Vector3 prevProjected = Vector3.ProjectOnPlane(previousWorldReference, worldAxis).normalized;
        Vector3 currProjected = Vector3.ProjectOnPlane(currentWorldReference, worldAxis).normalized;

        float deltaAngle = Vector3.SignedAngle(prevProjected, currProjected, worldAxis);
        totalAngle += deltaAngle;
        previousWorldReference = currentWorldReference;

        if (HasReachedTarget())
        {
            CompleteTask();
        }
    }

    private bool HasReachedTarget()
    {
        if (allowEitherDirection)
        {
            return Mathf.Abs(totalAngle) >= Mathf.Abs(targetDegrees);
        }

        return targetDegrees >= 0f
            ? totalAngle >= targetDegrees
            : totalAngle <= targetDegrees;
    }

    private void CompleteTask()
    {
        isCompleted = true;

        // Disabling XRGrabInteractable forces any holding VR hand to release immediately
        if (grabInteractable != null)
        {
            grabInteractable.enabled = false;
        }

        // Freeze physics motion completely so the wheel locks in place
        rb.isKinematic = true;

        onTaskCompleted?.Invoke();
    }
}