// @formatter:off
using System;
using System.Collections.Generic;
using UnityEngine;
using PooledListenerDict = AeLa.Utilities.Eventful.PooledDictionary<string, AeLa.Utilities.Eventful.PooledList<System.Delegate>>;
using ListenerDict = System.Collections.Generic.Dictionary<string, AeLa.Utilities.Eventful.PooledList<System.Delegate>>;
// @formatter:on

namespace AeLa.Utilities.Eventful
{
	public static partial class Eventful
	{
		private const int defaultDictCapacity = 2048;
		private const int defaultInvocationListCapacity = 1024;
		private const int defaultQueuedActionsCapacity = 1024;

		private static readonly Queue<DeferredJob> queuedActions = new(defaultQueuedActionsCapacity);
		private static int invocationDepth;

		private enum ListenerOperationMode
		{
			Add,
			Remove,
			RemoveAll
		}

		private struct DeferredJob
		{
			private ListenerOperationMode mode;
			private GameObject target;
			private string e;
			private Delegate listener;
			private Dictionary<GameObject, PooledListenerDict> targetedListeners;
			private ListenerDict dict;

			public void Invoke()
			{
				switch (mode)
				{
					case ListenerOperationMode.Add when target is not null:
						AddListenerInternal(target, e, listener, targetedListeners);
						break;
					case ListenerOperationMode.Add:
						AddListenerInternal(e, listener, dict);
						break;
					case ListenerOperationMode.Remove when target is not null:
						RemoveListenerInternal(target, e, listener, targetedListeners);
						break;
					case ListenerOperationMode.Remove:
						RemoveListenerInternal(e, listener, dict);
						break;
					case ListenerOperationMode.RemoveAll when target is not null && e == null:
						RemoveAllListeners(target);
						break;
					case ListenerOperationMode.RemoveAll when target is null && e != null:
						RemoveAllListeners(e);
						break;
					case ListenerOperationMode.RemoveAll when target is not null && e != null:
						RemoveAllListeners(target, e);
						break;
					case ListenerOperationMode.RemoveAll:
						RemoveAllListeners();
						break;
					default:
						throw new ArgumentOutOfRangeException();
				}
			}

			public static DeferredJob Add(string e, Delegate listener, ListenerDict dict)
			{
				return new()
				{
					mode = ListenerOperationMode.Add,
					e = e,
					listener = listener,
					dict = dict
				};
			}

			public static DeferredJob Add(
				GameObject target, string e, Delegate listener,
				Dictionary<GameObject, PooledListenerDict> targetedListeners
			)
			{
				return new()
				{
					mode = ListenerOperationMode.Add,
					target = target,
					e = e,
					listener = listener,
					targetedListeners = targetedListeners
				};
			}

			public static DeferredJob Remove(string e, Delegate listener, ListenerDict dict)
			{
				return new()
				{
					mode = ListenerOperationMode.Remove,
					e = e,
					listener = listener,
					dict = dict
				};
			}

			public static DeferredJob Remove(
				GameObject target, string e, Delegate listener,
				Dictionary<GameObject, PooledListenerDict> targetedListeners
			)
			{
				return new()
				{
					mode = ListenerOperationMode.Remove,
					target = target,
					e = e,
					listener = listener,
					targetedListeners = targetedListeners
				};
			}

			public static DeferredJob RemoveAll(GameObject target = null, string e = null)
			{
				return new()
				{
					mode = ListenerOperationMode.RemoveAll,
					e = e,
					target = target
				};
			}
		}

		private static void AddListenerInternal(string e, Delegate listener, ListenerDict dict)
		{
			// queue add action to be executed after event invocation
			if (invocationDepth > 0)
			{
				queuedActions.Enqueue(DeferredJob.Add(e, listener, dict));
				return;
			}

			if (!dict.ContainsKey(e))
			{
				dict.Add(e, PooledList<Delegate>.Get());
			}

			dict[e].List.Add(listener);
		}

		private static void RemoveListenerInternal(string e, Delegate listener, ListenerDict dict)
		{
			// queue add action to be executed after event invocation
			if (invocationDepth > 0)
			{
				queuedActions.Enqueue(DeferredJob.Remove(e, listener, dict));
				return;
			}

			if (!dict.TryGetValue(e, out var list) || !list.List.Remove(listener))
			{
				Logging.Warn($"Could not remove listener for event {e} because it is not registered.");
				return;
			}

			if (list.List.Count == 0)
			{
				dict.Remove(e);
				list.Dispose();
			}
		}

		/// <summary>
		/// Removes all listeners subscribed to all events
		/// </summary>
		public static void RemoveAllListeners()
		{
			// queue add action to be executed after event invocation
			if (invocationDepth > 0)
			{
				queuedActions.Enqueue(DeferredJob.RemoveAll());
				return;
			}

			listeners.Clear();
			listenersWithParams.Clear();
			targetedListeners.Clear();
			targetedListenersWithParams.Clear();
		}

		/// <summary>
		/// Executes all actions queued during event invocation.
		/// </summary>
		private static void ExecuteActionQueue()
		{
			while (queuedActions.Count > 0)
			{
				queuedActions.Dequeue().Invoke();
			}
		}
	}
}