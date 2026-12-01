using UnityEngine;

public class UIService : MonoBehaviour
{
	[SerializeField] private Transform _inventoryTransform;
	[SerializeField] private Transform _fertilizeToolTransform;

	public Transform InventoryTarget => _inventoryTransform;
	public Transform FertilizeToolTransform => _fertilizeToolTransform;
}