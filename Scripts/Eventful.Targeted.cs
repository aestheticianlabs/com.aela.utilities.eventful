// @formatter:off
using System;
using System.Collections.Generic;
using UnityEngine;
using PooledListenerDict = AeLa.Utilities.Eventful.PooledDictionary<string, AeLa.Utilities.Eventful.PooledList<System.Delegate>>;
// @formatter:on

namespace AeLa.Utilities.Eventful
{
	public static partial class Eventful
	{
		// @formatter:off
		private static readonly Dictionary<GameObject, PooledListenerDict> targetedListeners = new(defaultDictCapacity);
		private static readonly Dictionary<GameObject, PooledListenerDict> targetedListenersWithParams = new(defaultDictCapacity);
		// @formatter:on

		/// <summary>
		/// Sends an event without any parameters
		/// </summary>
		/// <param name="target">The target for this event</param>
		/// <param name="e">The name of the event to send</param>
		public static void Send(GameObject target, string e)
		{
			if (!target)
			{
				Send(e);
				return;
			}

			if (!targetedListeners.TryGetValue(target, out var listeners)) return;
			if (!listeners.Dictionary.TryGetValue(e, out var delegates)) return;

			invocationDepth++;
			try
			{
				foreach (var del in delegates.List)
				{
					del.DynamicInvoke();
				}
			}
			finally
			{
				invocationDepth--;
			}

			if (invocationDepth == 0)
			{
				ExecuteActionQueue();
			}
		}

		/// <summary>
		/// Sends an event with parameters
		/// </summary>
		/// <param name="target">The target for this event</param>
		/// <param name="e">The name of the event to send</param>
		/// <param name="args">The parameters to send with the event</param>
		public static void Send(GameObject target, string e, params object[] args)
		{
			if (!target)
			{
				Send(e, args);
				return;
			}

			if (!targetedListenersWithParams.TryGetValue(target, out var listeners)) return;
			if (!listeners.Dictionary.TryGetValue(e, out var delegates)) return;

			invocationDepth++;
			try
			{
				foreach (var del in delegates.List)
				{
					del.DynamicInvoke(args);
				}
			}
			finally
			{
				invocationDepth--;
			}

			Send(target, e);

			if (invocationDepth == 0)
			{
				ExecuteActionQueue();
			}
		}

		private static void AddListenerInternal(
			GameObject target, string e, Delegate listener, Dictionary<GameObject, PooledListenerDict> targetsDict
		)
		{
			// queue add action to be executed after event invocation
			if (invocationDepth > 0)
			{
				queuedActions.Enqueue(DeferredJob.Add(target, e, listener, targetsDict));
				return;
			}

			if (!target)
			{
				AddListenerInternal(e, listener, listeners);

				return;
			}

			if (!targetsDict.ContainsKey(target))
			{
				targetsDict.Add(target, PooledListenerDict.Get());
			}

			AddListenerInternal(e, listener, targetsDict[target].Dictionary);
		}

		/// <summary>
		/// Adds a listener for event <paramref name="e"/>
		/// </summary>
		/// <param name="target">The target for this event</param>
		/// <param name="e">The event to listen for</param>
		/// <param name="listener">The function to be called when <paramref name="e"/> is sent</param>
		public static void AddListener(GameObject target, string e, Action listener) =>
			AddListenerInternal(target, e, listener, targetedListeners);

		/// <inheritdoc cref="AddListener(GameObject, string, Action)"/>
		public static void AddListener<T>(GameObject target, string e, Action<T> listener) =>
			AddListenerInternal(target, e, listener, targetedListenersWithParams);

		/// <inheritdoc cref="AddListener(GameObject, string, Action)"/>
		public static void AddListener<T1, T2>(GameObject target, string e, Action<T1, T2> listener) =>
			AddListenerInternal(target, e, listener, targetedListenersWithParams);

		/// <inheritdoc cref="AddListener(GameObject, string, Action)"/>
		public static void AddListener<T1, T2, T3>(GameObject target, string e, Action<T1, T2, T3> listener) =>
			AddListenerInternal(target, e, listener, targetedListenersWithParams);

		/// <inheritdoc cref="AddListener(GameObject, string, Action)"/>
		public static void AddListener<T1, T2, T3, T4>(GameObject target, string e, Action<T1, T2, T3, T4> listener) =>
			AddListenerInternal(target, e, listener, targetedListenersWithParams);

		/// <inheritdoc cref="AddListener(GameObject, string, Action)"/>
		public static void AddListener<T1, T2, T3, T4, T5>(
			GameObject target, string e, Action<T1, T2, T3, T4, T5> listener
		) =>
			AddListenerInternal(target, e, listener, targetedListenersWithParams);

		private static void RemoveListenerInternal(
			GameObject target, string e, Delegate listener, Dictionary<GameObject, PooledListenerDict> targetedListeners
		)
		{
			// queue remove action to be executed after event invocation
			if (invocationDepth > 0)
			{
				queuedActions.Enqueue(DeferredJob.Remove(target, e, listener, targetedListeners));
				return;
			}

			// is null check prevents leaked managed shells when target has been destroyed but we're still tracking it
			if (!target && target is null)
			{
				RemoveListenerInternal(
					e, listener,
					targetedListeners == targetedListenersWithParams ? listenersWithParams : Eventful.listeners
				);

				return;
			}

			if (!targetedListeners.TryGetValue(target, out var listeners)) return;

			RemoveListenerInternal(e, listener, listeners.Dictionary);

			// release target reference
			if (listeners.Dictionary.Count == 0)
			{
				targetedListeners.Remove(target);
				listeners.Dispose();
			}
		}

		/// <summary>
		/// Removes the <paramref name="listener"/> for event <paramref name="e"/>
		/// </summary>
		/// <param name="target">The target for this event</param>
		/// <param name="e">The event to stop listening for</param>
		/// <param name="listener">The listener to remove</param>
		public static void RemoveListener(GameObject target, string e, Action listener) =>
			RemoveListenerInternal(target, e, listener, targetedListeners);

		/// <inheritdoc cref="RemoveListener(GameObject, string, Action)"/>
		public static void RemoveListener<T>(GameObject target, string e, Action<T> listener) =>
			RemoveListenerInternal(target, e, listener, targetedListenersWithParams);

		/// <inheritdoc cref="RemoveListener(GameObject, string, Action)"/>
		public static void RemoveListener<T1, T2>(GameObject target, string e, Action<T1, T2> listener) =>
			RemoveListenerInternal(target, e, listener, targetedListenersWithParams);

		/// <inheritdoc cref="RemoveListener(GameObject, string, Action)"/>
		public static void RemoveListener<T1, T2, T3>(GameObject target, string e, Action<T1, T2, T3> listener) =>
			RemoveListenerInternal(target, e, listener, targetedListenersWithParams);

		/// <inheritdoc cref="RemoveListener(GameObject, string, Action)"/>
		public static void RemoveListener<T1, T2, T3, T4>(
			GameObject target, string e, Action<T1, T2, T3, T4> listener
		) =>
			RemoveListenerInternal(target, e, listener, targetedListenersWithParams);

		/// <inheritdoc cref="RemoveListener(GameObject, string, Action)"/>
		public static void RemoveListener<T1, T2, T3, T4, T5>(
			GameObject target, string e, Action<T1, T2, T3, T4, T5> listener
		) =>
			RemoveListenerInternal(target, e, listener, targetedListenersWithParams);

		/// <summary>
		/// Removes all listeners for the provided target
		/// </summary>
		/// <param name="target">The target to remove listeners for</param>
		public static void RemoveAllListeners(GameObject target)
		{
			// queue add action to be executed after event invocation
			if (invocationDepth > 0)
			{
				queuedActions.Enqueue(DeferredJob.RemoveAll(target));
				return;
			}

			targetedListeners.Remove(target);
			targetedListenersWithParams.Remove(target);
		}

		/// <summary>
		/// Removes all listeners for the provided event on the target
		/// </summary>
		/// <param name="target">The target object</param>
		/// <param name="e">The event name</param>
		public static void RemoveAllListeners(GameObject target, string e)
		{
			// queue add action to be executed after event invocation
			if (invocationDepth > 0)
			{
				queuedActions.Enqueue(DeferredJob.RemoveAll(target, e));
				return;
			}

			if (targetedListeners.TryGetValue(target, out var listeners))
			{
				listeners.Dictionary.Remove(e);
				if (listeners.Dictionary.Count == 0)
				{
					targetedListeners.Remove(target);
					listeners.Dispose();
				}
			}

			if (targetedListenersWithParams.TryGetValue(target, out listeners))
			{
				listeners.Dictionary.Remove(e);
				if (listeners.Dictionary.Count == 0)
				{
					targetedListenersWithParams.Remove(target);
					listeners.Dispose();
				}
			}
		}
	}
}