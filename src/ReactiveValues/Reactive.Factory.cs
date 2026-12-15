using ReactiveValues.Helpers;

namespace ReactiveValues;

partial class Reactive
{
	public static ReactiveFunc<T> FromProperty<T, TEventHandler>(
		Func<T> valueFunc,
		Func<Invalidator, TEventHandler> create,
		Action<TEventHandler> addHandler,
		Action<TEventHandler> removeHandler) where TEventHandler : Delegate
	{
		var invalidator = new Invalidator();

		var computed = new ReactiveFunc<T>(() =>
		{
			invalidator.Register();
			return valueFunc();
		});

		var handler = create(invalidator);

		computed.Watched += (_, _) => addHandler(handler);
		computed.Unwatched += (_, _) => removeHandler(handler);

		return computed;
	}

	public static ReactiveFunc<T> FromEvent<T, TEventHandler>(
		T initialValue,
		Func<ReactiveValue<T>, TEventHandler> create,
		Action<TEventHandler> addHandler,
		Action<TEventHandler> removeHandler) where TEventHandler : Delegate
	{
		var state = new ReactiveValue<T>(initialValue);

		var handler = create(state);

		state.Watched += (_, _) => addHandler(handler);
		state.Unwatched += (_, _) => removeHandler(handler);

		return new ReactiveFunc<T>(() => state.Value);
	}

	public static ReactiveFunc<T> Volatile<T>(Func<T> valueFunc)
	{
		var invalidator = new Invalidator();

		return new ReactiveFunc<T>(() =>
		{
			invalidator.Register();
			_ = Task.Run(() => invalidator.Invalidate());

			return valueFunc();
		});
	}

	public static ReactiveFunc<T> Throttle<T>(Func<T> valueFunc, TimeSpan interval) =>
		Throttle(new ReactiveFunc<T>(valueFunc), interval);

	public static ReactiveFunc<T> Throttle<T>(Reactive<T> reactive, TimeSpan interval)
	{
		var throttled = new ReactiveValue<T>(default!);

		var effect = new Effect(() => throttled.Value = reactive.Value);

		var watcher = new ThrottleWatcher(interval);
		watcher.Watch(effect);

		var result = new ReactiveFunc<T>(() =>
		{
			watcher.Activate();
			return throttled.Value;
		});

		return result;
	}

	private sealed class ThrottleWatcher : Watcher
	{
		private TaskCompletionSource<ValueTuple> activatedTask = new();
		private TaskCompletionSource<ValueTuple> notifiedTask = new();

		private readonly TimeSpan interval;
		private readonly PeriodicTimer timer;

		public ThrottleWatcher(TimeSpan interval)
		{
			this.interval = interval;
			timer = new PeriodicTimer(Timeout.InfiniteTimeSpan);

			_ = Task.Run(Run);
		}

		public void Activate() => _ = activatedTask.TrySetResult(default);

		protected internal override void OnNotified() => _ = notifiedTask.TrySetResult(default);

		private bool RunPending()
		{
			var didRun = false;

			foreach (var pending in GetPending())
			{
				pending.Run();
				didRun = true;
			}

			return didRun;
		}

		private async Task Run()
		{
			while (true)
			{
				timer.Period = Timeout.InfiniteTimeSpan;

				_ = await activatedTask.Task;
				activatedTask = new();

				timer.Period = interval;

				var shouldContinue =
					await timer.WaitForNextTickAsync();

				if (shouldContinue is false) { return; }

				while (true)
				{
					if (RunPending() is false)
					{
						_ = await notifiedTask.Task;
						notifiedTask = new();

						break;
					}

					var shouldContinue2 =
						await timer.WaitForNextTickAsync();

					if (shouldContinue2 is false) { return; }

					if (activatedTask.Task.IsCompleted is false)
					{
						break;
					}

					activatedTask = new();
				}
			}
		}
	}

	public static ReactiveFunc<T> Debounce<T>(Func<T> valueFunc, TimeSpan interval) =>
		Debounce(new ReactiveFunc<T>(valueFunc), interval);

	public static ReactiveFunc<T> Debounce<T>(ReactiveFunc<T> reactive, TimeSpan interval) =>
		Debounce(reactive, interval, TimeProvider.System);

	public static ReactiveFunc<T> Debounce<T>(Func<T> valueFunc, TimeSpan interval, TimeProvider timeProvider) =>
		Debounce(new ReactiveFunc<T>(valueFunc), interval, timeProvider);

	public static ReactiveFunc<T> Debounce<T>(Reactive<T> reactive, TimeSpan interval, TimeProvider timeProvider)
	{
		var debounced = new ReactiveValue<T>(default!);

		var watcher = new DebounceWatcher<T>(reactive, interval, timeProvider);

		return watcher.GetResult();
	}

	private sealed record CancellableTask(Task Task, CancellationTokenSource Cancellation);

	private sealed class DebounceWatcher<T> : Watcher
	{
		private readonly Reactive<T> reactive;
		private readonly TimeSpan interval;
		private readonly TimeProvider timeProvider;
		private TaskCompletionSource<ValueTuple> activatedTask;
		private CancellableTask delay;
		private T value;
		private readonly ReactiveValue<T> debounced;

		public DebounceWatcher(Reactive<T> reactive, TimeSpan interval, TimeProvider timeProvider)
		{
			this.reactive = reactive;
			this.interval = interval;
			this.timeProvider = timeProvider;
			this.activatedTask = new();
			this.delay = NewDelay(Timeout.InfiniteTimeSpan);

			_ = Task.Run(Run);

			value = default!;
			var effect = new Effect(() => this.value = reactive.Value);
			Watch(effect);

			debounced = new ReactiveValue<T>(value);
		}

		private CancellableTask NewDelay(TimeSpan delay)
		{
			var cancellation = new CancellationTokenSource();

			var task =
#if NET
				Task.Delay(delay, timeProvider, cancellation.Token)
#else
				timeProvider.Delay(delay, cancellation.Token)
#endif
				;

			return new CancellableTask(task, cancellation);
		}

		public void Activate() => _ = activatedTask.TrySetResult(default);

		protected internal override void OnNotified()
		{
			var oldDelay = Interlocked.Exchange(ref delay, NewDelay(interval));
			oldDelay.Cancellation.Cancel();
		}

		private void RunPending()
		{
			foreach (var pending in GetPending())
			{
				pending.Run();
			}
		}

		private async Task Run()
		{
			while (true)
			{
				_ = await activatedTask.Task;
				activatedTask = new();

				Retry:
				try
				{
					await delay.Task;
				}
				catch (OperationCanceledException)
				{
					goto Retry;
				}
				finally
				{
					RunPending();
				}

				var oldDelay = Interlocked.Exchange(ref delay, NewDelay(Timeout.InfiniteTimeSpan));
				oldDelay.Cancellation.Cancel();

				debounced.Value = value;
			}
		}

		public ReactiveFunc<T> GetResult() => new(() =>
		{
			Activate();
			return debounced.Value;
		});
	}

	public static Effect EventEffect(Reactive reactive, Action raiseEvent) =>
		reactive.EventEffect(raiseEvent);
}
