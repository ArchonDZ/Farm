using UnityEngine;

[CreateAssetMenu(fileName = "SoilConfig", menuName = "Farm/Soil Config")]
public class SoilConfig : ScriptableObject
{
	[Header("Drying")]
	[SerializeField, Min(0f)] private float _baseDryingRate = 0.05f;

	[Header("Moisture Thresholds")]
	[SerializeField, Range(0f, 1f)] private float _dryThreshold = 0.3f;
	[SerializeField, Range(0f, 1f)] private float _wetThreshold = 0.7f;

	[Header("Dry Soil Removal")]
	[SerializeField, Min(0f)] private float _drySoilRemovalDelayMinutes = 10f;

	[Header("Update")]
	[SerializeField, Min(0.1f)] private float _checkInterval = 2f;

	public float BaseDryingRate => _baseDryingRate;
	public float DryThreshold => _dryThreshold;
	public float WetThreshold => _wetThreshold;
	public float CheckInterval => _checkInterval;
	public float DrySoilRemovalDelayMinutes => _drySoilRemovalDelayMinutes;

	private void OnValidate()
	{
		_baseDryingRate = Mathf.Max(0f, _baseDryingRate);
		_dryThreshold = Mathf.Clamp01(_dryThreshold);
		_wetThreshold = Mathf.Clamp(_wetThreshold, _dryThreshold + 0.01f, 1f);
		_drySoilRemovalDelayMinutes = Mathf.Max(0f, _drySoilRemovalDelayMinutes);
		_checkInterval = Mathf.Max(0.1f, _checkInterval);
	}
}
