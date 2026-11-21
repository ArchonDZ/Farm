using System;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(Image))]
public class ResourceFlyItem : MonoBehaviour
{
	private RectTransform _rectTransform;
	private Image _image;
	private ResourceFlyer _owner;
	private ResourceFlySettings _settings;

	private Vector2 _start;
	private Vector2 _end;
	private Vector2 _control1;
	private Vector2 _control2;
	private float _elapsed;
	private float _duration;
	private float _totalRotation;
	private float _lateralOffset;
	private float _hopHeight;
	private Action _onArrived;
	private bool _playing;

	public bool IsPlaying => _playing;

	private void Awake()
	{
		_rectTransform = GetComponent<RectTransform>();
		_image = GetComponent<Image>();
		_image.raycastTarget = false;
		_rectTransform.anchorMin = _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
		_rectTransform.pivot = new Vector2(0.5f, 0.5f);
	}

	public void Initialize(ResourceFlyer flyer, ResourceFlySettings flySettings)
	{
		_owner = flyer;
		_settings = flySettings;
	}

	public void Play(
		Sprite sprite,
		Vector2 startPosition,
		Vector2 targetPosition,
		float delay,
		Action arrived)
	{
		if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
		if (_image == null) _image = GetComponent<Image>();

		_image.sprite = sprite;
		_image.enabled = sprite != null;
		_image.color = Color.white;
		_onArrived = arrived;
		_elapsed = -Mathf.Max(0f, delay);
		_duration = Mathf.Max(0.05f, _settings.duration);
		_start = startPosition + UnityEngine.Random.insideUnitCircle * _settings.startScatter;
		_end = targetPosition;
		_lateralOffset = UnityEngine.Random.Range(-_settings.sidewaysSpread, _settings.sidewaysSpread);
		_hopHeight = _settings.hopHeight * UnityEngine.Random.Range(0.75f, 1.25f);
		_totalRotation = UnityEngine.Random.Range(_settings.rotationDegrees.x, _settings.rotationDegrees.y);

		Vector2 delta = _end - _start;
		Vector2 perpendicular = delta.sqrMagnitude > 0.001f
			? new Vector2(-delta.y, delta.x).normalized
			: Vector2.right;

		_control1 = _start + delta * 0.28f + Vector2.up * _settings.arcHeight
				   + perpendicular * (_lateralOffset * 0.35f);
		_control2 = _start + delta * 0.72f + Vector2.up * _settings.arcHeight
				   + perpendicular * _lateralOffset;

		_rectTransform.anchoredPosition = _start;
		_rectTransform.localScale = Vector3.one * _settings.startScale;
		_rectTransform.localRotation = Quaternion.identity;

		_playing = true;
		gameObject.SetActive(true);
	}

	private void Update()
	{
		if (!_playing) return;

		_elapsed += Time.unscaledDeltaTime;
		if (_elapsed < 0f) return;

		float u = Mathf.Clamp01(_elapsed / _duration);

		float t = u * u * u;
		Vector2 position = CubicBezier(_start, _control1, _control2, _end, t);

		position.y += Mathf.Sin(u * Mathf.PI) * _hopHeight;
		_rectTransform.anchoredPosition = position;

		float scale;
		if (u < 0.45f)
		{
			float p = u / 0.45f;
			scale = Mathf.Lerp(_settings.startScale, _settings.peakScale, Smooth(p));
		}
		else
		{
			float p = (u - 0.45f) / 0.55f;
			scale = Mathf.Lerp(_settings.peakScale, _settings.endScale, Smooth(p));
		}

		_rectTransform.localScale = Vector3.one * scale;
		_rectTransform.localRotation = Quaternion.Euler(0f, 0f, _totalRotation * t);

		float fadeStart = Mathf.Clamp01(_settings.fadeOutStart);
		if (u >= fadeStart)
		{
			float fade = 1f - Mathf.InverseLerp(fadeStart, 1f, u);
			Color c = _image.color;
			c.a = fade;
			_image.color = c;
		}

		if (u >= 1f)
		{
			_playing = false;
			Action callback = _onArrived;
			_onArrived = null;
			callback?.Invoke();
			_owner.Release(this);
		}
	}

	public void StopAndReset()
	{
		_playing = false;
		_onArrived = null;
		if (_image != null)
		{
			_image.sprite = null;
			_image.color = Color.white;
			_image.enabled = false;
		}
		if (_rectTransform != null)
		{
			_rectTransform.localScale = Vector3.one;
			_rectTransform.localRotation = Quaternion.identity;
		}
		gameObject.SetActive(false);
	}

	private static Vector2 CubicBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
	{
		float inv = 1f - t;
		return inv * inv * inv * p0
			 + 3f * inv * inv * t * p1
			 + 3f * inv * t * t * p2
			 + t * t * t * p3;
	}

	private static float Smooth(float t) => t * t * (3f - 2f * t);
}
