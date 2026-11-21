
using DG.Tweening;
using UnityEngine;

public class TargetBounce : MonoBehaviour
{
	[SerializeField] private Vector3 _punchScale = new(0.2f, 0.2f, 0f);
	[SerializeField] private float _duration = 0.25f;
	[SerializeField] private int _vibrato = 1;
	[SerializeField] private float _elasticity = 0.5f;

	private Tween _bounceTween;
	private Vector3 _initialScale;

	private void Awake()
	{
		_initialScale = transform.localScale;
	}

	public void Play()
	{
		_bounceTween?.Kill();
		_bounceTween = transform
			.DOPunchScale(_punchScale, _duration, _vibrato, _elasticity)
			.OnKill(ResetScale);
	}

	private void OnDestroy()
	{
		_bounceTween?.Kill();
	}

	private void ResetScale()
	{
		transform.localScale = _initialScale;
	}
}
