using System.Threading.Channels;

namespace Signals.Tests;

public sealed class TestSynchronizationContext(SynchronizationContext? previous) :
	SynchronizationContext, IDisposable
{
	public static TestSynchronizationContext Scope()
	{
		var previous = Current;
		var context = new TestSynchronizationContext(previous);
		SetSynchronizationContext(context);
		return context;
	}

	private readonly Channel<Action> queue = Channel.CreateUnbounded<Action>();

	public override void Send(SendOrPostCallback d, object? state) => throw new NotSupportedException();

	public override SynchronizationContext CreateCopy() => throw new NotSupportedException();

	public override void Post(SendOrPostCallback d, object? state)
	{
		_ = queue.Writer.TryWrite(() => d(state));
	}

	public void Dispose()
	{
		SetSynchronizationContext(previous);
	}

	public void RunQueue()
	{
		while (queue.Reader.TryRead(out var action))
		{
			action();
		}
	}

	public async Task<int> RunQueueAsync()
	{
		var i = 0;
		_ = await queue.Reader.WaitToReadAsync();

		while (queue.Reader.TryRead(out var action))
		{
			i++;
			action();
		}

		return i;
	}
}
