using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using Zenject;

public class GridSystem : MonoBehaviour
{
	[SerializeField] private Tilemap _tilemap;
	[SerializeField] private TileBase _tileBase;

	[Inject] private readonly DiContainer _diContainer;

	public GridLayout GridLayout => _tilemap;

	#region Building
	public T InitializeObjectOnCellPosition<T>(T build, Vector3 position) where T : InitializableObject
	{
		return InitializeObjectOnPosition(build, GetGridPosition(position));
	}

	public T InitializeObjectOnPosition<T>(T build, Vector3 position) where T : InitializableObject
	{
		return _diContainer.InstantiatePrefabForComponent<T>(build, position, Quaternion.identity, null);
	}

	public Vector3 GetGridPosition(Vector3 position)
	{
		position.z = 0f;
		Vector3Int cellPosition = _tilemap.WorldToCell(position);
		return GetCellCenterWorld(cellPosition);
	}

	public Vector3 GetCellCenterWorld(Vector3Int cellPosition)
	{
		return _tilemap.GetCellCenterWorld(cellPosition)
			+ Vector3.forward * (cellPosition.x + cellPosition.y);
	}

	public bool CanTakeCell(Vector3Int cellPosition)
	{
		var area = new BoundsInt(cellPosition, Vector3Int.one);
		return CanTakeArea(area);
	}

	public bool TryGetCell(Camera camera, Vector2 screenPosition, out Vector3Int cellPosition)
	{
		Ray ray = camera.ScreenPointToRay(screenPosition);
		var groundPlane = new Plane(_tilemap.transform.forward, _tilemap.transform.position);

		if (!groundPlane.Raycast(ray, out float distance))
		{
			cellPosition = default;
			return false;
		}

		cellPosition = _tilemap.WorldToCell(ray.GetPoint(distance));
		return true;
	}
	#endregion

	#region Tilemap Management
	public bool CanTakeArea(BoundsInt area)
	{
		return GetTilesBlock(area, _tilemap).All(x => x != _tileBase);
	}

	public void TakeArea(BoundsInt area)
	{
		SetTilesBlock(area, _tilemap, _tileBase);
	}

	public void ClearArea(BoundsInt area)
	{
		SetTilesBlock(area, _tilemap, null);
	}

	private TileBase[] GetTilesBlock(BoundsInt area, Tilemap tilemap)
	{
		var tilesBase = new TileBase[area.size.x * area.size.y];

		int counter = 0;
		foreach (Vector3Int posWithin in area.allPositionsWithin)
		{
			tilesBase[counter] = tilemap.GetTile(new Vector3Int(posWithin.x, posWithin.y, 0));
			counter++;
		}

		return tilesBase;
	}

	private void SetTilesBlock(BoundsInt area, Tilemap tilemap, TileBase tileBase)
	{
		var tilesBase = new TileBase[area.size.x * area.size.y];
		FillTiles(tilesBase, tileBase);
		tilemap.SetTilesBlock(area, tilesBase);
	}

	private void FillTiles(TileBase[] tilesBase, TileBase tileBase)
	{
		for (int i = 0; i < tilesBase.Length; i++)
		{
			tilesBase[i] = tileBase;
		}
	}
	#endregion
}
