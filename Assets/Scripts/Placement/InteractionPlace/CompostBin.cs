using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

public class CompostBin : MonoBehaviour, IInteractionPlace, IPointerClickHandler
{
	[SerializeField] private int _maxFillAmount = 3;
	[SerializeField] private float _fillInterval = 1f;
	[SerializeField] private GameObject _fullIndicator;
	[SerializeField] private SpriteTransition _spriteTransition;
	[SerializeField] private CollectibleItem _fertilizerCollectibleItem;
	[SerializeField] private ParticleSystem _particle;
	[SerializeField] private SpriteRenderer _spriteRenderer;
	[SerializeField] private List<Sprite> _stages = new();
	[SerializeField] private List<Drop> _drops = new();

	[Inject] private readonly SaveSystem _saveSystem;
	[Inject] private readonly CollectionSystem _collectionSystem;
	[Inject] private readonly ResourceFlyer _flyer;
	[Inject] private readonly UIService _uIService;

	private CompostBinData _data;
	private float _lastInteractionTime;

	void Start()
	{
		if (_saveSystem.TryGetSave(out CompostBinData compostBinData))
		{
			_data = compostBinData;
		}
		else
		{
			_data = new CompostBinData();
			_saveSystem.AddSave(_data);
		}
		CheckAmount(_data.Amount);
	}

	#region IInteractionPlace
	public void Interaction(PlacementHelper placementHelper, CollectibleObject collectibleObject)
	{
		if (_data.Amount >= _maxFillAmount) return;
		if (Time.time - _lastInteractionTime < _fillInterval) return;

		_lastInteractionTime = Time.time;

		if (collectibleObject.CollectibleItem is SeedCollectibleItem ||
			collectibleObject.CollectibleItem is CropCollectibleItem)
		{
			collectibleObject.Spend();
			AddAmount(collectibleObject.CollectibleItem.Icon, placementHelper.transform, transform);
		}
	}

	public void Interaction(PlacementHelper placementHelper, PlaceableObject placeableObject)
	{
		if (_data.Amount >= _maxFillAmount)
		{
			placementHelper.FinishReplacePlaceable();
			return;
		}

		if (placeableObject.TryGetComponent(out Plant plant))
		{
			plant.Dig();
			AddAmount(plant.Stage.sprite, placementHelper.transform, transform);
		}
	}
	#endregion

	#region IPointerClickHandler
	public void OnPointerClick(PointerEventData eventData)
	{
		if (_data.Amount >= _maxFillAmount)
		{
			for (int i = 0; i < _drops.Count; i++)
			{
				_collectionSystem.AddDrop(_drops[i]);

				Transform target = _uIService.InventoryTarget;
				CollectibleItem dropCollectible = _drops[i].CollectibleItem;
				if (dropCollectible is FertilizerCommonCollectibleItem)
					target = _uIService.FertilizeToolTransform;

				_flyer.Play(dropCollectible.Icon, _fullIndicator.transform, target);
			}

			_fullIndicator.SetActive(false);
			_particle.Stop();
			CleanOut();
		}
	}
	#endregion

	private void AddAmount(Sprite sprite, Transform from, Transform to)
	{
		int progress = ++_data.Amount;
		_flyer.Play(sprite, from, to, onComplete: () => CheckAmount(progress));
	}

	private void CleanOut()
	{
		_data.Amount = 0;
		SetStage(0);
	}

	private void CheckAmount(int amount)
	{
		if (amount >= _maxFillAmount)
		{
			_fullIndicator.SetActive(true);
			_particle.Play();
		}
		SetStage(amount);
	}

	private void SetStage(int amount)
	{
		int index = Mathf.Clamp(amount, 0, _maxFillAmount);
		if (_stages != null && _stages.Count > 0 && index < _stages.Count)
			_spriteRenderer.sprite = _stages[index];
	}

	#region Data
	[Serializable]
	private class CompostBinData : ISaveData
	{
		public int Amount;
	}
	#endregion
}
