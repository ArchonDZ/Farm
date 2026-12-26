using System;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public abstract class PlantState
{
	protected Plant _plant;

	public PlantState(Plant plant)
	{
		_plant = plant;
	}

	public virtual void Initialize(Plant plant)
	{
		_plant = plant;
	}

	public abstract void UpdateState();

	public virtual void NormalizeTime(GameTimeService gameTimeService) { }
}

[Serializable]
public class Growth : PlantState
{
	public Growth(Plant plant) : base(plant)
	{
		InitializeGrowth(_plant.CurrentTime, true);
		RecoverPest();
	}

	public override void Initialize(Plant plant)
	{
		base.Initialize(plant);
		RecalculateTime();
	}

	public void InitializeFromState(Plant plant)
	{
		base.Initialize(plant);
	}

	public override void UpdateState()
	{
		DateTime now = _plant.CurrentTime;

		if (_plant.Data.PestTime.CompareTo(now) <= 0)
		{
			if (ChanceOfPest())
			{
				_plant.SetState(new Pest(_plant, this));
				return;
			}

			RecoverPest();
		}

		if (_plant.Data.GrowthTime.CompareTo(now) <= 0)
		{
			InitializeGrowth(now, true);
		}
	}

	public void RecoverPest()
	{
		_plant.Data.PestTime = _plant.CurrentTime.AddSeconds(
			_plant.Item.PestTimeSpan.TotalSeconds
		);
	}

	public void RecoverGrowth(DateTime datum)
	{
		double freezeTime = _plant.CurrentTime.Subtract(datum).TotalSeconds;

		_plant.Data.GrowthTime = _plant.Data.GrowthTime.AddSeconds(freezeTime);

		CheckFertilizer();
	}

	private bool ChanceOfPest()
	{
		return Random.Range(1, 101) <= _plant.Item.ChanceOfPest;
	}

	private void InitializeGrowth(DateTime datum, bool animated)
	{
		int nextStageIndex = _plant.Item.Stages.IndexOf(_plant.Stage) + 1;

		if (nextStageIndex <= _plant.Item.Stages.Count - 1)
		{
			_plant.SetStage(nextStageIndex, _plant.Item.Stages[nextStageIndex], animated);
		}

		int indexNextStage = nextStageIndex + 1;

		if (indexNextStage <= _plant.Item.Stages.Count - 1)
		{
			PlantStage nextStage = _plant.Item.Stages[indexNextStage];

			var growthTime = new TimeSpan(
				nextStage.timeGrowth.Days,
				nextStage.timeGrowth.Hours,
				nextStage.timeGrowth.Minutes,
				nextStage.timeGrowth.Seconds
			);

			_plant.Data.GrowthTime = datum.AddSeconds(growthTime.TotalSeconds);

			CheckFertilizer(true);
		}
		else
		{
			_plant.SetState(new WaitHarvest(_plant));
		}
	}

	private void RecalculateTime()
	{
		DateTime now = _plant.CurrentTime;
		DateTime thirstEndTime = _plant.Data.ThirstTime;
		DateTime pestEndTime = _plant.Data.PestTime;

		for (int i = _plant.Item.Stages.IndexOf(_plant.Stage); i < _plant.Item.Stages.Count - 1; i++)
		{
			DateTime growthEndTime = _plant.Data.GrowthTime;

			if (pestEndTime.CompareTo(now) <= 0 &&
				pestEndTime.CompareTo(thirstEndTime) <= 0 &&
				pestEndTime.CompareTo(growthEndTime) <= 0)
			{
				if (ChanceOfPest())
				{
					_plant.SetState(new Pest(_plant, this));
					break;
				}

				RecoverPest();
				pestEndTime = _plant.Data.PestTime;
			}

			if (growthEndTime.CompareTo(now) <= 0)
			{
				InitializeGrowth(growthEndTime, false);
			}
		}
	}

	private void CheckFertilizer(bool isNewGrowthTime = false)
	{
		if (!_plant.TryGetDecorator(out Fertilized fertilized))
			return;

		if (isNewGrowthTime)
			fertilized.OnGrowthTimeReset();
		else
			fertilized.RecalculateGrowth();
	}
}

[Serializable]
public abstract class AwaitingPlantState : PlantState
{
	[SerializeField] protected readonly Growth _lastStateGrowth;
	[SerializeField] protected DateTime _startTime;

	public AwaitingPlantState(Plant plant, Growth growth) : base(plant)
	{
		_lastStateGrowth = growth;
		_startTime = _plant.CurrentTime;

		if (plant.TryGetDecorator(out Fertilized fertilized))
		{
			fertilized.CancelAccelerationGrowth();
		}
	}

	public override void Initialize(Plant plant)
	{
		base.Initialize(plant);
		_lastStateGrowth.InitializeFromState(plant);
	}

	public override void UpdateState() { }

	public override void NormalizeTime(GameTimeService gameTimeService)
	{
		_startTime = gameTimeService.NormalizeSavedTime(_startTime);
		_lastStateGrowth?.NormalizeTime(gameTimeService);
	}

	public abstract void EndState();
}

[Serializable]
public class Pest : AwaitingPlantState
{
	public Pest(Plant plant, Growth growth) : base(plant, growth) { }

	public override void EndState()
	{
		_plant.SetState(_lastStateGrowth);

		_lastStateGrowth.RecoverGrowth(_plant.Data.PestTime);
		_lastStateGrowth.RecoverPest();

		_plant.RefreshSoilState();
	}
}

[Serializable]
public class Thirst : AwaitingPlantState
{
	public Thirst(Plant plant, Growth growth) : base(plant, growth) { }

	public override void EndState()
	{
		_plant.SetState(_lastStateGrowth);

		_lastStateGrowth.RecoverGrowth(_startTime);
	}
}

[Serializable]
public class WaitHarvest : PlantState
{
	public WaitHarvest(Plant plant) : base(plant) { }

	public override void UpdateState() { }
}

[Serializable]
public class Destroyed : PlantState
{
	public Destroyed(Plant plant) : base(plant) { }

	public override void UpdateState() { }
}

public abstract class StateDecorator : PlantState
{
	[SerializeField] protected PlantState packedPlantState;

	public StateDecorator(Plant plant, PlantState plantState) : base(plant)
	{
		SetState(plantState);
	}

	public override void Initialize(Plant plant)
	{
		base.Initialize(plant);
		packedPlantState.Initialize(plant);
	}

	public override void UpdateState()
	{
		packedPlantState.UpdateState();
	}

	public override void NormalizeTime(GameTimeService gameTimeService)
	{
		packedPlantState?.NormalizeTime(gameTimeService);
	}

	public bool TryGetPlantState<T>(out T state) where T : PlantState
	{
		if (packedPlantState is T)
		{
			state = packedPlantState as T;
			return true;
		}
		else if (packedPlantState is not StateDecorator decorator)
		{
			state = null;
			return false;
		}
		else
		{
			return decorator.TryGetPlantState(out state);
		}
	}

	public void SetState(PlantState plantState)
	{
		packedPlantState = plantState;
	}

	public PlantState GetState()
	{
		return packedPlantState;
	}

	public void PackState(PlantState plantState)
	{
		if (packedPlantState is StateDecorator decorator)
			decorator.PackState(plantState);
		else
			SetState(plantState);
	}
}

[Serializable]
public class Fertilized : StateDecorator
{
	[SerializeField] private float _accelerationGrowth = 1f;
	[SerializeField] private DateTime _fertilizeTime;
	[SerializeField] private bool _isAccelerationApplied;

	public float AccelerationGrowth => _accelerationGrowth;
	public DateTime FertilizeTime => _fertilizeTime;
	public bool IsAccelerationApplied => _isAccelerationApplied;

	public Fertilized(
		Plant plant,
		PlantState plantState,
		float accelerationGrowth
	) : base(plant, plantState)
	{
		InitializeFertilized(accelerationGrowth);
	}

	public override void Initialize(Plant plant)
	{
		base.Initialize(plant);
		CheckFertilizeTime();
	}

	public override void UpdateState()
	{
		base.UpdateState();
		CheckFertilizeTime();
	}

	public override void NormalizeTime(GameTimeService gameTimeService)
	{
		base.NormalizeTime(gameTimeService);
		_fertilizeTime = gameTimeService.NormalizeSavedTime(_fertilizeTime);
	}

	public void CancelAccelerationGrowth()
	{
		if (!_isAccelerationApplied)
			return;

		DateTime now = _plant.CurrentTime;
		double remainingGrowthTime = (_plant.Data.GrowthTime - now).TotalSeconds;
		double remainingFertilizeTime = (_fertilizeTime - now).TotalSeconds;

		if (remainingGrowthTime > 0 && remainingFertilizeTime > 0)
		{
			double unacceleratedTime;

			if (remainingGrowthTime <= remainingFertilizeTime)
			{
				unacceleratedTime = remainingGrowthTime * _accelerationGrowth;
			}
			else
			{
				unacceleratedTime = remainingGrowthTime + remainingFertilizeTime * (_accelerationGrowth - 1);
			}

			_plant.Data.GrowthTime = now.AddSeconds(unacceleratedTime);
		}

		_isAccelerationApplied = false;
	}

	public void RecalculateGrowth()
	{
		if (_isAccelerationApplied || _accelerationGrowth <= 1f)
			return;

		if (!TryGetPlantState<Growth>(out _))
			return;

		DateTime now = _plant.CurrentTime;
		double remainingGrowthTime = (_plant.Data.GrowthTime - now).TotalSeconds;
		double remainingFertilizeTime = (_fertilizeTime - now).TotalSeconds;

		if (remainingGrowthTime <= 0 || remainingFertilizeTime <= 0)
			return;

		double acceleratedFertilizeTime = remainingFertilizeTime * _accelerationGrowth;
		double newGrowthTime;

		if (remainingGrowthTime <= acceleratedFertilizeTime)
		{
			newGrowthTime = remainingGrowthTime / _accelerationGrowth;
		}
		else
		{
			newGrowthTime = remainingFertilizeTime + remainingGrowthTime - acceleratedFertilizeTime;
		}

		_plant.Data.GrowthTime = now.AddSeconds(newGrowthTime);
		_isAccelerationApplied = true;
	}

	public void OnGrowthTimeReset()
	{
		_isAccelerationApplied = false;
		RecalculateGrowth();
	}

	public void ProlongFertilize(float accelerationGrowth)
	{
		bool isGrowing = TryGetPlantState<Growth>(out _);

		CancelAccelerationGrowth();

		_fertilizeTime = _plant.CurrentTime.AddSeconds(
			_plant.Item.FertilizeTimeSpan.TotalSeconds
		);

		_accelerationGrowth = Mathf.Max(
			_accelerationGrowth,
			_plant.Item.FertilizerMultiplier * accelerationGrowth
		);

		_plant.Data.IsFertilized = true;

		if (isGrowing)
			RecalculateGrowth();
	}

	private void InitializeFertilized(float accelerationGrowth)
	{
		_plant.Data.IsFertilized = true;

		_fertilizeTime = _plant.CurrentTime.AddSeconds(
			_plant.Item.FertilizeTimeSpan.TotalSeconds
		);

		_accelerationGrowth = Mathf.Max(
			1f,
			_plant.Item.FertilizerMultiplier * accelerationGrowth
		);

		RecalculateGrowth();
	}

	private void CheckFertilizeTime()
	{
		if (_fertilizeTime > _plant.CurrentTime)
			return;

		_plant.Data.IsFertilized = false;
		_plant.ResetDecorator(this);
	}
}
