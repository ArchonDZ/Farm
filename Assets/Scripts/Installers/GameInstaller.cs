using UnityEngine;
using Zenject;

public class GameInstaller : MonoInstaller
{
	[SerializeField] private GridSystem _gridSystem;
	[SerializeField] private SaveSystem _saveSystem;
	[SerializeField] private CollectionSystem _collectionSystem;
	[SerializeField] private PlacementHelper _placementHelper;
	[SerializeField] private ProgressIndicatorView _progressIndicatorView;
	[SerializeField] private DragVisual _dragVisual;
	[SerializeField] private UIService _uIService;
	[SerializeField] private ResourceFlyer _resourceFlyer;
	[SerializeField] private Camera _gameCamera;

	public override void InstallBindings()
	{
		Container.Bind<GameTimeService>().AsSingle();
		Container.Bind<GridSystem>().FromInstance(_gridSystem).AsSingle().NonLazy();
		Container.Bind<SaveSystem>().FromInstance(_saveSystem).AsSingle().NonLazy();
		Container.Bind<CollectionSystem>().FromInstance(_collectionSystem).AsSingle().NonLazy();
		Container.Bind<PlacementHelper>().FromInstance(_placementHelper).AsSingle().NonLazy();
		Container.Bind<SoilPlacementService>().AsSingle();
		Container.Bind<ProgressIndicatorView>().FromInstance(_progressIndicatorView).AsSingle();
		Container.Bind<DragVisual>().FromInstance(_dragVisual).AsSingle();
		Container.Bind<Camera>().FromInstance(_gameCamera).AsSingle().NonLazy();
		Container.Bind<ResourceFlyer>().FromInstance(_resourceFlyer).AsSingle();
		Container.Bind<UIService>().FromInstance(_uIService);
	}
}
