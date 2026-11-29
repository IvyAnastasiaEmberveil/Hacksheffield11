using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class ClipboardSummoner : MonoBehaviour
{
    [Header("XR References")]
    [SerializeField] private XRInteractionManager interactionManager;
    [SerializeField] private XRBaseInteractor rightHandInteractor;
    [SerializeField] private XRGrabInteractable clipboardInteractable;

    [Header("Input")]
    [SerializeField]
    private InputActionProperty aButtonAction = new InputActionProperty(
        new InputAction("AButton", type: InputActionType.Button, binding: "<XRController>{RightHand}/primaryButton")
    );

    private Rigidbody clipboardRb;

    private void Awake()
    {
        clipboardRb = clipboardInteractable.GetComponent<Rigidbody>();
    }

    private void OnEnable()
    {
        aButtonAction.action.Enable();
        aButtonAction.action.performed += OnSummonPressed;
    }

    private void OnDisable()
    {
        aButtonAction.action.performed -= OnSummonPressed;
    }


    private void OnSummonPressed(InputAction.CallbackContext context)
    {
        // If already holding it, do nothing (or optionally release it)
        if (clipboardInteractable.isSelected) return;

        // Reset physics momentum so it doesn't fly out of the hand
        if (clipboardRb != null)
        {
            clipboardRb.linearVelocity = Vector3.zero;
            clipboardRb.angularVelocity = Vector3.zero;
        }

        // Teleport clipboard to the hand's attach point
        Transform attachTransform = rightHandInteractor.GetAttachTransform(clipboardInteractable);
        clipboardInteractable.transform.SetPositionAndRotation(attachTransform.position, attachTransform.rotation);

        // Force the hand to grab it
        interactionManager.SelectEnter(
            (IXRSelectInteractor)rightHandInteractor, 
            (IXRSelectInteractable)clipboardInteractable
        );
    }
}
