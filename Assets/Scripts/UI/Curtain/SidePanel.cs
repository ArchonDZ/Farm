using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class SidePanel : CurtainPanel
{
	[SerializeField] private Button _closeAreaButton;
	[SerializeField] private RectTransform _curtainTransformPanel;
	[SerializeField] private RectTransform _visualTransformPanel;
	[SerializeField] private float _curtainAnimDurationTime = 0.4f;
	[SerializeField] private float _visualScaleDurationTime = 0.5f;

	private Sequence _sequence;

	protected override void VirtualAwake()
	{
		_visualTransformPanel.gameObject.SetActive(false);
		_closeAreaButton.onClick.AddListener(ChangePanel);
	}

	protected override void VirtualOnDestroy()
	{
		_sequence?.Kill();
	}

	public override void OpenPanel()
	{
		_closeAreaButton.gameObject.SetActive(true);
		_visualTransformPanel.gameObject.SetActive(true);

		_sequence = DOTween.Sequence()
			.Join(_curtainTransformPanel.DOAnchorPosX(_curtainTransformPanel.rect.width, _curtainAnimDurationTime))
			.Join(_visualTransformPanel.DOScaleX(1, _visualScaleDurationTime)
				.From(0)
				.SetEase(Ease.OutBack))
			.OnComplete(() =>
			{
				_isOpened = true;
				_isSwitching = false;
			});
	}

	public override void ClosePanel()
	{
		_closeAreaButton.gameObject.SetActive(false);

		_sequence = DOTween.Sequence()
			.Join(_curtainTransformPanel.DOAnchorPosX(0, _curtainAnimDurationTime))
			.Join(_visualTransformPanel.DOScaleX(0, _visualScaleDurationTime)
				.From(1))
			.AppendCallback(() => _visualTransformPanel.gameObject.SetActive(false))
			.OnComplete(() =>
			{
				_isOpened = false;
				_isSwitching = false;
			});

	}
}
