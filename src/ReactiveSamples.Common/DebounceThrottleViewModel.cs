using ReactiveValues.DataTypes;

namespace ReactiveSamples.Common;

public sealed partial class DebounceThrottleViewModel : ReactiveObject
{
	public int IntervalMs
	{
		get => Property(() => IntervalMs).Default(() => 100).Get();
		set => Property(() => IntervalMs).Set(value);
	}

	public TimeSpan Interval =>
		Property(() => Interval)
		.Get(() => TimeSpan.FromMilliseconds(IntervalMs));

	public string Input
	{
		get => Property(() => Input).Default(() => "").Get();
		set => Property(() => Input).Set(value);
	}

	//public string DebouncedInput => Computed(() => DebouncedInput,
	//	() => Debounce(() => Input, Interval));

	//public string ThrottledInput => Computed(() => ThrottledInput,
	//	() => Throttle(() => Input, Interval));
}
