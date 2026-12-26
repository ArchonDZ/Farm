using UnityEngine;
using Zenject;

public class SoilPlacementService
{
	private readonly GridSystem _gridSystem;
	private readonly SoilSystem _soilSystem;

	[Inject]
	public SoilPlacementService(GridSystem gridSystem, SoilSystem soilSystem)
	{
		_gridSystem = gridSystem;
		_soilSystem = soilSystem;
	}

	public bool TryPlant(
		PlacementHelper placementHelper,
		CollectibleObject collectibleObject)
	{
		if (collectibleObject == null
			|| collectibleObject.CollectibleItem is not SeedCollectibleItem seedItem
			|| !placementHelper.CanBePlacedOnTile)
		{
			return false;
		}

		Vector3Int cellPosition = _gridSystem.GridLayout.WorldToCell(
			placementHelper.transform.position);

		if (!_soilSystem.HasCell(cellPosition))
			return false;

		Vector3 spawnPosition = _gridSystem.GetCellCenterWorld(cellPosition);
		InitializableObject plant = _gridSystem.InitializeObjectOnCellPosition(
			seedItem.InitializableItem.InitializableObject,
			spawnPosition);

		plant.Initialize(seedItem.InitializableItem, null);
		collectibleObject.Spend();
		return true;
	}

	public bool TryMovePlant(
		PlacementHelper placementHelper,
		PlaceableObject placeableObject)
	{
		if (placeableObject == null || !placeableObject.TryGetComponent(out Plant _))
			return false;

		Vector3Int targetCell = _gridSystem.GridLayout.WorldToCell(
			placementHelper.transform.position);

		if (!_soilSystem.HasCell(targetCell) || !placementHelper.CanBePlacedOnTile)
			return false;

		placeableObject.transform.position = _gridSystem.GetCellCenterWorld(targetCell);
		placementHelper.FinishReplacePlaceable();
		return true;
	}
}
