using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Animator))]
public class HandGrabAnimator : MonoBehaviour
{
    [SerializeField] private InputActionProperty gripInput;
    private Animator animator;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        if (gripInput.action == null) return;

        float gripValue = gripInput.action.ReadValue<float>();
        animator.SetFloat("Grip", gripValue);
    }
}