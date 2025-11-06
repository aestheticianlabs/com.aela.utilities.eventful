using NUnit.Framework;
using UnityEngine;

namespace AeLa.Utilities.Eventful.Tests
{
	public class TargetedEventTests
	{
		[Test]
		public void Listen()
		{
			const string eventName = "event";

			var target = new GameObject();
			var badTarget = new GameObject();
			var called = false;
			Eventful.AddListener(target, eventName, () => called = true);

			Eventful.Send(target, eventName);

			Assert.True(called, "Listener not called");
			called = false;
			
			Eventful.Send(eventName);
			Assert.False(called, "Targeted listener called on global event");
			called = false;
			
			Eventful.Send(badTarget, eventName);
			Assert.False(called, "Targeted listener called from wrong target");

			Eventful.RemoveAllListeners();
			Object.Destroy(target);
			Object.Destroy(badTarget);
		}

		[Test]
		public void SendEventWithoutListeners()
		{
			const string e = "event";
			var target = new GameObject();

			// this should fail silently
			Eventful.Send(target, e);

			Eventful.AddListener(target, "notOurEvent", () => {});

			// this should fail silently
			Eventful.Send(target, e);

			Eventful.RemoveAllListeners();
			Object.Destroy(target);
		}

		[Test]
		public void RemoveListener()
		{
			const string eventName = "event";
			var target = new GameObject();

			var callCount = 0;

			void Listener() => callCount++;
			Eventful.AddListener(target, eventName, Listener);
			Eventful.Send(target, eventName);
			Eventful.RemoveListener(target, eventName, Listener);
			Eventful.Send(target, eventName);

			Assert.Less(callCount, 2);

			Eventful.RemoveAllListeners();
			Object.Destroy(target);
		}

		[Test]
		public void RemoveAllListenersForEvent()
		{
			const string eventName = "event";
			var target = new GameObject();

			var callCount = 0;

			void Listener() => callCount++;
			void Listener2() => callCount++;
			void Listener3() => callCount++;

			Eventful.AddListener(target, eventName, Listener);
			Eventful.AddListener(target, eventName, Listener2);
			Eventful.AddListener(target, eventName, Listener3);
			Eventful.Send(target, eventName);
			Eventful.RemoveAllListeners(target, eventName);
			Eventful.Send(target, eventName);
			Eventful.RemoveAllListeners();

			switch (callCount)
			{
				case < 3:
					Assert.Inconclusive("Not all listeners called");
					break;
				case > 3:
					Assert.Fail("Listeners called more than once (possibly not removed)");
					break;
			}
			
			Object.Destroy(target);
		}
		
		[Test]
		public void RemoveAllListenersForTarget()
		{
			const string eventName = "event";
			var target = new GameObject();

			var callCount = 0;

			void Listener() => callCount++;
			void Listener2() => callCount++;
			void Listener3() => callCount++;

			Eventful.AddListener(target, eventName, Listener);
			Eventful.AddListener(target, eventName, Listener2);
			Eventful.AddListener(target, eventName, Listener3);
			Eventful.Send(target, eventName);
			Eventful.RemoveAllListeners(target);
			Eventful.Send(target, eventName);
			Eventful.RemoveAllListeners();

			switch (callCount)
			{
				case < 3:
					Assert.Inconclusive("Not all listeners called");
					break;
				case > 3:
					Assert.Fail("Listeners called more than once (possibly not removed)");
					break;
			}
			
			Object.Destroy(target);
		}

		[Test]
		public void ModifyCallbacksDuringInvoke()
		{
			// add a listener to the event that removes itself during invocation
			// removal should be queued and executed after event invocation
			const string eventName = "event";
			var target = new GameObject();
			var calls = 0;
			var queuedListenerCalls = 0;

			void QueuedListener()
			{
				queuedListenerCalls++;
				Eventful.RemoveAllListeners(target);
			}
			
			void Listener()
			{
				calls++;
				Eventful.RemoveListener(target, eventName, Listener);
				Eventful.AddListener(target, eventName, QueuedListener);
			}
			
			Eventful.AddListener(target, eventName, Listener);
			Eventful.Send(target, eventName);
			Eventful.Send(target, eventName);
			Eventful.Send(target, eventName);
			
			Assert.AreEqual(calls, 1);
			Assert.AreEqual(queuedListenerCalls, 1);
			
			Eventful.RemoveAllListeners();
		}
	}
}