using ReactiveValues.DataTypes;

namespace ReactiveSamples.Common;

public sealed class ViewModel : ReactiveObject
{
	public string GivenName
	{
		get => Property(() => GivenName).Default(() => "Arturo").Get();
		set => Property(() => GivenName).Set(value);
	}

	public string FamilyName
	{
		get => Property(() => FamilyName).Default(() => "Torres").Get();
		set => Property(() => FamilyName).Set(value);
	}

	public string FullName =>
		Property(() => FullName)
		.Get(() => $"{GivenName} {FamilyName}");

	public int Age
	{
		get => Property(() => Age).Default(() => 0).Get();
		set => Property(() => Age).Set(value);
	}

	public ReactiveList<string> Items
	{
		get => Property(() => Items).Default(() => ["A", "B", "C", "D"]).Get();
		set => Property(() => Items).Set(value);
	}
}
