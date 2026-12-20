using UnityEngine;

public class FieldNode : MonoBehaviour
{
    public enum NodeType { Source, Sink, Vortex, Wind }

    [Header("Node Settings")]
    public NodeType type = NodeType.Source;

    [Tooltip("Positive = Outward / Counter-Clockwise. Negative = Inward / Clockwise.")]
    public float strength = 5f;

    [Tooltip("Prevents division by zero and infinite speeds at the center.")]
    public float softening = 0.5f;

    [Tooltip("Used only when Type is set to Wind.")]
    public Vector2 windDirection = Vector2.right;

    // Calculates the velocity vector this specific node contributes at worldPosition
    public Vector2 GetForceAt(Vector2 worldPosition)
    {
        if (type == NodeType.Wind)
        {
            return windDirection.normalized * strength;
        }

        // Vector pointing FROM the node TO the particle/arrow
        Vector2 r = worldPosition - (Vector2)transform.position;
        float distance = r.magnitude;

        // Prevent NaN errors if right on top of the node
        if (distance < 0.001f) return Vector2.zero;

        // Unit vector pointing away from the node
        Vector2 rHat = r / distance;

        // Inverse falloff with softening
        float magnitude = strength / (distance + softening);

        switch (type)
        {
            case NodeType.Source:
                return rHat * magnitude;

            case NodeType.Sink:
                return -rHat * Mathf.Abs(magnitude); // Always pulls inward

            case NodeType.Vortex:
                // 90-degree counter-clockwise perpendicular vector: (-y, x)
                Vector2 tangent = new Vector2(-rHat.y, rHat.x);
                return tangent * magnitude;

            default:
                return Vector2.zero;
        }
    }

    // Draws a helpful ring in the Scene view so you can see where nodes are
    private void OnDrawGizmos()
    {
        Gizmos.color = type switch
        {
            NodeType.Source => Color.green,
            NodeType.Sink => Color.red,
            NodeType.Vortex => Color.cyan,
            NodeType.Wind => Color.yellow,
            _ => Color.white
        };
        Gizmos.DrawWireSphere(transform.position, 0.35f);
    }
}
