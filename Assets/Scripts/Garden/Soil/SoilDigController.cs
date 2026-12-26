using System;
using R3;
using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

public class SoilDigController : MonoBehaviour
{
	private const int MousePointerId = -1;
	private const int NoPointerId = int.MinValue;

	[SerializeField, Min(0.1f)] private float _digDuration = 1f;

	[Inject] private readonly SoilSystem _soilSystem;
	[Inject] private readonly GridSystem _gridSystem;
	[Inject] private readonly ProgressIndicatorView _progressIndicatorView;
	[Inject] private readonly Camera _mainCamera;
	[Inject] private readonly PlacementHelper _placementHelper;

	private ProgressAction _progressAction;
	private IDisposable _completedSubscription;
	private IDisposable _cancelledSubscription;
	private Vector3Int _targetCell;
	private int _activePointerId = NoPointerId;

	private void Awake()
	{
		_progressAction = new ProgressAction();
		_completedSubscription = _progressAction.Completed.Subscribe(_ => CompleteDig());
		_cancelledSubscription = _progressAction.Cancelled.Subscribe(_ => HideProgress());
	}

	private void Update()
	{
		if (_activePointerId == NoPointerId)
		{
			TryBeginDig();
			return;
		}

		if (TryGetPointerPosition(_activePointerId, out Vector2 pointerPosition))
		{
			if (_gridSystem.TryGetCell(_mainCamera, pointerPosition, out Vector3Int currentCell)
				&& currentCell == _targetCell)
			{
				return;
			}
		}

		CancelDig();
	}

	private void TryBeginDig()
	{
		if (_placementHelper.IsInteracting)
			return;

		if (Input.GetMouseButtonDown(0))
		{
			if (!IsPointerOverUi(MousePointerId))
				BeginDig(Input.mousePosition, MousePointerId);

			return;
		}

		for (int i = 0; i < Input.touchCount; i++)
		{
			Touch touch = Input.GetTouch(i);
			if (touch.phase != TouchPhase.Began || IsPointerOverUi(touch.fingerId))
				continue;

			BeginDig(touch.position, touch.fingerId);
			return;
		}
	}

	private void BeginDig(Vector2 screenPosition, int pointerId)
	{
		if (!_gridSystem.TryGetCell(_mainCamera, screenPosition, out Vector3Int cellPosition)
			|| _soilSystem.HasCell(cellPosition)
			|| !_gridSystem.CanTakeCell(cellPosition))
		{
			return;
		}

		_targetCell = cellPosition;
		_activePointerId = pointerId;

		_progressIndicatorView.Show(
			_gridSystem.GetCellCenterWorld(cellPosition),
			_progressAction.Progress);
		_progressAction.Start(_digDuration);
	}

	private void CompleteDig()
	{
		if (!_soilSystem.HasCell(_targetCell) && _gridSystem.CanTakeCell(_targetCell))
			_soilSystem.CreateCell(_targetCell);

		_activePointerId = NoPointerId;
		HideProgress();
	}

	private void CancelDig()
	{
		_activePointerId = NoPointerId;
		_progressAction.Cancel();
		HideProgress();
	}

	private bool TryGetPointerPosition(int pointerId, out Vector2 position)
	{
		if (pointerId == MousePointerId)
		{
			position = Input.mousePosition;
			return Input.GetMouseButton(0);
		}

		for (int i = 0; i < Input.touchCount; i++)
		{
			Touch touch = Input.GetTouch(i);
			if (touch.fingerId != pointerId)
				continue;

			position = touch.position;
			return touch.phase == TouchPhase.Began
				|| touch.phase == TouchPhase.Moved
				|| touch.phase == TouchPhase.Stationary;
		}

		position = default;
		return false;
	}

	private bool IsPointerOverUi(int pointerId)
	{
		if (EventSystem.current == null)
			return false;

		return pointerId == MousePointerId
			? EventSystem.current.IsPointerOverGameObject()
			: EventSystem.current.IsPointerOverGameObject(pointerId);
	}

	private void HideProgress()
	{
		_progressIndicatorView.Hide();
	}

	private void OnDisable()
	{
		if (_progressAction == null)
			return;

		CancelDig();
	}

	private void OnDestroy()
	{
		_completedSubscription?.Dispose();
		_cancelledSubscription?.Dispose();
		_progressAction?.Dispose();
	}
}
