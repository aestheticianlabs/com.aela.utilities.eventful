// @formatter:off
global using ParamlessListenerDict = System.Collections.Generic.Dictionary<string, AeLa.Utilities.Eventful.EventList>;
global using TypedListenerDict = System.Collections.Generic.Dictionary<System.Type, object>;

namespace AeLa.Utilities.Eventful
{
	public delegate void EventDelegate<in TEvent>(TEvent data) where TEvent : struct;
}