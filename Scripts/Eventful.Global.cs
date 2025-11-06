using System;

// @formatter:off
using ParamlessListenerDict = System.Collections.Generic.Dictionary<string, AeLa.Utilities.Eventful.EventList>;
using TypedListenerDict = System.Collections.Generic.Dictionary<System.Type, object>;
// @formatter:on

namespace AeLa.Utilities.Eventful
{
	public static partial class Eventful
	{
		private static readonly ParamlessListenerDict paramlessListeners = new(Constants.DefaultDictCapacity);
		private static readonly TypedListenerDict typedListeners = new(Constants.DefaultDictCapacity);

		/// <summary>
		/// Sends an event without any parameters
		/// </summary>
		/// <param name="e">The name of the event to send</param>
		public static void Send(string e) => SendInternal(e, paramlessListeners);

		/// <summary>
		/// Sends an event with data
		/// </summary>
		/// <param name="e">The event data</param>
		/// <typeparam name="TEvent">The event type to send</typeparam>
		public static void Send<TEvent>(TEvent e) where TEvent : struct => SendInternal(e, typedListeners);

		/// <summary>
		/// Adds a listener for parameterless event <paramref name="e"/>
		/// </summary>
		/// <param name="e">The event to listen for</param>
		/// <param name="listener">The function to be called when <paramref name="e"/> is sent</param>
		public static void AddListener(string e, Action listener) => AddListenerInternal(e, listener, paramlessListeners);

		/// <summary>
		/// Adds a listener for a typed event <typeparamref name="TEvent"/>.
		/// </summary>
		/// <param name="listener">The function to be called when <typeparamref name="TEvent"/> is sent</param>
		/// <typeparam name="TEvent">The event to listen for</typeparam>
		public static void AddListener<TEvent>(Action<TEvent> listener) where TEvent : struct => AddListenerInternal(listener, typedListeners);

		/// <summary>
		/// Removes the <paramref name="listener"/> for event <paramref name="e"/>
		/// </summary>
		/// <param name="e">The event to stop listening for</param>
		/// <param name="listener">The listener to remove</param>
		public static void RemoveListener(string e, Action listener) => RemoveListenerInternal(e, listener, paramlessListeners);

		/// <summary>
		/// Removes the provided typed event listener
		/// </summary>
		/// <param name="listener">The listener to remove</param>
		/// <typeparam name="TEvent">The typed event</typeparam>
		/// <exception cref="NotImplementedException">Thrown if this is called from within another event invocation because I haven't implemented handling for that yet.</exception>
		public static void RemoveListener<TEvent>(Action<TEvent> listener) where TEvent : struct => RemoveListenerInternal(listener, typedListeners);

		/// <summary>
		/// Removes all listeners subscribed to event <paramref name="e"/>
		/// </summary>
		/// <param name="e">The target event</param>
		public static void RemoveAllListeners(string e) => RemoveAllListenersInternal(e, paramlessListeners);

		/// <summary>
		/// Removes all listeners subscribed to event <typeparamref name="TEvent"/>
		/// </summary>
		/// <typeparam name="TEvent">The target event</typeparam>
		public static void RemoveAllListeners<TEvent>() where TEvent : struct =>
			RemoveAllListenersInternal<TEvent>(typedListeners);
	}
}