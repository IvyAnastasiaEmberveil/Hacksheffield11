using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables; // For XRI 2.x, remove .Interactables and .Interactors
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class VRValveHandle : XRBaseInteractable
{
    [Header("Beacon Object")]
    public GameObject beaconObject;

    [Header("Valve Settings")]
    [Tooltip("Local axis the valve spins around (e.g., Z for wall-mounted, Y for floor-mounted).")]
    [SerializeField] private Vector3 localRotationAxis = Vector3.forward;

    [Tooltip("Minimum and maximum random goal rotation in degrees.")]
    [SerializeField] private float minGoalDegrees = 360f;
    [SerializeField] private float maxGoalDegrees = 360f * 3f;

    [Tooltip("Snaps and completes when within this many degrees of the goal.")]
    [SerializeField] private float snapThresholdDegrees = 2f;

    [Header("Events")]
    public UnityEvent onValveCompleted;

    public bool IsComplete { get; private set; }
    public float CurrentAngle => _currentAngle;
    public float TargetAngle => _targetAngle;
    public float NormalizedProgress => Mathf.Clamp01(_currentAngle / _targetAngle);

    private IXRSelectInteractor _activeInteractor;
    private Quaternion _initialLocalRotation;
    private Vector3 _previousHandDirection;
    private float _currentAngle;
    private float _targetAngle;

    protected override void Awake()
    {
        base.Awake();
        _initialLocalRotation = transform.localRotation;
        _targetAngle = Random.Range(minGoalDegrees, maxGoalDegrees);
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (IsComplete) return;

        base.OnSelectEntered(args);
        _activeInteractor = args.interactorObject;
        _previousHandDirection = GetProjectedHandDirection(_activeInteractor);
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);
        if (args.interactorObject == _activeInteractor)
        {
            _activeInteractor = null;
        }
    }

    public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
    {
        base.ProcessInteractable(updatePhase);

        if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic) return;
        if (IsComplete || _activeInteractor == null) return;

        Vector3 currentHandDirection = GetProjectedHandDirection(_activeInteractor);

        if (currentHandDirection.sqrMagnitude < 0.0001f || _previousHandDirection.sqrMagnitude < 0.0001f)
            return;

        Vector3 worldAxis = GetWorldRotationAxis();
        float angleDelta = Vector3.SignedAngle(_previousHandDirection, currentHandDirection, worldAxis);

        // Flip sign if the valve or a parent has a negative (mirrored) scale in the scene
        Vector3 scale = transform.lossyScale;
        if (scale.x * scale.y * scale.z < 0f)
        {
            angleDelta = -angleDelta;
        }

        _currentAngle = Mathf.Clamp(_currentAngle + angleDelta, 0f, _targetAngle);
        ApplyRotation(_currentAngle);

        _previousHandDirection = currentHandDirection;



        if (_currentAngle >= _targetAngle - snapThresholdDegrees)
        {
            CompleteValve();
        }
    }

    private Vector3 GetWorldRotationAxis()
    {
        // Use transform (not transform.parent) so the valve's initial scene rotation is respected
        return transform.TransformDirection(localRotationAxis.normalized).normalized;
    }

    private Vector3 GetProjectedHandDirection(IXRSelectInteractor interactor)
    {
        Vector3 handWorldPos = interactor.GetAttachTransform(this).position;
        Vector3 pivotToHand = handWorldPos - transform.position;
        return Vector3.ProjectOnPlane(pivotToHand, GetWorldRotationAxis()).normalized;
    }

    private void ApplyRotation(float angle)
    {
        transform.localRotation = _initialLocalRotation * Quaternion.AngleAxis(angle, localRotationAxis.normalized);
    }

    private void CompleteValve()
    {
        IsComplete = true;
        _currentAngle = _targetAngle;
        ApplyRotation(_targetAngle);

        beaconObject.SetActive(false);
        OilRigTaskManager.Instance.CompleteTask(OilRigTaskManager.PuzzleType.ValveTurning);

        // Force-release the player's hand and lock the interactable
        if (_activeInteractor != null && interactionManager != null)
        {
            interactionManager.SelectExit(_activeInteractor, this);
        }

        _activeInteractor = null;
        enabled = false;
        onValveCompleted?.Invoke();
    }
}