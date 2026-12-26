using System;
using UnityEngine;

[Serializable]
public class SoilData
{
	[SerializeField] private int _positionX;
	[SerializeField] private int _positionY;
	[SerializeField] private int _positionZ;
	[SerializeField, Range(0f, 1f)] private float _moisture;
	[SerializeField] private float _dryingRate;
	[SerializeField] private long _lastUpdateTimeTicks;
	[SerializeField] private long _drySinceTimeTicks;

	public Vector3Int Position => new Vector3Int(_positionX, _positionY, _positionZ);
	public float Moisture => _moisture;
	public float DryingRate => _dryingRate;
	public bool HasDryTimer => _drySinceTimeTicks > 0;
	public DateTime DrySinceTime => HasDryTimer
		? new DateTime(_drySinceTimeTicks, DateTimeKind.Utc)
		: DateTime.MinValue;

	public DateTime LastUpdateTime => new DateTime(
		_lastUpdateTimeTicks,
		DateTimeKind.Utc);

	public SoilData(
		Vector3Int position,
		float moisture,
		float dryingRate,
		DateTime updateTime)
	{
		_positionX = position.x;
		_positionY = position.y;
		_positionZ = position.z;
		Update(moisture, dryingRate, updateTime);
	}

	public void Update(
		float moisture,
		float dryingRate,
		DateTime updateTime)
	{
		_moisture = Mathf.Clamp01(moisture);
		_dryingRate = Mathf.Max(0f, dryingRate);
		_lastUpdateTimeTicks = updateTime.ToUniversalTime().Ticks;
	}

	public void StartDryTimer(DateTime startTime)
	{
		if (HasDryTimer)
			return;

		_drySinceTimeTicks = startTime.ToUniversalTime().Ticks;
	}

	public void ResetDryTimer()
	{
		_drySinceTimeTicks = 0;
	}
}
