using UnityEngine;

/// <summary>
/// 常用数学辅助方法
/// </summary>
public static class MathHelper
{
    public static Vector2 GetNavPoint(Vector2 owner, Vector2 target, float e, float offsetRadius)
    {
        var dir = target - owner;
        var len = dir.magnitude;
        if (len < offsetRadius)
        {
            return target;
        }
        return owner + dir.normalized * offsetRadius;
    }

    public static Vector2 OnsideUnitCircleRandom(float radius)
    {
        float angle = Random.Range(0f, 360f);
        float angleRad = angle * Mathf.Deg2Rad;
        float x = radius * Mathf.Cos(angleRad);
        float y = radius * Mathf.Sin(angleRad);
        return new Vector2(x, y);
    }

    public static Vector2 RotateVector2(Vector2 vector, float angleDegrees)
    {
        float angleRadians = angleDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(angleRadians);
        float sin = Mathf.Sin(angleRadians);

        return new Vector2(
            vector.x * cos - vector.y * sin,
            vector.x * sin + vector.y * cos
        );
    }

    public static Vector2 RotatePointAroundPivot(Vector2 point, Vector2 pivot, float angleDegrees)
    {
        float angleRadians = angleDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(angleRadians);
        float sin = Mathf.Sin(angleRadians);

        Vector2 direction = point - pivot;
        if (direction.sqrMagnitude < 0.0001f)
        {
            return pivot + new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
        }

        Vector2 rotatedDirection = new Vector2(
            direction.x * cos - direction.y * sin,
            direction.x * sin + direction.y * cos
        );
        return pivot + rotatedDirection;
    }
}
