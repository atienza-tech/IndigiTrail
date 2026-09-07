using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public sealed class BagoboTerrainLayoutMarker : MonoBehaviour
{
    [SerializeField] private string markerLabel = "Bagobo Layout Marker";
    [SerializeField] private Color markerColor = new Color(0.96f, 0.72f, 0.18f, 1f);
    [SerializeField, Min(0.25f)] private float markerRadius = 2f;

    public void Configure(string label, Color color, float radius)
    {
        markerLabel = label;
        markerColor = color;
        markerRadius = Mathf.Max(0.25f, radius);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = markerColor;
        Gizmos.DrawWireSphere(transform.position, markerRadius);
        Gizmos.DrawLine(
            transform.position,
            transform.position + Vector3.up * Mathf.Max(2f, markerRadius));

#if UNITY_EDITOR
        Handles.color = markerColor;
        Handles.Label(
            transform.position + Vector3.up * Mathf.Max(2.2f, markerRadius + 0.4f),
            markerLabel,
            EditorStyles.boldLabel);
#endif
    }
}
