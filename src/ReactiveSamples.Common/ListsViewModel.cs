using ReactiveValues.DataTypes;
using System.Windows.Input;

namespace ReactiveSamples.Common;

public sealed class ListsViewModel : ReactiveObject
{
	public string NewItem
	{
		get => Property(() => NewItem).Default(() => "").Get();
		set => Property(() => NewItem).Set(value);
	}

	public ReactiveList<string> LeftItems =>
		Property(() => LeftItems)
		.Default(() => [])
		.Get();

	public int LeftIndex
	{
		get => Property(() => LeftIndex).Default(() => -1).Get();
		set => Property(() => LeftIndex).Set(value);
	}

	public ReactiveList<string> RightItems =>
		Property(() => RightItems)
		.Default(() => [])
		.Get();

	public int RightIndex
	{
		get => Property(() => RightIndex).Default(() => -1).Get();
		set => Property(() => RightIndex).Set(value);
	}

	public ICommand AddItemCommand => field ??= new ReactiveCommand(
		() => NewItem.Length > 0,
		() =>
		{
			LeftItems.Add(NewItem);
			NewItem = "";
		});

	public ICommand MoveRightCommand => field ??= new ReactiveCommand(
		() => LeftIndex > -1,
		() =>
		{
			var leftItem = LeftItems.GetAt(LeftIndex);

			LeftItems.Remove(leftItem);
			RightItems.AddLast(leftItem);
		});

	public ICommand MoveLeftCommand => field ??= new ReactiveCommand(
		() => RightIndex > -1,
		() =>
		{
			var rightItem = RightItems.GetAt(RightIndex);

			RightItems.Remove(rightItem);
			LeftItems.AddLast(rightItem);
		});
}
