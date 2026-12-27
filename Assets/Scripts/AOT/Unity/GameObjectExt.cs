using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// GameObject / Transform 常用扩展
/// </summary>
public static class GameObjectExt
{
    private static readonly List<TrailRenderer> s_TrailRenderers = new List<TrailRenderer>();

    public static void SetTransform(this Transform transform, Vector3 pos, Quaternion quaternion, Vector3 scale)
    {
        transform.SetPositionAndRotation(pos, quaternion);
        transform.localScale = scale;
    }

    public static void SetLocalTransform(this Transform transform, Vector3 pos, Quaternion quaternion, Vector3 scale)
    {
        transform.SetLocalPositionAndRotation(pos, quaternion);
        transform.localScale = scale;
    }

    public static bool IsValid(this NavMeshAgent navMeshAgent)
    {
        return navMeshAgent != null && navMeshAgent.isActiveAndEnabled;
    }

    public static void ClearTrail(this GameObject gameObject)
    {
        gameObject.GetComponentsInChildren(s_TrailRenderers);
        for (var index = 0; index < s_TrailRenderers.Count; index++)
        {
            s_TrailRenderers[index].Clear();
        }
        s_TrailRenderers.Clear();
    }

    public static void UnLink(this GameObject gameObject)
    {
        gameObject.transform.SetParent(null, false);
        gameObject.SetActive(false);
    }

    public static int GetSeq(this GameObject go)
    {
        return go.GetInstanceID();
    }

    public static void SetActiveWrap(this GameObject go, bool flag)
    {
        if (go != null)
        {
            go.SetActive(flag);
        }
    }

    public static void DestroyWrap(this GameObject go)
    {
        if (go != null)
        {
            Object.Destroy(go);
        }
    }

    public static GameObject InstantiateWrap(GameObject go, Vector3 pos, Quaternion rotation)
    {
        if (go != null)
        {
            return Object.Instantiate(go, pos, rotation);
        }
        return null;
    }

    public static GameObject InstantiateWrap(GameObject go)
    {
        if (go != null)
        {
            return Object.Instantiate(go);
        }
        return null;
    }
}
