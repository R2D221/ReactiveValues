using Microsoft.Extensions.Time.Testing;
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
		var syncContext = new TestSynchronizationContext(SynchronizationContext.Current);
		var fakeTimeProvider = new FakeTimeProvider();

		TestWatcher watcher = null!;
		watcher = new TestWatcher(() => syncContext.Post(_ => watcher.RunPending(), null));
		//watcher = new TestWatcher(() => Task.Run(() => watcher.RunPending()));

		var input = new ReactiveValue<string>("");
		var debounced = Reactive.Debounce(() => input.Value, TimeSpan.FromMilliseconds(100), fakeTimeProvider);

		var output = "";

		var action = ProxyAction.For(() =>
			output = $"User typed [{debounced.Value}]"
		);

		var myEffect = new Effect(action.Invoke);

		watcher.Watch(myEffect);

		Assert(That(output) == "User typed []");
		Assert(That(action.TimesCalled) == 1);

		input.Value += "A";
		fakeTimeProvider.Advance(TimeSpan.FromMilliseconds(101));

		Assert(That(await syncContext.RunQueueAsync()) == 1);

		Assert(That(output) == "User typed [A]");
		Assert(That(action.TimesCalled) == 2);

		input.Value += "B";
		fakeTimeProvider.Advance(TimeSpan.FromMilliseconds(99));
		input.Value += "C";
		fakeTimeProvider.Advance(TimeSpan.FromMilliseconds(99));

		//await syncContext.RunQueueAsync();

		Assert(That(output) == "User typed [A]");
		Assert(That(action.TimesCalled) == 2);

		input.Value += "D";
		fakeTimeProvider.Advance(TimeSpan.FromMilliseconds(99));
		input.Value += "E";
		fakeTimeProvider.Advance(TimeSpan.FromMilliseconds(101));

		Assert(That(await syncContext.RunQueueAsync()) == 1);

		Assert(That(output) == "User typed [ABCDE]");
		Assert(That(action.TimesCalled) == 3);
	}
}
