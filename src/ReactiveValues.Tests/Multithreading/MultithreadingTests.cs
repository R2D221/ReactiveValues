using Signals.Tests;
using System.Diagnostics;

namespace ReactiveValues.Tests.Multithreading;

[TestClass]
public sealed class MultithreadingTests(TestContext testContext)
{
	[TestMethod(DisplayName = "Volatile works")]
	public async Task Test1()
	{
		var sw = Stopwatch.StartNew();
		var reactive = Reactive.Volatile(() => sw.Elapsed);

		var value1 = reactive.Value;

		await Task.Delay(100, testContext.CancellationToken);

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

		var throttled = Reactive.Throttle(myVolatile, TimeSpan.FromMilliseconds(200));
		var myEffect = new Effect(() => output = $"{throttled.Value}");

		watcher.Watch(myEffect);

		await Task.Delay(1100, testContext.CancellationToken);

		Assert(That(output) == "5");
	}

	[TestMethod(DisplayName = "Debounce works")]
	public async Task Test3()
	{
		TestWatcher watcher = null!;
		watcher = new TestWatcher(() => Task.Run(() => watcher.RunPending()));

		var input = new ReactiveValue<string>("");
		var debounced = Reactive.Debounce(() => input.Value, TimeSpan.FromMilliseconds(100));

		var output = "";

		var i = 0;
		var myEffect = new Effect(() =>
		{
			i++;
			output = $"User typed {debounced.Value} ({i})";
		});

		watcher.Watch(myEffect);

		Assert(That(output) == "User typed  (1)");

		input.Value += "A";
		await Task.Delay(200, testContext.CancellationToken);

		Assert(That(output) == "User typed A (2)");

		input.Value += "B";
		await Task.Delay(10, testContext.CancellationToken);

		input.Value += "C";
		await Task.Delay(10, testContext.CancellationToken);

		input.Value += "D";
		await Task.Delay(10, testContext.CancellationToken);

		input.Value += "E";
		await Task.Delay(200, testContext.CancellationToken);

		Assert(That(output) == "User typed ABCDE (3)");
	}
}
