using UnityEngine;

public class RuntimeStackToZero : MonoBehaviour
{
    [Tooltip("Leave empty to clone the found instance itself, or assign a specific Prefab to spawn.")]
    [SerializeField] private GameObject prefabOverride;

    private void Start()
    {
        StackAllToZero();
    }

    public void StackAllToZero()
    {
        // Find all instances of your specific asset component in the active scene
        StackableAsset[] instances = FindObjectsByType<StackableAsset>(FindObjectsSortMode.None);

        foreach (StackableAsset item in instances)
        {
            if (item.stepHeight <= 0.001f)
            {
                Debug.LogWarning($"Skipped {item.name}: stepHeight must be greater than 0.", item);
                continue;
            }

            Vector3 startPos = item.transform.position;
            if (startPos.y <= 0f) continue;

            GameObject template = prefabOverride != null ? prefabOverride : item.gameObject;
            float currentY = startPos.y - item.stepHeight;

            while (currentY >= 0f)
            {
                Vector3 spawnPos = new Vector3(startPos.x, currentY, startPos.z);
                
                GameObject clone = Instantiate(
                    template,
                    spawnPos,
                    item.transform.rotation,
                    item.transform.parent
                );

                // Remove the marker component from clones so they don't re-trigger if StackAllToZero() is called again
                if (clone.TryGetComponent(out StackableAsset cloneMarker))
                {
                    Destroy(cloneMarker);
                }

                currentY -= item.stepHeight;
            }
        }
    }
}
