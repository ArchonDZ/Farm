using System;
using System.Diagnostics;

public sealed class GameTimeService
{
	private readonly DateTime _utcStartTime;
	private readonly long _realtimeStartTimestamp;

	public DateTime UtcNow
	{
		get
		{
			double elapsedSeconds = (double)(Stopwatch.GetTimestamp() - _realtimeStartTimestamp)
				/ Stopwatch.Frequency;

			return _utcStartTime.AddSeconds(elapsedSeconds);
		}
	}

	public GameTimeService()
	{
		_utcStartTime = DateTime.UtcNow;
		_realtimeStartTimestamp = Stopwatch.GetTimestamp();
	}

	public TimeSpan GetElapsedTime(DateTime previousUtcTime)
	{
		DateTime normalizedTime = NormalizeSavedTime(previousUtcTime);
		TimeSpan elapsed = UtcNow - normalizedTime;

		return elapsed > TimeSpan.Zero
			? elapsed
			: TimeSpan.Zero;
	}

	public DateTime NormalizeSavedTime(DateTime savedTime)
	{
		if (savedTime == DateTime.MinValue || savedTime == DateTime.MaxValue)
			return DateTime.SpecifyKind(savedTime, DateTimeKind.Utc);

		if (savedTime.Kind == DateTimeKind.Utc)
			return savedTime;

		if (savedTime.Kind == DateTimeKind.Unspecified)
			savedTime = DateTime.SpecifyKind(savedTime, DateTimeKind.Local);

		return savedTime.ToUniversalTime();
	}
}
