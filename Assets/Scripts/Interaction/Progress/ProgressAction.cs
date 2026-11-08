
using System;
using R3;
using UnityEngine;

public class ProgressAction : IDisposable
{
	private readonly Subject<float> _progress = new();
	private readonly Subject<Unit> _completed = new();
	private readonly Subject<Unit> _cancelled = new();

	private IDisposable _updateSubscription;

	public Observable<float> Progress => _progress;
	public Observable<Unit> Completed => _completed;
	public Observable<Unit> Cancelled => _cancelled;

	public bool IsRunning { get; private set; }
	public float CurrentProgress { get; private set; }

	public void Start(float duration, bool unscaledTime = false)
	{
		Cancel();

		if (duration <= 0f)
		{
			CurrentProgress = 1f;
			_progress.OnNext(1f);
			_completed.OnNext(Unit.Default);
			return;
		}

		float elapsed = 0f;

		IsRunning = true;
		CurrentProgress = 0f;

		_progress.OnNext(0f);

		_updateSubscription = Observable.EveryUpdate()
			.Subscribe(_ =>
			{
				if (!IsRunning)
					return;

				elapsed += unscaledTime
					? Time.unscaledDeltaTime
					: Time.deltaTime;

				CurrentProgress = Mathf.Clamp01(elapsed / duration);

				_progress.OnNext(CurrentProgress);

				if (CurrentProgress >= 1f)
				{
					Complete();
				}
			});
	}

	private void Complete()
	{
		if (!IsRunning)
			return;

		IsRunning = false;

		_updateSubscription?.Dispose();
		_updateSubscription = null;

		_completed.OnNext(Unit.Default);
	}

	public void Cancel()
	{
		if (!IsRunning)
			return;

		IsRunning = false;

		_updateSubscription?.Dispose();
		_updateSubscription = null;

		CurrentProgress = 0f;

		_cancelled.OnNext(Unit.Default);
	}

	public void Dispose()
	{
		Cancel();

		_progress.Dispose();
		_completed.Dispose();
		_cancelled.Dispose();
	}
}
