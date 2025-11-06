// @formatter:off
global using ParamlessListenerDict = System.Collections.Generic.Dictionary<string, AeLa.Utilities.Eventful.EventList>;
global using TypedListenerDict = System.Collections.Generic.Dictionary<System.Type, object>;
// @formatter on

namespace AeLa.Utilities.Eventful
{
	public delegate void EventDelegate<TEvent>(in TEvent data) where TEvent : struct;
}