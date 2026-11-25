#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Zenject;

public class PlantDebugManager : MonoBehaviour
{
	[SerializeField] private PlantDebugView _view;
	[SerializeField] private LayerMask _plantLayer;
	[SerializeField] private float _updateInterval = 0.2f;

	[Inject] private readonly Camera _camera;

	private Plant _selectedPlant;

	private bool _isEnabled;
	private float _nextUpdateTime;

	public bool IsEnabled => _isEnabled;

	private void Awake()
	{
		_view.SetVisible(false);
	}

	private void Update()
	{
		if (Keyboard.current != null &&
			Keyboard.current.f3Key.wasPressedThisFrame)
		{
			ToggleDebug();
			return;
		}

		if (!_isEnabled)
			return;

		HandleSelection();

		if (Time.unscaledTime < _nextUpdateTime)
			return;

		_nextUpdateTime = Time.unscaledTime + _updateInterval;

		if (_selectedPlant == null)
		{
			ClearSelection();
			return;
		}

		_view.Refresh();
	}

	public void EnableDebug(bool isEnabled)
	{
		_isEnabled = isEnabled;

		if (!isEnabled)
			ClearSelection();
	}

	public void ToggleDebug()
	{
		EnableDebug(!_isEnabled);
	}

	private void HandleSelection()
	{
		if (Mouse.current == null ||
			!Mouse.current.leftButton.wasPressedThisFrame)
		{
			return;
		}

		Vector2 mousePosition = Mouse.current.position.ReadValue();

		SelectPlant(mousePosition);
	}

	private void SelectPlant(Vector2 screenPosition)
	{
		Vector2 worldPosition = _camera.ScreenToWorldPoint(screenPosition);

		Collider2D hit = Physics2D.OverlapPoint(
			worldPosition,
			_plantLayer
		);

		if (hit == null)
			return;

		Plant plant = hit.GetComponentInParent<Plant>();

		if (plant == null)
			return;

		_selectedPlant = plant;

		_view.SetPlant(plant);
		_view.SetVisible(true);
	}

	private void ClearSelection()
	{
		_selectedPlant = null;

		_view.Clear();
		_view.SetVisible(false);
	}
}
#endif