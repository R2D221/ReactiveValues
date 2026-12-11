using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace ReactiveValues.DataTypes;

public abstract partial class ReactiveObject
{
	private readonly ConcurrentDictionary<string, ReactiveProperty> properties = new();

	//private readonly ConditionalWeakTable<Delegate, Reactive> debounces = new();
	//private readonly ConditionalWeakTable<Delegate, Reactive> throttles = new();

	//protected T Debounce<T>(Func<T> expr, TimeSpan interval)
	//{
	//	var result =
	//		(ReactiveFunc<T>)debounces.GetValue(
	//			expr,
	//			expr => Reactive.Debounce(new ReactiveFunc<T>((Func<T>)expr), interval));

	//	return result.Value;
	//}

	//protected T Throttle<T>(Func<T> expr, TimeSpan interval)
	//{
	//	var result =
	//		(ReactiveFunc<T>)throttles.GetValue(
	//			expr,
	//			expr => Reactive.Throttle(new ReactiveFunc<T>((Func<T>)expr), interval));

	//	return result.Value;
	//}

	protected ReactiveProperty<T> Property<T>(Expression<Func<T>> expr, [CallerMemberName] string? name = null)
	{
		var notNullName =
			Debugger.IsAttached
			? (name ?? throw new ArgumentNullException(nameof(name)))
			: name!;

		return (ReactiveProperty<T>)properties.GetOrAdd(notNullName,
			name =>
			{
				if (Debugger.IsAttached)
				{
					_ =
						expr.Body is MemberExpression
						{
							Member: PropertyInfo property,
							Expression: ConstantExpression
							{
								Value: var value
							},
						}
						&& value == this
						&& property.Name == name
						? true
						: throw new InvalidOperationException($"Invalid expression '{expr}' for property '{name}'.");
				}

				return new ReactiveProperty<T>(this, name);
			});
	}
}
