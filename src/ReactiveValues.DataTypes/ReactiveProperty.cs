namespace ReactiveValues.DataTypes;

public abstract class ReactiveProperty
{
	private protected ReactiveProperty() { }

	internal abstract Reactive Reactive { get; }
}

public sealed class ReactiveProperty<T>(ReactiveObject owner, string name) : ReactiveProperty
{
	private Reactive<T>? reactive;

	internal override Reactive Reactive => reactive ?? throw new ArgumentNullException(nameof(reactive));

	public void Set(T value)
	{
		if (reactive is null)
		{
			reactive = new ReactiveValue<T>(value);
		}
		else
		{
			((ReactiveValue<T>)reactive).Value = value;
		}
	}

	public void Set(T value, Action<T> setter)
	{
		using (Reactive.Defer())
		{
			setter(value);
		}
	}

	public T? Get()
	{
		reactive ??= new ReactiveValue<T>(default!);
		owner.HookPropertyChanged(name, reactive);
		return reactive.Value;
	}

	public Constraint Default(Func<T> defaultValue)
	{
		reactive ??= new ReactiveValue<T>(defaultValue());
		owner.HookPropertyChanged(name, reactive);
		return new(reactive);
	}

	public Constraint Required() =>
		Default(() => throw new InvalidOperationException($"Property '{name}' was not set."));

	public readonly struct Constraint(Reactive<T> reactive)
	{
		public T Get() => reactive.Value;
	}

	public T Get(Func<T> getter)
	{
		reactive ??= new ReactiveFunc<T>(getter);
		owner.HookPropertyChanged(name, reactive);
		return reactive.Value;
	}

	//public T Volatile(Func<T> getter)
	//{
	//	reactive ??= Reactive.Volatile(getter);
	//	owner.HookPropertyChanged(name, reactive);
	//	return reactive.Value;
	//}

	//public T Throttled(Func<T> getter)
	//{
	//	reactive ??= Reactive.Throttle(getter);
	//	owner.HookPropertyChanged(name, reactive);
	//	return reactive.Value;
	//}
}
