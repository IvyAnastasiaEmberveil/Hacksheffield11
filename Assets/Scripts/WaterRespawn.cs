using UnityEngine;

public class WaterRespawn : MonoBehaviour
{
    [Tooltip("Drag your XR Origin / VR Player root object here")]
    public Transform playerRig;
    
    [Tooltip("Optional: Drag an empty GameObject here for a custom spawn point. If left empty, it uses where the player started.")]
    public Transform customSpawnPoint;

    private Vector3 startPosition;
    private Quaternion startRotation;

    void Start()
    {
        // Record the starting position and rotation if no custom spawn point is set
        if (customSpawnPoint != null)
        {
            startPosition = customSpawnPoint.position;
            startRotation = customSpawnPoint.rotation;
        }
        else if (playerRig != null)
        {
            startPosition = playerRig.position;
            startRotation = playerRig.rotation;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Check if the object entering the water belongs to the player
        if (other.CompareTag("Player") || (playerRig != null && other.transform.IsChildOf(playerRig)))
        {
            RespawnPlayer();
        }
    }

    private void RespawnPlayer()
    {
        if (playerRig == null) return;

        // 1. Disable CharacterController temporarily (otherwise it blocks transform.position changes)
        CharacterController cc = playerRig.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        // 2. Reset Rigidbody velocity if your VR rig uses physics-based movement
        Rigidbody rb = playerRig.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero; // Use rb.velocity if on Unity 2022 or older
            rb.angularVelocity = Vector3.zero;
        }

        // 3. Move the player back to the start
        playerRig.position = startPosition;
        playerRig.rotation = startRotation;

        // 4. Re-enable CharacterController
        if (cc != null) cc.enabled = true;
    }
}
