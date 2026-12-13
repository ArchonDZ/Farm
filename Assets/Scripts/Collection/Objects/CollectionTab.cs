using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class CollectionTab
{
	[SerializeField] private TabVisual _tabVisual;
	[SerializeField] private Button _button;
	[SerializeField] private GameObject _content;
	[SerializeField] private Transform _parent;
	[SerializeField] private CollectibleLoadConfig _loadConfig;

	public TabVisual TabVisual => _tabVisual;
	public Button Button => _button;
	public GameObject Content => _content;
	public Transform Parent => _parent;
	public CollectibleLoadConfig LoadConfig => _loadConfig;
}
