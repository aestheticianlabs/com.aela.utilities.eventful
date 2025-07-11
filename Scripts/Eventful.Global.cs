using System;
using System.Collections.Generic;

namespace AeLa.Utilities.Eventful
{
	public static partial class Eventful
	{
		private static readonly Dictionary<string, PooledList<Delegate>> listeners = new(defaultDictCapacity);
		private static readonly Dictionary<string, PooledList<Delegate>> listenersWithParams = new(defaultDictCapacity);

		/// <summary>
		/// Sends an event without any parameters
		/// </summary>
		/// <param name="e">The name of the event to send</param>
		public static void Send(string e)
		{
			if (!listeners.ContainsKey(e)) return;

			invocationDepth++;

			try
			{
				foreach (var del in listeners[e].List)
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
		/// <param name="e">The name of the event to send</param>
		/// <param name="args">The parameters to send with the event</param>
		public static void Send(string e, params object[] args)
		{
			if (listenersWithParams.TryGetValue(e, out var listeners))
			{
				invocationDepth++;

				try
				{
					foreach (var del in listeners.List)
					{
						del.DynamicInvoke(args);
					}
				}
				finally
				{
					invocationDepth--;
				}
			}

			Send(e);

			if (invocationDepth == 0)
			{
				ExecuteActionQueue();
			}
		}

		/// <summary>
		/// Adds a listener for event <paramref name="e"/>
		/// </summary>
		/// <param name="e">The event to listen for</param>
		/// <param name="listener">The function to be called when <paramref name="e"/> is sent</param>
		public static void AddListener(string e, Action listener) =>
			AddListenerInternal(e, listener, listeners);

		/// <inheritdoc cref="AddListener(string, Action)"/>
		public static void AddListener<T>(string e, Action<T> listener) =>
			AddListenerInternal(e, listener, listenersWithParams);

		/// <inheritdoc cref="AddListener(string, Action)"/>
		public static void AddListener<T1, T2>(string e, Action<T1, T2> listener) =>
			AddListenerInternal(e, listener, listenersWithParams);

		/// <inheritdoc cref="AddListener(string, Action)"/>
		public static void AddListener<T1, T2, T3>(string e, Action<T1, T2, T3> listener) =>
			AddListenerInternal(e, listener, listenersWithParams);

		/// <inheritdoc cref="AddListener(string, Action)"/>
		public static void AddListener<T1, T2, T3, T4>(string e, Action<T1, T2, T3, T4> listener) =>
			AddListenerInternal(e, listener, listenersWithParams);

		/// <inheritdoc cref="AddListener(string, Action)"/>
		public static void AddListener<T1, T2, T3, T4, T5>(string e, Action<T1, T2, T3, T4, T5> listener) =>
			AddListenerInternal(e, listener, listenersWithParams);

		/// <summary>
		/// Removes the <paramref name="listener"/> for event <paramref name="e"/>
		/// </summary>
		/// <param name="e">The event to stop listening for</param>
		/// <param name="listener">The listener to remove</param>
		public static void RemoveListener(string e, Action listener) =>
			RemoveListenerInternal(e, listener, listeners);

		/// <inheritdoc cref="RemoveListener(string, Action)"/>
		public static void RemoveListener<T>(string e, Action<T> listener) =>
			RemoveListenerInternal(e, listener, listenersWithParams);

		/// <inheritdoc cref="RemoveListener(string, Action)"/>
		public static void RemoveListener<T1, T2>(string e, Action<T1, T2> listener) =>
			RemoveListenerInternal(e, listener, listenersWithParams);

		/// <inheritdoc cref="RemoveListener(string, Action)"/>
		public static void RemoveListener<T1, T2, T3>(string e, Action<T1, T2, T3> listener) =>
			RemoveListenerInternal(e, listener, listenersWithParams);

		/// <inheritdoc cref="RemoveListener(string, Action)"/>
		public static void RemoveListener<T1, T2, T3, T4>(string e, Action<T1, T2, T3, T4> listener) =>
			RemoveListenerInternal(e, listener, listenersWithParams);

		/// <inheritdoc cref="RemoveListener(string, Action)"/>
		public static void RemoveListener<T1, T2, T3, T4, T5>(string e, Action<T1, T2, T3, T4, T5> listener) =>
			RemoveListenerInternal(e, listener, listenersWithParams);


		/// <summary>
		/// Removes all listeners subscribed to event <paramref name="e"/>
		/// </summary>
		/// <param name="e">The target event</param>
		public static void RemoveAllListeners(string e)
		{
			// queue add action to be executed after event invocation
			if (invocationDepth > 0)
			{
				queuedActions.Enqueue(DeferredJob.RemoveAll(e: e));
				return;
			}

			listeners.Remove(e);
			listenersWithParams.Remove(e);
		}
	}
}