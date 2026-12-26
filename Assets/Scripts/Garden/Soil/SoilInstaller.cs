using UnityEngine;
using Zenject;

public class SoilInstaller : MonoInstaller
{
	[SerializeField] private SoilConfig _soilConfig;

	public override void InstallBindings()
	{
		Container.BindInstance(_soilConfig);
		Container.BindInterfacesAndSelfTo<SoilSystem>().AsSingle();
		Container.BindInterfacesAndSelfTo<SoilTilemapView>().FromComponentInHierarchy().AsSingle();
		Container.Bind<SoilDigController>().FromComponentInHierarchy().AsSingle();
	}
}
