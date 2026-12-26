using UnityEngine;

public readonly struct SoilChangedEvent
{
	public Vector3Int Position { get; }
	public float Moisture { get; }
	public SoilState State { get; }
	public bool IsThirsty { get; }
	public bool Exists { get; }

	public SoilChangedEvent(
		Vector3Int position,
		float moisture,
		SoilState state,
		bool isThirsty,
		bool exists = true)
	{
		Position = position;
		Moisture = moisture;
		State = state;
		IsThirsty = isThirsty;
		Exists = exists;
	}
}
