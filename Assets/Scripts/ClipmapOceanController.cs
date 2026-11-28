using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(ClipmapOceanMesh))]
public class ClipmapOceanController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Assign your XR Main Camera. Falls back to Camera.main if left empty.")]
    public Transform vrCamera;

    [Header("Ocean Level")]
    public float waterLevel = 0f;

    private ClipmapOceanMesh _clipmapMesh;

    private static readonly int OceanCameraXZId = Shader.PropertyToID("_OceanCameraXZ");
    private static readonly int SnapStepId      = Shader.PropertyToID("_SnapStep");
    private static readonly int WaterLevelId    = Shader.PropertyToID("_WaterLevel");

    private void OnEnable()
    {
        _clipmapMesh = GetComponent<ClipmapOceanMesh>();
    }

    private void LateUpdate()
    {
        if (vrCamera == null && Camera.main != null)
            vrCamera = Camera.main.transform;

        Vector3 camPos = vrCamera != null ? vrCamera.position : Vector3.zero;

        // Calculate coarsest ring cell size so snapping keeps all rings seam-free
        float coarsestStep = _clipmapMesh.baseCellSize * (1 << (_clipmapMesh.ringCount - 1));

        Shader.SetGlobalVector(OceanCameraXZId, new Vector2(camPos.x, camPos.z));
        Shader.SetGlobalFloat(SnapStepId, coarsestStep);
        Shader.SetGlobalFloat(WaterLevelId, waterLevel);
    }
}