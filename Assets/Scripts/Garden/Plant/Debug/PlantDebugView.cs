#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Text;
using TMPro;
using UnityEngine;

public class PlantDebugView : MonoBehaviour
{
	[SerializeField] private GameObject _root;
	[SerializeField] private TMP_Text _text;

	private readonly StringBuilder _stringBuilder = new();

	private Plant _plant;

	public void SetPlant(Plant plant)
	{
		_plant = plant;
		Refresh();
	}

	public void Clear()
	{
		_plant = null;

		if (_text != null)
			_text.text = string.Empty;
	}

	public void SetVisible(bool isVisible)
	{
		_root.SetActive(isVisible);
	}


	public void Refresh()
	{
		if (_plant == null || _text == null)
			return;

		_stringBuilder.Clear();

		PlantState state = _plant.State;

		AppendLine("State", GetStateName(state));

		DateTime now = _plant.CurrentTime;
		DateTime growthTime = _plant.Data.GrowthTime;

		AppendLine("Current time", now.ToString("HH:mm:ss"));
		AppendLine("Growth time", growthTime.ToString("HH:mm:ss"));
		AppendLine(
			"Growth remaining",
			FormatTime(GetRemainingGrowthTime(state, now))
		);

		if (_plant.TryGetDecorator(out Fertilized fertilized))
		{
			AppendLine("Fertilizer", "Active");
			AppendLine("Multiplier", $"x{fertilized.AccelerationGrowth:0.##}");
			AppendLine(
				"Fertilizer remaining",
				FormatTime((fertilized.FertilizeTime - now).TotalSeconds)
			);
			AppendLine(
				"Acceleration applied",
				fertilized.IsAccelerationApplied.ToString()
			);
		}
		else
		{
			AppendLine("Fertilizer", "Inactive");
		}

		_text.text = _stringBuilder.ToString();
	}


	private string GetStateName(PlantState state)
	{
		if (state == null)
			return "None";

		if (state is StateDecorator decorator)
		{
			if (decorator.TryGetPlantState<Thirst>(out _))
				return nameof(Thirst);

			if (decorator.TryGetPlantState<Pest>(out _))
				return nameof(Pest);

			if (decorator.TryGetPlantState<WaitHarvest>(out _))
				return nameof(WaitHarvest);

			if (decorator.TryGetPlantState<Growth>(out _))
				return nameof(Growth);
		}

		return state.GetType().Name;
	}

	private void AppendLine(string title, string value)
	{
		_stringBuilder.Append(title);
		_stringBuilder.Append(": ");
		_stringBuilder.AppendLine(value);
	}

	private string FormatTime(double seconds)
	{
		if (seconds <= 0)
			return "00:00:00";

		var time = TimeSpan.FromSeconds(seconds);

		return time.TotalHours >= 1
			? $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}"
			: $"{time.Minutes:00}:{time.Seconds:00}";
	}

	private double GetRemainingGrowthTime(PlantState state, DateTime now)
	{
		DateTime referenceTime = now;

		if (state is Thirst)
		{
			referenceTime = _plant.Data.ThirstTime;
		}
		else if (state is Pest)
		{
			referenceTime = _plant.Data.PestTime;
		}
		else if (state is StateDecorator decorator)
		{
			if (decorator.TryGetPlantState<Thirst>(out _))
				referenceTime = _plant.Data.ThirstTime;
			else if (decorator.TryGetPlantState<Pest>(out _))
				referenceTime = _plant.Data.PestTime;
		}

		return Math.Max(
			0,
			(_plant.Data.GrowthTime - referenceTime).TotalSeconds
		);
	}
}
#endif