using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BayatGames.SaveGameFree;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using Zenject;

public class SoilSystem : IInitializable, IDisposable
{
	private const string SaveKey = "save_soil.dat";

	private readonly SoilConfig _config;
	private readonly GameTimeService _gameTimeService;
	private readonly Subject<SoilChangedEvent> _soilChanged = new();
	private readonly Dictionary<Vector3Int, SoilData> _soilData = new();
	private readonly Dictionary<Vector3Int, PlantSoilSettings> _plantSettings = new();
	private readonly Dictionary<Vector3Int, SoilChangedEvent> _lastPublishedStates = new();

	private List<SoilData> _soilDataList = new();
	private CancellationTokenSource _cancellationTokenSource;
	private bool _isPlantRestoreComplete;

	public Observable<SoilChangedEvent> OnSoilChanged => _soilChanged;

	public SoilSystem(SoilConfig config, GameTimeService gameTimeService)
	{
		_config = config;
		_gameTimeService = gameTimeService;
	}

	public void Initialize()
	{
		Load();
		BuildDictionary();

		_cancellationTokenSource = new CancellationTokenSource();
		CheckSoilAsync(_cancellationTokenSource.Token).Forget();
	}

	public void Dispose()
	{
		_cancellationTokenSource?.Cancel();
		_cancellationTokenSource?.Dispose();
		_cancellationTokenSource = null;

		RefreshAndSave();
		_soilChanged.Dispose();
	}

	public bool HasCell(Vector3Int position) => _soilData.ContainsKey(position);

	public void CompletePlantRestore()
	{
		if (_isPlantRestoreComplete)
			return;

		_isPlantRestoreComplete = true;
		RefreshSoils();
	}

	public bool HasPlant(Vector3Int position) => _plantSettings.ContainsKey(position);

	public float GetMoisture(Vector3Int position)
	{
		return _soilData.TryGetValue(position, out SoilData soilData)
			? CalculateMoisture(soilData, _gameTimeService.UtcNow)
			: 0f;
	}

	public SoilState GetState(Vector3Int position)
	{
		return CalculateState(GetMoisture(position));
	}

	public SoilChangedEvent GetPlantState(Vector3Int position)
	{
		float moisture = GetMoisture(position);
		bool isThirsty = _plantSettings.TryGetValue(position, out PlantSoilSettings settings)
			&& settings.ConsumptionMultiplier > 0f
			&& moisture <= settings.ThirstThreshold;

		return new SoilChangedEvent(position, moisture, CalculateState(moisture), isThirsty);
	}

	public bool Water(Vector3Int position)
	{
		if (!_soilData.TryGetValue(position, out SoilData soilData))
			return false;

		soilData.Update(1f, soilData.DryingRate, _gameTimeService.UtcNow);
		soilData.ResetDryTimer();
		Save();
		Publish(position, 1f);
		return true;
	}

	public bool RegisterPlant(
		Vector3Int position,
		float consumptionMultiplier,
		float thirstThreshold,
		out SoilChangedEvent soilState)
	{
		soilState = default;

		if (!_soilData.TryGetValue(position, out SoilData soilData))
			return false;

		DateTime currentTime = _gameTimeService.UtcNow;
		float moisture = CalculateMoisture(soilData, currentTime);
		var settings = new PlantSoilSettings(
			Mathf.Max(0f, consumptionMultiplier),
			Mathf.Clamp01(thirstThreshold));

		float newDryingRate = _config.BaseDryingRate * settings.ConsumptionMultiplier;
		soilData.Update(moisture, newDryingRate, currentTime);
		soilData.ResetDryTimer();
		_plantSettings[position] = settings;

		Save();
		Publish(position, moisture);
		soilState = GetPlantState(position);
		return true;
	}

	public void UpdatePlantConsumption(
		Vector3Int position,
		float consumptionMultiplier,
		float thirstThreshold)
	{
		if (!_soilData.TryGetValue(position, out SoilData soilData)
			|| !_plantSettings.ContainsKey(position))
		{
			return;
		}

		DateTime now = _gameTimeService.UtcNow;
		float moisture = CalculateMoisture(soilData, now);
		var settings = new PlantSoilSettings(
			Mathf.Max(0f, consumptionMultiplier),
			Mathf.Clamp01(thirstThreshold));

		soilData.Update(
			moisture,
			_config.BaseDryingRate * settings.ConsumptionMultiplier,
			now);
		soilData.ResetDryTimer();

		_plantSettings[position] = settings;
		Save();
		Publish(position, moisture);
	}

	public void UnregisterPlant(Vector3Int position)
	{
		if (!_plantSettings.Remove(position)
			|| !_soilData.TryGetValue(position, out SoilData soilData))
		{
			return;
		}

		DateTime now = _gameTimeService.UtcNow;
		float moisture = CalculateMoisture(soilData, now);

		if (moisture <= 0f)
		{
			soilData.Update(0f, _config.BaseDryingRate, now);
			soilData.StartDryTimer(now);
			Save();
			Publish(position, 0f);
			return;
		}

		soilData.Update(moisture, _config.BaseDryingRate, now);
		soilData.ResetDryTimer();
		Save();
		Publish(position, moisture);
	}

	public IEnumerable<SoilChangedEvent> GetAllStates()
	{
		foreach (Vector3Int position in _soilData.Keys.ToArray())
			yield return GetPlantState(position);
	}

	public void CreateCell(Vector3Int position)
	{
		if (_soilData.ContainsKey(position))
			return;

		var soilData = new SoilData(position, 0.5f, _config.BaseDryingRate, _gameTimeService.UtcNow);
		_soilData.Add(position, soilData);
		_soilDataList.Add(soilData);

		Save();
		Publish(position, soilData.Moisture);
	}

	public void RemoveCell(Vector3Int position)
	{
		if (_plantSettings.ContainsKey(position)
			|| !_soilData.TryGetValue(position, out SoilData soilData))
		{
			return;
		}

		RemoveCellInternal(position, soilData);
	}

	private void RemoveCellInternal(Vector3Int position, SoilData soilData)
	{
		_soilData.Remove(position);
		_soilDataList.Remove(soilData);
		_lastPublishedStates.Remove(position);
		Save();
		_soilChanged.OnNext(new SoilChangedEvent(
			position,
			0f,
			SoilState.Dry,
			false,
			false));
	}

	private void Load()
	{
		_soilDataList = SaveGame.Load<List<SoilData>>(SaveKey)
			?? new List<SoilData>();
	}

	private void BuildDictionary()
	{
		_soilData.Clear();

		foreach (SoilData soilData in _soilDataList)
		{
			if (soilData == null || _soilData.ContainsKey(soilData.Position))
				continue;

			_soilData.Add(soilData.Position, soilData);
		}

		_soilDataList = _soilData.Values.ToList();
	}

	private float CalculateMoisture(SoilData soilData, DateTime currentTime)
	{
		double elapsedMinutes = (currentTime - soilData.LastUpdateTime).TotalMinutes;
		if (elapsedMinutes <= 0d)
			return soilData.Moisture;

		float moistureLoss = (float)elapsedMinutes * soilData.DryingRate;
		return Mathf.Clamp01(soilData.Moisture - moistureLoss);
	}

	private SoilState CalculateState(float moisture)
	{
		if (moisture <= _config.DryThreshold)
			return SoilState.Dry;

		return moisture >= _config.WetThreshold
			? SoilState.Wet
			: SoilState.Moist;
	}

	private void Publish(Vector3Int position, float moisture)
	{
		bool isThirsty = _plantSettings.TryGetValue(position, out PlantSoilSettings settings)
			&& settings.ConsumptionMultiplier > 0f
			&& moisture <= settings.ThirstThreshold;

		var soilEvent = new SoilChangedEvent(
			position,
			moisture,
			CalculateState(moisture),
			isThirsty);

		_lastPublishedStates[position] = soilEvent;
		_soilChanged.OnNext(soilEvent);
	}

	private void PublishIfChanged(Vector3Int position, float moisture)
	{
		bool isThirsty = _plantSettings.TryGetValue(position, out PlantSoilSettings settings)
			&& settings.ConsumptionMultiplier > 0f
			&& moisture <= settings.ThirstThreshold;

		var soilEvent = new SoilChangedEvent(
			position,
			moisture,
			CalculateState(moisture),
			isThirsty);

		if (_lastPublishedStates.TryGetValue(position, out SoilChangedEvent previous)
			&& previous.State == soilEvent.State
			&& previous.IsThirsty == soilEvent.IsThirsty)
		{
			return;
		}

		_lastPublishedStates[position] = soilEvent;
		_soilChanged.OnNext(soilEvent);
	}

	private async UniTask CheckSoilAsync(CancellationToken cancellationToken)
	{
		try
		{
			while (!cancellationToken.IsCancellationRequested)
			{
				await UniTask.Delay(
					TimeSpan.FromSeconds(_config.CheckInterval),
					DelayType.Realtime,
					cancellationToken: cancellationToken);

				RefreshSoils();
			}
		}
		catch (OperationCanceledException)
		{
			// Cancellation is expected when the system is disposed.
		}
	}

	private void RefreshSoils()
	{
		DateTime now = _gameTimeService.UtcNow;
		bool hasChanges = false;

		foreach (KeyValuePair<Vector3Int, SoilData> pair in _soilData.ToArray())
		{
			SoilData soilData = pair.Value;
			bool hasPlant = _plantSettings.ContainsKey(pair.Key);
			float moisture = CalculateMoisture(soilData, now);

			if (hasPlant)
			{
				if (soilData.HasDryTimer)
				{
					soilData.ResetDryTimer();
					hasChanges = true;
				}

				if (moisture <= 0f && soilData.Moisture > 0f)
				{
					soilData.Update(0f, soilData.DryingRate, now);
					hasChanges = true;
				}
			}
			else if (moisture <= 0f)
			{
				// Preserve the actual moment when moisture reached zero, not the login time.
				DateTime drySince = soilData.HasDryTimer
					? soilData.DrySinceTime
					: CalculateDrySinceTime(soilData, now);

				if (soilData.Moisture > 0f || soilData.LastUpdateTime != drySince)
				{
					soilData.Update(0f, soilData.DryingRate, drySince);
					hasChanges = true;
				}

				if (!soilData.HasDryTimer)
				{
					soilData.StartDryTimer(drySince);
					hasChanges = true;
				}

				if (_isPlantRestoreComplete
					&& (now - soilData.DrySinceTime).TotalMinutes >= _config.DrySoilRemovalDelayMinutes)
				{
					RemoveCellInternal(pair.Key, soilData);
					continue;
				}
			}

			PublishIfChanged(pair.Key, moisture);
		}

		if (hasChanges)
			Save();
	}

	private DateTime CalculateDrySinceTime(SoilData soilData, DateTime now)
	{
		if (soilData.Moisture <= 0f || soilData.DryingRate <= 0f)
			return soilData.LastUpdateTime;

		double minutesToDry = soilData.Moisture / soilData.DryingRate;
		DateTime drySince = soilData.LastUpdateTime.AddMinutes(minutesToDry);
		return drySince > now ? now : drySince;
	}

	private void RefreshAndSave()
	{
		DateTime now = _gameTimeService.UtcNow;

		foreach (KeyValuePair<Vector3Int, SoilData> pair in _soilData)
		{
			float moisture = CalculateMoisture(pair.Value, now);
			pair.Value.Update(moisture, pair.Value.DryingRate, now);

			if (_plantSettings.ContainsKey(pair.Key))
			{
				pair.Value.ResetDryTimer();
			}
			else if (moisture <= 0f)
			{
				pair.Value.StartDryTimer(now);
			}
		}

		Save();
	}

	private void Save()
	{
		SaveGame.Save(SaveKey, _soilDataList);
	}

	private readonly struct PlantSoilSettings
	{
		public float ConsumptionMultiplier { get; }
		public float ThirstThreshold { get; }

		public PlantSoilSettings(float consumptionMultiplier, float thirstThreshold)
		{
			ConsumptionMultiplier = consumptionMultiplier;
			ThirstThreshold = thirstThreshold;
		}
	}
}
