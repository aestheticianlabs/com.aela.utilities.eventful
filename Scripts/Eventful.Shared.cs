// @formatter:off
using System;
using System.Collections.Generic;
using ParamlessListenerDict = System.Collections.Generic.Dictionary<string, AeLa.Utilities.Eventful.EventList>;
using TypedListenerDict = System.Collections.Generic.Dictionary<System.Type, object>;
// @formatter:on

namespace AeLa.Utilities.Eventful
{
	public static partial class Eventful
	{
		private static readonly HashSet<(string, ParamlessListenerDict)> paramlessRemoveAllJobs = new();
		private static readonly HashSet<(Type, TypedListenerDict)> typedRemoveAllJobs = new();
		private static readonly HashSet<object> dictsInvoking = new();

		private static void ExecuteDeferredActions(string e, ParamlessListenerDict dict)
		{
			if (paramlessRemoveAllJobs.Remove((e, dict))) RemoveAllListenersInternal(e, dict);
			if (paramlessRemoveAllJobs.Remove((null, dict))) RemoveAllListenersInternal(dict);
		}

		private static void ExecuteDeferredActions<TEvent>(TypedListenerDict dict) where TEvent : struct
		{
			if (typedRemoveAllJobs.Remove((typeof(TEvent), dict))) RemoveAllListenersInternal<TEvent>(dict);
			if (typedRemoveAllJobs.Remove((null, dict))) RemoveAllListenersInternal(dict);
		}

		private static void SendInternal(string e, ParamlessListenerDict dict)
		{
			if (!TryGetEventList(e, dict, out var list)) return;

			dictsInvoking.Add(dict);

			list.Send();

			dictsInvoking.Remove(dict);
			ExecuteDeferredActions(e, dict);
		}

		private static void SendInternal<TEvent>(TEvent e, TypedListenerDict dict) where TEvent : struct
		{
			if (!TryGetEventList<TEvent>(dict, out var list)) return;

			dictsInvoking.Add(dict);

			list.Send(e);

			dictsInvoking.Remove(dict);
			ExecuteDeferredActions<TEvent>(dict);
		}

		private static void AddListenerInternal(string e, Action listener, ParamlessListenerDict dict)
		{
			GetOrCreateEventList(e, dict).Add(listener);
		}

		private static void AddListenerInternal<TEvent>(Action<TEvent> listener, TypedListenerDict dict)
			where TEvent : struct
		{
			GetOrCreateEventList<TEvent>(dict).Add(listener);
		}

		private static void RemoveListenerInternal(string e, Action listener, ParamlessListenerDict dict)
		{
			if (!TryGetEventList(e, dict, out var list) || !list.Remove(listener))
			{
				Logging.Warn($"Could not remove listener for event {e} because it is not registered.");
				return;
			}

			if (DisposeIfEmpty(list))
			{
				dict.Remove(e);
			}
		}

		private static void RemoveListenerInternal<TEvent>(Action<TEvent> listener, TypedListenerDict dict)
			where TEvent : struct
		{
			var e = typeof(TEvent);
			if (!TryGetEventList<TEvent>(dict, out var list) || !list.Remove(listener))
			{
				Logging.Warn($"Could not remove listener for event {typeof(TEvent)} because it is not registered.");
				return;
			}

			if (DisposeIfEmpty(list))
			{
				dict.Remove(e);
			}
		}

		private static void RemoveAllListenersInternal(string e, ParamlessListenerDict dict)
		{
			if (!TryGetEventList(e, dict, out var list))
			{
				return;
			}

			if (list.IsInvoking)
			{
				paramlessRemoveAllJobs.Add((e, dict));
				return;
			}

			list.Dispose();
			dict.Remove(e);
		}

		private static void RemoveAllListenersInternal<TEvent>(TypedListenerDict dict) where TEvent : struct
		{
			if (!TryGetEventList<TEvent>(dict, out var list))
			{
				return;
			}

			if (list.IsInvoking)
			{
				typedRemoveAllJobs.Add((typeof(TEvent), dict));
				return;
			}

			list.Dispose();
			dict.Remove(typeof(TEvent));
		}

		private static void RemoveAllListenersInternal(ParamlessListenerDict dict)
		{
			if (dictsInvoking.Contains(dict))
			{
				paramlessRemoveAllJobs.Add((null, dict));
				return;
			}

			foreach (var list in dict.Values)
			{
				if (list.IsInvoking)
				{
					throw new InvalidOperationException($"Can not remove all listeners while event list is being invoked");
				}

				list.Dispose();
			}

			dict.Clear();
		}

		private static void RemoveAllListenersInternal(TypedListenerDict dict)
		{
			if (dictsInvoking.Contains(dict))
			{
				typedRemoveAllJobs.Add((null, dict));
				return;
			}

			foreach (var listObj in dict.Values)
			{
				((IDisposable)listObj).Dispose();
			}

			dict.Clear();
		}

		private static bool DisposeIfEmpty(IEventList list)
		{
			if (list.IsEmpty)
			{
				list.Dispose();
				return true;
			}

			return false;
		}

		/// <summary>
		/// Removes all listeners subscribed to all events
		/// </summary>
		public static void RemoveAllListeners()
		{
			// queue add action to be executed after event invocation
			ClearDict(paramlessListeners);
			ClearDict(typedListeners);
			ClearDict(targetedParamlessListeners);
			ClearDict(targetedTypedListeners);
		}

		private static void ClearDict(ParamlessListenerDict dict)
		{
			foreach (var pooledList in dict.Values)
			{
				pooledList.Dispose();
			}

			dict.Clear();
		}

		private static void ClearDict(TypedListenerDict dict)
		{
			foreach (var listObj in dict.Values)
			{
				((IDisposable)listObj).Dispose();
			}

			dict.Clear();
		}

		/// <summary>
		/// Attempts to get the invocation list for the provided event
		/// </summary>
		/// <param name="e">The target event</param>
		/// <param name="list">The resulting list (if any)</param>
		/// <returns>Whether a list for the event exists</returns>
		private static bool TryGetEventList(string e, ParamlessListenerDict dict, out EventList list)
		{
			return dict.TryGetValue(e, out list);
		}

		/// <summary>
		/// Attempts to get the invocation list for the provided event
		/// </summary>
		/// <typeparam name="TEvent">The target event</typeparam>
		/// <param name="list">The resulting list (if any)</param>
		/// <returns>Whether a list for the event exists</returns>
		private static bool TryGetEventList<TEvent>(TypedListenerDict dict, out EventList<TEvent> list)
			where TEvent : struct
		{
			if (dict.TryGetValue(typeof(TEvent), out var listObj))
			{
				list = (EventList<TEvent>)listObj;
				return true;
			}

			list = null;
			return false;
		}

		/// <summary>
		/// Gets an existing invocation list for the event, or creates a new one if none exists
		/// </summary>
		/// <param name="e">The target event</param>
		/// <returns>The invocation list for the event</returns>
		private static EventList GetOrCreateEventList(string e, ParamlessListenerDict dict)
		{
			if (!TryGetEventList(e, dict, out var list))
			{
				// list = PooledList<Action>.Get();
				// todo: pool
				list = new();
				dict.Add(e, list);
			}

			return list;
		}

		/// <summary>
		/// Gets an existing invocation list for the event, or creates a new one if none exists
		/// </summary>
		/// <typeparam name="TEvent">The target event</typeparam>
		/// <returns>The invocation list for the event</returns>
		private static EventList<TEvent> GetOrCreateEventList<TEvent>(TypedListenerDict dict) where TEvent : struct
		{
			if (!TryGetEventList<TEvent>(dict, out var list))
			{
				// list = PooledList<Action<TEvent>>.Get();
				// todo: pool
				list = new();
				dict.Add(typeof(TEvent), list);
			}

			return list;
		}

	}
}