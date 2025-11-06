// @formatter:off
using System;
using System.Collections.Generic;
using UnityEngine;
using PooledParamlessListenerDict = AeLa.Utilities.Eventful.PooledDictionary<string, AeLa.Utilities.Eventful.EventList>;
using PooledTypedListenerDict = AeLa.Utilities.Eventful.PooledDictionary<System.Type, object>;
// @formatter:on

namespace AeLa.Utilities.Eventful
{
	public static partial class Eventful
	{
		// @formatter:off
		private static readonly Dictionary<GameObject, PooledParamlessListenerDict> targetedParamlessListeners = new(Constants.DefaultDictCapacity);
		private static readonly Dictionary<GameObject, PooledTypedListenerDict> targetedTypedListeners = new(Constants.DefaultDictCapacity);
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

			if (!targetedParamlessListeners.TryGetValue(target, out var listeners)) return;

			SendInternal(e, listeners.Dictionary);
		}

		public static void Send<TEvent>(GameObject target, TEvent e) where TEvent : struct
		{
			if (!target)
			{
				Send(e);
				return;
			}

			if (!targetedTypedListeners.TryGetValue(target, out var listeners)) return;

			SendInternal(e, listeners.Dictionary);
		}

		public static void AddListener(GameObject target, string e, Action listener)
		{
			if (!target)
			{
				AddListenerInternal(e, listener, paramlessListeners);
				return;
			}

			if (!targetedParamlessListeners.TryGetValue(target, out var pooledDict))
			{
				pooledDict = PooledParamlessListenerDict.Get();
				targetedParamlessListeners.Add(target, pooledDict);
			}

			AddListenerInternal(e, listener, pooledDict.Dictionary);
		}

		public static void AddListener<TEvent>(GameObject target, EventDelegate<TEvent> listener) where TEvent : struct
		{
			if (!target)
			{
				AddListenerInternal(listener, typedListeners);
				return;
			}

			if (!targetedTypedListeners.TryGetValue(target, out var pooledDict))
			{
				pooledDict = PooledTypedListenerDict.Get();
				targetedTypedListeners.Add(target, pooledDict);
			}

			AddListenerInternal(listener, pooledDict.Dictionary);
		}

		public static void RemoveListener(GameObject target, string e, Action listener)
		{
			// is null check prevents leaked managed shells when target has been destroyed but we're still tracking it
			if (!target && target is null)
			{
				RemoveListenerInternal(e, listener, paramlessListeners);
				return;
			}

			if (!targetedParamlessListeners.TryGetValue(target, out var listeners)) return;

			RemoveListenerInternal(e, listener, listeners.Dictionary);

			// release target reference if it has no listeners
			if (listeners.Dictionary.Count == 0)
			{
				targetedParamlessListeners.Remove(target);
				listeners.Dispose();
			}
		}

		public static void RemoveListener<TEvent>(GameObject target, EventDelegate<TEvent> listener)
			where TEvent : struct
		{
			// is null check prevents leaked managed shells when target has been destroyed but we're still tracking it
			if (!target && target is null)
			{
				RemoveListenerInternal(listener, typedListeners);
				return;
			}

			if (!targetedTypedListeners.TryGetValue(target, out var listeners)) return;

			RemoveListenerInternal(listener, listeners.Dictionary);

			// release target reference if it has no listeners
			if (listeners.Dictionary.Count == 0)
			{
				targetedParamlessListeners.Remove(target);
				listeners.Dispose();
			}
		}

		/// <summary>
		/// Removes all listeners for the provided target
		/// </summary>
		/// <param name="target">The target to remove listeners for</param>
		public static void RemoveAllListeners(GameObject target)
		{
			if (targetedParamlessListeners.TryGetValue(target, out var paramlessListeners))
			{
				RemoveAllListenersInternal(paramlessListeners.Dictionary);
				targetedParamlessListeners.Remove(target);
			}

			if (targetedTypedListeners.TryGetValue(target, out var typedListeners))
			{
				RemoveAllListenersInternal(typedListeners.Dictionary);
				targetedTypedListeners.Remove(target);
			}
		}

		/// <summary>
		/// Removes all listeners for the provided event on the target
		/// </summary>
		/// <param name="target">The target object</param>
		/// <param name="e">The event name</param>
		public static void RemoveAllListeners(GameObject target, string e)
		{
			if (!targetedParamlessListeners.TryGetValue(target, out var listeners)) return;
			RemoveAllListenersInternal(e, listeners.Dictionary);

			if (listeners.Dictionary.Count == 0)
			{
				targetedParamlessListeners.Remove(target);
				listeners.Dispose();
			}
		}

		public static void RemoveAllListeners<TEvent>(GameObject target) where TEvent : struct
		{
			if (!targetedTypedListeners.TryGetValue(target, out var listeners)) return;
			RemoveAllListenersInternal(listeners.Dictionary);
			if (listeners.Dictionary.Count == 0)
			{
				targetedTypedListeners.Remove(target);
				listeners.Dispose();
			}
		}

		private static void ClearDict(Dictionary<GameObject, PooledParamlessListenerDict> dict)
		{
			foreach (var listeners in dict.Values)
			{
				ClearDict(listeners.Dictionary);
				listeners.Dispose();
			}

			dict.Clear();
		}

		private static void ClearDict(Dictionary<GameObject, PooledTypedListenerDict> dict)
		{
			foreach (var listeners in dict.Values)
			{
				ClearDict(listeners.Dictionary);
				listeners.Dispose();
			}

			dict.Clear();
		}
	}
}