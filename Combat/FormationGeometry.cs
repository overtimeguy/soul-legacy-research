using UnityEngine;
using UnityEngine.AI;

// Adapted from MonsterFormation. The caller filters and expands candidate slots.
public static class FormationGeometry
{
    public static Vector3 SlotPosition(Vector3 anchor, Vector2Int slot, float spacing)
    {
        return anchor + new Vector3(slot.x + slot.y * 0.5f, 0f, slot.y * 0.8660254f) * spacing;
    }

    // Call once for each actor/slot pair to build the distance matrix.
    // Reuse the supplied path. This standalone example uses the corners array.
    public static float PathLength(NavMeshAgent agent, Vector3 position, Vector3 target, NavMeshPath path)
    {
        var filter = new NavMeshQueryFilter {
            agentTypeID = agent.agentTypeID, areaMask = agent.areaMask
        };
        if (!NavMesh.SamplePosition(position, out NavMeshHit start, Mathf.Max(0.1f, agent.radius), filter) ||
            !NavMesh.SamplePosition(target, out NavMeshHit end, 0.05f, filter))
            return float.PositiveInfinity;

        Vector3 offset = end.position - target;
        if (offset.x * offset.x + offset.z * offset.z > 0.0025f ||
            !NavMesh.CalculatePath(start.position, end.position, filter, path) ||
            path.status != NavMeshPathStatus.PathComplete)
            return float.PositiveInfinity;

        Vector3[] corners = path.corners;
        float length = Vector3.Distance(position, start.position);
        for (int i = 1; i < corners.Length; i++)
            length += Vector3.Distance(corners[i - 1], corners[i]);
        return length + Vector3.Distance(end.position, target);
    }
}
