using UnityEngine;
using UnityEngine.UI;

public abstract class CurtainPanel : MonoBehaviour
{
	[SerializeField] private Button _buttonOpen;

	protected bool _isOpened;
	protected bool _isSwitching;

	void Awake()
	{
		_buttonOpen.onClick.AddListener(ChangePanel);
		VirtualAwake();
	}

	void OnDestroy()
	{
		VirtualOnDestroy();
	}

	protected void ChangePanel()
	{
		if (_isSwitching) return;
		_isSwitching = true;

		if (_isOpened)
		{
			ClosePanel();
		}
		else
		{
			OpenPanel();
		}
	}

	protected virtual void VirtualAwake() { }
	protected virtual void VirtualOnDestroy() { }

	public abstract void OpenPanel();
	public abstract void ClosePanel();
}
