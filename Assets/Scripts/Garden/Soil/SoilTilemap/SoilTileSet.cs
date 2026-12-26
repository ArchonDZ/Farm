using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "SoilTileSet", menuName = "Farm/Soil Tile Set")]
public class SoilTileSet : ScriptableObject
{
	[SerializeField] private SoilState _state;
	[SerializeField] private TileBase _tile;

	public SoilState State => _state;
	public TileBase Tile => _tile;
}
