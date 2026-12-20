using System.Collections.Generic;
using UnityEngine;

public class VectorFieldManager : MonoBehaviour
{
    [Header("References")]
    public ParticleSystem flowParticles;
    public GameObject arrowPrefab;

    [Header("Grid Settings")]
    public int columns = 24;
    public int rows = 14;
    public float spacing = 0.75f;

    [Header("Simulation Settings")]
    [Tooltip("Blends current particle velocity with field velocity for smooth curves.")]
    [Range(1f, 20f)] public float steeringResponsiveness = 8f;
    public float maxSpeed = 12f;

    // Active nodes in the scene
    public List<FieldNode> nodes = new List<FieldNode>();

    private Transform[,] _arrowGrid;
    private ParticleSystem.Particle[] _particles;

    private void Start()
    {
        // Grab any FieldNodes already placed in the scene
        nodes.AddRange(FindObjectsByType<FieldNode>(FindObjectsSortMode.None));

        // Pre-allocate the particle array to avoid garbage collection spikes
        _particles = new ParticleSystem.Particle[flowParticles.main.maxParticles];

        BuildArrowGrid();
    }

    private void BuildArrowGrid()
    {
        if (arrowPrefab == null) return;

        _arrowGrid = new Transform[columns, rows];
        Vector2 startOffset = new Vector2(-(columns - 1) * spacing * 0.5f, -(rows - 1) * spacing * 0.5f);

        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                Vector2 pos = startOffset + new Vector2(x * spacing, y * spacing);
                GameObject arrow = Instantiate(arrowPrefab, pos, Quaternion.identity, transform);
                _arrowGrid[x, y] = arrow.transform;
            }
        }
    }

    private void Update()
    {
        UpdateArrowGrid();
        UpdateParticles();
    }

    // Evaluates the net vector field at any point via Superposition
    public Vector2 SampleField(Vector2 position)
    {
        Vector2 totalVelocity = Vector2.zero;

        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i] != null && nodes[i].gameObject.activeInHierarchy)
            {
                totalVelocity += nodes[i].GetForceAt(position);
            }
        }

        return Vector2.ClampMagnitude(totalVelocity, maxSpeed);
    }

    private void UpdateArrowGrid()
    {
        if (_arrowGrid == null) return;

        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                Transform arrow = _arrowGrid[x, y];
                Vector2 fieldVec = SampleField(arrow.position);

                if (fieldVec.sqrMagnitude > 0.001f)
                {
                    // Atan2 converts a (x, y) vector into an angle in radians
                    float angle = Mathf.Atan2(fieldVec.y, fieldVec.x) * Mathf.Rad2Deg;
                    arrow.rotation = Quaternion.Euler(0f, 0f, angle);
                }
            }
        }
    }

    private void UpdateParticles()
    {
        if (flowParticles == null) return;

        int aliveCount = flowParticles.GetParticles(_particles);

        for (int i = 0; i < aliveCount; i++)
        {
            Vector2 pos = _particles[i].position;
            Vector2 targetVel = SampleField(pos);
            Vector2 currentVel = _particles[i].velocity;

            // Smoothly steer the particle toward the field's velocity vector
            Vector2 newVel = Vector2.Lerp(currentVel, targetVel, steeringResponsiveness * Time.deltaTime);
            _particles[i].velocity = newVel;
        }

        // Write the modified particle velocities back into the system
        flowParticles.SetParticles(_particles, aliveCount);
    }

    // Helper method for UI buttons / mouse clicks to spawn new nodes at runtime
    public void RegisterNode(FieldNode newNode)
    {
        if (!nodes.Contains(newNode))
        {
            nodes.Add(newNode);
        }
    }
}
