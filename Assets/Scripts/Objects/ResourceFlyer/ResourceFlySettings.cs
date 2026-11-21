using UnityEngine;

[CreateAssetMenu(menuName = "VFX/Resource Fly Settings", fileName = "ResourceFlySettings")]
public class ResourceFlySettings : ScriptableObject
{
	[Header("Timing")]
	[Min(0.05f)] public float duration = 0.65f;
	[Min(0f)] public float startDelayPerItem = 0.06f;
	[Min(0f)] public float randomDelay = 0.035f;

	[Header("Trajectory (UI local units / pixels on Overlay Canvas)")]
	[Min(0f)] public float arcHeight = 120f;
	[Min(0f)] public float sidewaysSpread = 45f;
	[Min(0f)] public float startScatter = 14f;
	[Min(0f)] public float hopHeight = 18f;

	[Header("Rotation")]
	public Vector2 rotationDegrees = new(-180f, 180f);

	[Header("Scale")]
	[Min(0.01f)] public float startScale = 0.85f;
	[Min(0.01f)] public float peakScale = 1.12f;
	[Min(0.01f)] public float endScale = 0.45f;

	[Header("Pool")]
	[Min(1)] public int initialPoolSize = 6;
	[Min(1)] public int maxPoolSize = 24;

	[Header("Visual")]
	[Range(0f, 1f)] public float fadeOutStart = 0.78f;
}
