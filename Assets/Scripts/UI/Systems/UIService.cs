using UnityEngine;

public class UIService : MonoBehaviour
{
	[SerializeField] private Transform _inventoryTransform;

	public Transform InventoryTarget => _inventoryTransform;
}