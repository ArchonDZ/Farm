using System;
using UnityEngine;

public struct ResourceFlyRequest
{
	public Sprite Sprite;
	public Transform Source;
	public Transform Target;
	public Camera WorldCamera;
	public int Count;
	public Action OnComplete;

	public ResourceFlyRequest(
		Sprite sprite,
		Transform source,
		Transform target,
		int count = 1,
		Camera worldCamera = null,
		Action onComplete = null)
	{
		Sprite = sprite;
		Source = source;
		Target = target;
		Count = count;
		WorldCamera = worldCamera;
		OnComplete = onComplete;
	}
}
