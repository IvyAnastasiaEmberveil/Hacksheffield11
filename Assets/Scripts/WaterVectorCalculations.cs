using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ClipmapOceanMesh : MonoBehaviour
{
    [Header("Tracking")]
    [Tooltip("The target to center the clipmap around (usually the Main Camera or Player). If unassigned, uses Camera.main.")]
    public Transform target;

    [Header("Clipmap Topology")]
    [Tooltip("Cells across each ring. Must be a multiple of 8 (e.g., 24, 32, 48, 64).")]
    [Range(16, 256)]
    public int gridSize = 32;

    [Tooltip("Number of concentric levels (Level 0 = center patch, Level 1+ = hollow rings).")]
    [Range(2, 50)]
    public int ringCount = 6;

    [Tooltip("World-space width (in meters) of a single cell in the center patch.")]
    [Min(0.05f)]
    public float baseCellSize = 0.25f;

    private Mesh _mesh;

    private void OnEnable()
    {
        GenerateMesh();
    }

    private void LateUpdate()
    {
        UpdateCenterPosition();
    }

    private void OnValidate()
    {
        // Enforce multiple of 8 so inner holes and 2x2 stitched blocks align cleanly
        gridSize = Mathf.Max(16, Mathf.RoundToInt(gridSize / 8f) * 8);
        GenerateMesh();
    }

    private void UpdateCenterPosition()
    {
        if (target == null)
        {
            if (Camera.main != null)
                target = Camera.main.transform;
            else
                return;
        }

        // Snap the position to the base cell size grid to prevent vertex shimmering
        Vector3 targetPos = target.position;
        float snapSize = baseCellSize;

        float snappedX = Mathf.Floor(targetPos.x / snapSize) * snapSize;
        float snappedZ = Mathf.Floor(targetPos.z / snapSize) * snapSize;

        // Keep the ocean at a fixed height (or follow target's Y if desired)
        transform.position = new Vector3(snappedX, transform.position.y, snappedZ);
    }

    public void GenerateMesh()
    {
        if (_mesh == null)
        {
            _mesh = new Mesh { name = "VR_Clipmap_Ocean" };
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }
        else
        {
            _mesh.Clear();
        }

        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();

        int halfN = gridSize / 2;
        int quarterN = gridSize / 4;
        int halfBlocks = quarterN;          // Macro-blocks from center to outer edge
        int holeHalfBlocks = quarterN / 2;  // Macro-blocks from center to inner hole edge

        for (int ring = 0; ring < ringCount; ring++)
        {
            float step = baseCellSize * (1 << ring);
            float normalizedRing = ringCount > 1 ? (float)ring / (ringCount - 1) : 0f;
            bool stitchOuterEdges = ring < ringCount - 1;

            int baseVertexIndex = vertices.Count;
            int rowStride = gridSize + 1;

            // 1. Generate (gridSize + 1) x (gridSize + 1) grid vertices for this level
            for (int iz = -halfN; iz <= halfN; iz++)
            {
                for (int ix = -halfN; ix <= halfN; ix++)
                {
                    vertices.Add(new Vector3(ix * step, 0f, iz * step));
                    normals.Add(Vector3.up);
                    uvs.Add(new Vector2(step, normalizedRing));
                }
            }

            // Local helper to map grid coordinates [-halfN, +halfN] to vertex index
            int GetVert(int ix, int iz)
            {
                return baseVertexIndex + (iz + halfN) * rowStride + (ix + halfN);
            }

            // 2. Triangulate in 2x2 macro-blocks for clean T-junction stitching
            for (int bz = -halfBlocks; bz < halfBlocks; bz++)
            {
                for (int bx = -halfBlocks; bx < halfBlocks; bx++)
                {
                    // Hollow out the center for outer rings (ring >= 1)
                    if (ring > 0 &&
                        bx >= -holeHalfBlocks && bx < holeHalfBlocks &&
                        bz >= -holeHalfBlocks && bz < holeHalfBlocks)
                    {
                        continue;
                    }

                    int x0 = bx * 2;
                    int z0 = bz * 2;

                    int bl = GetVert(x0, z0);
                    int bm = GetVert(x0 + 1, z0);
                    int br = GetVert(x0 + 2, z0);

                    int ml = GetVert(x0, z0 + 1);
                    int c  = GetVert(x0 + 1, z0 + 1);
                    int mr = GetVert(x0 + 2, z0 + 1);

                    int tl = GetVert(x0, z0 + 2);
                    int tm = GetVert(x0 + 1, z0 + 2);
                    int tr = GetVert(x0 + 2, z0 + 2);

                    bool stitchLeft   = stitchOuterEdges && (bx == -halfBlocks);
                    bool stitchRight  = stitchOuterEdges && (bx == halfBlocks - 1);
                    bool stitchBottom = stitchOuterEdges && (bz == -halfBlocks);
                    bool stitchTop    = stitchOuterEdges && (bz == halfBlocks - 1);

                    // Top edge fan (clockwise in XZ = +Y normal in Unity)
                    if (stitchTop)
                    {
                        AddTri(triangles, c, tl, tr);
                    }
                    else
                    {
                        AddTri(triangles, c, tl, tm);
                        AddTri(triangles, c, tm, tr);
                    }

                    // Right edge fan
                    if (stitchRight)
                    {
                        AddTri(triangles, c, tr, br);
                    }
                    else
                    {
                        AddTri(triangles, c, tr, mr);
                        AddTri(triangles, c, mr, br);
                    }

                    // Bottom edge fan
                    if (stitchBottom)
                    {
                        AddTri(triangles, c, br, bl);
                    }
                    else
                    {
                        AddTri(triangles, c, br, bm);
                        AddTri(triangles, c, bm, bl);
                    }

                    // Left edge fan
                    if (stitchLeft)
                    {
                        AddTri(triangles, c, bl, tl);
                    }
                    else
                    {
                        AddTri(triangles, c, bl, ml);
                        AddTri(triangles, c, ml, tl);
                    }
                }
            }
        }

        if (vertices.Count > 65535)
            _mesh.indexFormat = IndexFormat.UInt32;

        _mesh.SetVertices(vertices);
        _mesh.SetNormals(normals);
        _mesh.SetUVs(0, uvs);
        _mesh.SetTriangles(triangles, 0);

        // Expand vertical bounds so Unity doesn't frustum-cull tall displaced waves
        float maxRadius = halfN * baseCellSize * (1 << (ringCount - 1));
        _mesh.bounds = new Bounds(Vector3.zero, new Vector3(maxRadius * 2f, 50f, maxRadius * 2f));
    }

    private static void AddTri(List<int> tris, int a, int b, int c)
    {
        tris.Add(a);
        tris.Add(b);
        tris.Add(c);
    }
}