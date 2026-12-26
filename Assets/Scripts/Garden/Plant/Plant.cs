using DG.Tweening;
using R3;
using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;
using Random = UnityEngine.Random;

[Serializable]
public struct PlantStage
{
	public TimePeriod timeGrowth;
	public Sprite sprite;
}

public class Plant : InitializableObject
{
	[SerializeField] private SpriteRenderer _spriteRenderer;
	[SerializeField] private PlaceableObject _placeableObject;
	[SerializeField] private PlantStateIndicator _stateIndicator;

	[Header("Stage Transition Settings")]
	[SerializeField] private float _transitionEndScaleY = 1.1f;
	[SerializeField] private float _transitionScaleDurationTime = 0.5f;
	[SerializeField] private Ease _transitionScaleEase;

	[Header("Destroy Tween Settings")]
	[SerializeField] private float _destroyScaleDurationTime = 0.3f;
	[SerializeField] private Ease _destroyScaleEase;

	[Header("Soil")]
	[SerializeField, Min(0f)] private float _soilConsumptionMultiplier = 1f;
	[SerializeField, Range(0f, 1f)] private float _thirstThreshold = 0.3f;

	[Inject] private readonly SoilSystem _soilSystem;
	[Inject] private readonly GameTimeService _gameTimeService;
	[Inject] private readonly CollectionSystem _collectionSystem;
	[Inject] private readonly ResourceFlyer _flyer;
	[Inject] private readonly UIService _uIService;

	private bool _isSoilRegistered;
	private bool _isSoilThirsty;
	private Vector3Int _soilPosition;
	private IDisposable _soilSubscription;
	private Vector3 _initialScale;
	private PlantItem _plantItem;
	private PlantPlaceableData _placeableData;
	private PlantStage _stage;
	private PlantState _state;
	private Tween _tweenTransitionScale;
	private Tween _tweenDestroyScale;

	public PlantItem Item => _plantItem;
	public PlantPlaceableData Data => _placeableData;
	public PlantState State => _state;
	public PlantStage Stage => _stage;
	public DateTime CurrentTime => _gameTimeService.UtcNow;

	void Awake()
	{
		_initialScale = _spriteRenderer.transform.localScale;

		_placeableObject.OnPlaceEvent += PlaceableObject_OnPlaceEvent;
		_placeableObject.Place();
	}

	void Update()
	{
		if (_state == null) return;

		_state.UpdateState();
	}

	private void OnDestroy()
	{
		_soilSubscription?.Dispose();
		_soilSubscription = null;

		_placeableObject.OnPlaceEvent -= PlaceableObject_OnPlaceEvent;

		_tweenTransitionScale?.Kill();
		_tweenDestroyScale?.Kill();
	}

	public override void Initialize(InitializableItem initializableItem, PlaceableData savedPlaceableData)
	{
		_plantItem = initializableItem as PlantItem;
		if (savedPlaceableData == null)
		{
			_placeableData = new PlantPlaceableData(_plantItem.Id, transform.position, _state);
			SetState(_plantItem.Stages.Count > 1 ? new Growth(this) : new WaitHarvest(this));
			SetStage(0, _plantItem.Stages[0], false);
			_collectionSystem.AddPlaceable(_placeableData);
		}
		else
		{
			_placeableData = savedPlaceableData as PlantPlaceableData;
			_placeableData.GrowthTime = _gameTimeService.NormalizeSavedTime(_placeableData.GrowthTime);
			_placeableData.PestTime = _gameTimeService.NormalizeSavedTime(_placeableData.PestTime);
			_placeableData.ThirstTime = _gameTimeService.NormalizeSavedTime(_placeableData.ThirstTime);
			_placeableData.State?.NormalizeTime(_gameTimeService);

			LoadState(_placeableData.State);
			int stageIndex = Mathf.Clamp(_placeableData.Stage, 0, _plantItem.Stages.Count - 1);
			_placeableData.Stage = stageIndex;
			SetStage(stageIndex, _plantItem.Stages[stageIndex], false);
			_placeableData.State.Initialize(this);
		}

		RegisterSoil();
	}

	public void Dig()
	{
		Delete(false);
	}

	public void Irrigate()
	{
		if (!_isSoilRegistered)
			return;

		_soilSystem.Water(_soilPosition);
	}

	public void Spray()
	{
		if (_state is Pest pest)
		{
			pest.EndState();
		}
		else if (_state is StateDecorator decorator && decorator.TryGetPlantState(out Pest decoratedPest))
		{
			decoratedPest.EndState();
		}
	}

	public void Harvest()
	{
		if (_state is WaitHarvest || (_state is StateDecorator decorator && decorator.TryGetPlantState<WaitHarvest>(out _)))
		{
			Drop(out List<Drop> drops);
			foreach (Drop drop in drops)
			{
				_flyer.Play(
					sprite: drop.CollectibleItem.Icon,
					source: transform,
					target: _uIService.InventoryTarget,
					count: drop.Count
				);
			}

			Delete();
		}
	}

	public void Fertilize(float accelerationGrowth)
	{
		if (_state is Destroyed) return;

		if (!TryGetDecorator(out Fertilized fertilized))
		{
			SetDecorator(new Fertilized(this, _state, accelerationGrowth));
		}
		else
		{
			fertilized.ProlongFertilize(accelerationGrowth);
		}
	}

	public void SetStage(int stageIndex, PlantStage plantStage, bool animated)
	{
		if (_state is Destroyed) return;

		_stage = plantStage;
		stageIndex = Mathf.Clamp(stageIndex, 0, _plantItem.Stages.Count - 1);

		if (_placeableData != null)
			_placeableData.Stage = stageIndex;

		if (animated)
			TweenUpdateSprite();
		else
		{
			_tweenTransitionScale?.Kill(true);
			_tweenTransitionScale = null;

			UpdateSprite();
		}
	}

	public void SetState(PlantState plantState)
	{
		if (_state is Destroyed)
			return;

		if (_state is StateDecorator decorator)
		{
			decorator.PackState(plantState);
		}
		else
		{
			_state = plantState;
			UpdateStateData(_state);
		}

		_stateIndicator.UpdateState(plantState);
	}

	public void SetDecorator(StateDecorator stateDecorator)
	{
		if (_state is Destroyed) return;

		_state = stateDecorator;
		UpdateStateData(_state);
		_stateIndicator.SetDecorator(stateDecorator);
	}

	public void ResetDecorator(StateDecorator stateDecoratorReset)
	{
		if (_state is Destroyed) return;

		if (_state is StateDecorator decorator)
		{
			if (ReferenceEquals(decorator, stateDecoratorReset))
			{
				_state = decorator.GetState();
				UpdateStateData(_state);
				_stateIndicator.ResetDecorator(decorator);
			}
			else
			{
				FindResetDecorator(decorator, stateDecoratorReset);
			}
		}
	}

	public bool TryGetDecorator<T>(out T result) where T : StateDecorator
	{
		if (_state is not StateDecorator decorator || !(decorator is T desired || decorator.TryGetPlantState(out desired)))
		{
			result = null;
			return false;
		}
		else
		{
			result = desired;
			return true;
		}
	}

	private void FindResetDecorator(StateDecorator upperDecorator, StateDecorator stateDecoratorReset)
	{
		PlantState packedState = upperDecorator.GetState();
		if (packedState is StateDecorator decorator)
		{
			if (ReferenceEquals(decorator, stateDecoratorReset))
			{
				PlantState lowerState = decorator.GetState();
				upperDecorator.SetState(lowerState);
				_stateIndicator.ResetDecorator(decorator);
			}
			else
			{
				FindResetDecorator(decorator, stateDecoratorReset);
			}
		}
	}

	private void LoadState(PlantState plantState)
	{
		_state = plantState;
		IndicateUnpackState(plantState);

		void IndicateUnpackState(PlantState plantState)
		{
			if (plantState is StateDecorator decorator)
			{
				_stateIndicator.SetDecorator(decorator);
				IndicateUnpackState(decorator.GetState());
			}
			else
			{
				_stateIndicator.UpdateState(plantState);
			}
		}
	}

	private void TweenUpdateSprite()
	{
		_tweenTransitionScale?.Kill();
		_tweenTransitionScale = _spriteRenderer.transform
			.DOScaleY(_initialScale.y * _transitionEndScaleY, _transitionScaleDurationTime)
			.From(_initialScale)
			.SetEase(_transitionScaleEase)
			.OnComplete(() =>
			{
				_tweenTransitionScale = null;
				_spriteRenderer.transform.localScale = _initialScale;
				UpdateSprite();
			});
	}

	private void TweenDestroy()
	{
		_tweenTransitionScale?.Kill(true);
		_tweenTransitionScale = null;

		_tweenDestroyScale = _spriteRenderer.transform.DOScale(Vector3.zero, _destroyScaleDurationTime)
			.From(_initialScale)
			.SetEase(_destroyScaleEase)
			.OnComplete(() =>
			{
				_tweenDestroyScale = null;
				Destroy(gameObject);
			});
	}

	private void UpdateSprite()
	{
		_spriteRenderer.sprite = _stage.sprite;
	}

	private void UpdateStateData(PlantState plantState)
	{
		if (_placeableData != null)
		{
			_placeableData.State = plantState;
		}
	}

	private void PlaceableObject_OnPlaceEvent()
	{
		if (_placeableData == null)
			return;

		_placeableData.Position = transform.position;

		if (!_isSoilRegistered)
			return;

		Vector3Int newPosition = _placeableObject.GridPosition;

		if (newPosition == _soilPosition)
			return;

		UnregisterSoil();
		RegisterSoil();
	}

	private void Drop(out List<Drop> drops)
	{
		drops = new(_plantItem.DefinitelyDrops);
		if (_placeableData.IsFertilized && 0 < _plantItem.DefinitelyDrops.Count)
		{
			drops.Add(_plantItem.DefinitelyDrops[Random.Range(0, _plantItem.DefinitelyDrops.Count)]);
		}

		for (int i = 0; i < _plantItem.CountRandomDrop; i++)
		{
			drops.Add(_plantItem.RandomDrop.GetRandomValue());
		}

		_collectionSystem.AddDrops(drops);
	}

	#region Soil

	public void RefreshSoilState()
	{
		if (!_isSoilRegistered)
			return;

		ApplySoilState(_soilSystem.GetPlantState(_soilPosition));
	}

	private void RegisterSoil()
	{
		if (_isSoilRegistered || _state is Destroyed)
			return;

		_soilPosition = _placeableObject.GridPosition;

		float consumptionMultiplier = _soilConsumptionMultiplier;

		if (!_soilSystem.RegisterPlant(
			_soilPosition,
			consumptionMultiplier,
			_thirstThreshold,
			out SoilChangedEvent soilState))
		{
			return;
		}

		_isSoilRegistered = true;
		_soilSubscription = _soilSystem.OnSoilChanged.Subscribe(OnSoilChanged);
		ApplySoilState(soilState);
	}

	private void UnregisterSoil()
	{
		if (!_isSoilRegistered)
			return;

		_soilSubscription?.Dispose();
		_soilSubscription = null;

		_soilSystem.UnregisterPlant(_soilPosition);

		_isSoilRegistered = false;
		_isSoilThirsty = false;
	}

	private void OnSoilChanged(SoilChangedEvent soilEvent)
	{
		if (!_isSoilRegistered || soilEvent.Position != _soilPosition)
			return;

		ApplySoilState(soilEvent);
	}

	private void ApplySoilState(SoilChangedEvent soilEvent)
	{
		_isSoilThirsty = soilEvent.IsThirsty;

		if (_state is Destroyed || _state is WaitHarvest)
			return;

		if (_isSoilThirsty)
		{
			BeginThirst();
		}
		else
		{
			EndThirst();
		}
	}

	private void BeginThirst()
	{
		if (HasThirst() || HasPest())
			return;

		Growth growth = GetGrowthState();

		if (growth == null)
			return;

		SetState(new Thirst(this, growth));
	}

	private void EndThirst()
	{
		if (_state is Thirst thirst)
		{
			thirst.EndState();
		}
		else if (_state is StateDecorator decorator && decorator.TryGetPlantState(out Thirst decoratedThirst))
		{
			decoratedThirst.EndState();
		}
	}

	private bool HasThirst()
	{
		if (_state is Thirst)
			return true;

		return _state is StateDecorator decorator
			&& decorator.TryGetPlantState(out Thirst _);
	}

	private bool HasPest()
	{
		if (_state is Pest)
			return true;

		return _state is StateDecorator decorator
			&& decorator.TryGetPlantState(out Pest _);
	}

	private Growth GetGrowthState()
	{
		if (_state is Growth growth)
			return growth;

		if (_state is StateDecorator decorator
			&& decorator.TryGetPlantState(out Growth decoratedGrowth))
		{
			return decoratedGrowth;
		}

		return null;
	}

	#endregion

	private void Delete(bool animated = true)
	{
		if (_state is Destroyed)
			return;

		UnregisterSoil();
		SetState(new Destroyed(this));

		_collectionSystem.RemovePlaceable(_placeableData);
		_placeableObject.Clear();

		if (animated)
			TweenDestroy();
		else
			Destroy(gameObject);
	}
}
