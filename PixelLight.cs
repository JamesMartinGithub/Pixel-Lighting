using System;
using UnityEngine;

public class PixelLight : MonoBehaviour {

    [Range(0, 20)]
    public float range;
    [Range(0, 3)]
    public float falloff;
    public Color tint;
    [Range(0, 2)]
    public float arc;

    private void OnDrawGizmos() {
        Gizmos.color = new Color(1f, 1f, 0f, 0.5f);

        float radAngle = transform.eulerAngles.z * Mathf.Deg2Rad;
        Vector2 unitVector = new Vector2(Mathf.Cos(radAngle), Mathf.Sin(radAngle));
        unitVector *= range;
        Gizmos.DrawLine(transform.position, new Vector3(transform.position.x + unitVector.x, transform.position.y + unitVector.y, transform.position.z));

        Vector2 rightArcVector = new Vector2(Mathf.Cos(radAngle + (arc / 2) * Mathf.PI), Mathf.Sin(radAngle + (arc / 2) * Mathf.PI));
        Gizmos.DrawLine(transform.position, new Vector3(transform.position.x + rightArcVector.x, transform.position.y + rightArcVector.y, transform.position.z));

        Vector2 leftArcVector = new Vector2(Mathf.Cos(radAngle - (arc / 2) * Mathf.PI), Mathf.Sin(radAngle - (arc / 2) * Mathf.PI));
        Gizmos.DrawLine(transform.position, new Vector3(transform.position.x + leftArcVector.x, transform.position.y + leftArcVector.y, transform.position.z));
    }
}
