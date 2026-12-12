using Signals.Tests;
using System.Diagnostics;

namespace ReactiveValues.Tests.Multithreading;

[TestClass]
public sealed class MultithreadingTests
{
	[TestMethod(DisplayName = "Volatile works")]
	public async Task Test1()
	{
		var sw = Stopwatch.StartNew();
		var reactive = Reactive.Volatile(() => sw.Elapsed);

		var value1 = reactive.Value;

		await Task.Delay(100);

		var value2 = reactive.Value;

		Assert(That(value1) != value2);
	}

	private static ReactiveFunc<int> VolatileCounter()
	{
		var counter = 0;
		return Reactive.Volatile(() => counter++);
	}


	[TestMethod(DisplayName = "Throttle works")]
	public async Task Test2()
	{
		TestWatcher watcher = null!;
		watcher = new TestWatcher(() => Task.Run(() => watcher.RunPending()));

		var myVolatile = VolatileCounter();
		string output = "";

		var throttled = Reactive.Throttle(myVolatile, TimeSpan.FromMilliseconds(100));
		var myEffect = new Effect(() => output = $"{throttled.Value}");

		watcher.Watch(myEffect);

		await Task.Delay(550);

		_ = await new TaskCompletionSource<ValueTuple>().Task;
		Assert(That(output) == "5");
	}

	public async Task Test3()
	{
		TestWatcher watcher = null!;
		watcher = new TestWatcher(() => Task.Run(() => watcher.RunPending()));

		var myVolatile = VolatileCounter();
		string output = "";

		//var debounced = Reactive.Debounce(myVolatile, TimeSpan.FromMilliseconds(100));
		//var myEffect = new Effect(() => output = $"{debounced.Value}");
	}
}