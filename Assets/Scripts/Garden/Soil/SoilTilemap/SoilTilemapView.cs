using Cysharp.Threading.Tasks;
using R3;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Zenject;

public class SoilTilemapView : MonoBehaviour, IInitializable
{
	[SerializeField] private Tilemap _tilemap;
	[SerializeField] private SoilTileSet[] _tileSets;

	[Inject] private readonly SoilSystem _soilSystem;

	private readonly Dictionary<SoilState, TileBase> _tilesByState = new();
	private bool _isReady;
	private IDisposable _soilSubscription;

	public void Initialize()
	{
		BuildTileLookup();

		_soilSubscription = _soilSystem.OnSoilChanged
			.Subscribe(OnSoilChanged);

		RefreshAllAsync().Forget();
	}

	private void OnDestroy()
	{
		_soilSubscription?.Dispose();
		_soilSubscription = null;
	}

	private void BuildTileLookup()
	{
		_tilesByState.Clear();

		foreach (SoilTileSet tileSet in _tileSets)
		{
			if (tileSet == null || tileSet.Tile == null)
				continue;

			_tilesByState[tileSet.State] = tileSet.Tile;
		}
	}

	private async UniTaskVoid RefreshAllAsync()
	{
		await UniTask.NextFrame();

		RefreshAll();
		_isReady = true;
	}

	private void RefreshAll()
	{
		_tilemap.ClearAllTiles();

		foreach (SoilChangedEvent soilEvent in _soilSystem.GetAllStates())
			RefreshTile(soilEvent.Position);
	}

	private void OnSoilChanged(SoilChangedEvent soilEvent)
	{
		if (!_isReady)
			return;

		RefreshTile(soilEvent.Position);
	}

	private void RefreshTile(Vector3Int position)
	{
		if (!_soilSystem.HasCell(position))
		{
			_tilemap.SetTile(position, null);
			return;
		}

		SoilState state = _soilSystem.GetState(position);
		_tilesByState.TryGetValue(state, out TileBase tile);
		_tilemap.SetTile(position, tile);
	}
}
