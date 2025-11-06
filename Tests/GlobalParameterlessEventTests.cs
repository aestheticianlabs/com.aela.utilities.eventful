using NUnit.Framework;

namespace AeLa.Utilities.Eventful.Tests
{
	public class GlobalParameterlessEventTests
	{
		[Test]
		public void Listen()
		{
			const string eventName = "event";

			var called = false;
			Eventful.AddListener(eventName, () => called = true);

			Eventful.Send(eventName);

			Assert.True(called, "Listener not called");

			Eventful.RemoveAllListeners();
		}

		[Test]
		public void SendEventWithoutListeners()
		{
			const string e = "event";

			// this should fail silently
			Eventful.Send(e);

			Eventful.AddListener("notOurEvent", () => { });

			// this should fail silently
			Eventful.Send(e);

			Eventful.RemoveAllListeners();
		}

		[Test]
		public void RemoveListener()
		{
			const string eventName = "event";

			var callCount = 0;

			void Listener() => callCount++;
			Eventful.AddListener(eventName, Listener);
			Eventful.Send(eventName);
			Eventful.RemoveListener(eventName, Listener);
			Eventful.Send(eventName);

			Assert.Less(callCount, 2);

			Eventful.RemoveAllListeners();
		}

		[Test]
		public void RemoveAllListenersForEvent()
		{
			const string eventName = "event";

			var callCount = 0;

			void Listener() => callCount++;
			void Listener2() => callCount++;
			void Listener3() => callCount++;

			Eventful.AddListener(eventName, Listener);
			Eventful.AddListener(eventName, Listener2);
			Eventful.AddListener(eventName, Listener3);
			Eventful.Send(eventName);
			Eventful.RemoveAllListeners(eventName);
			Eventful.Send(eventName);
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
		}

		[Test]
		public void RemoveAllListeners()
		{
			const string e1 = "event1";
			const string e2 = "event2";
			var callCount = 0;

			const int listeners1 = 3;
			const int listeners2 = 5;

			for (int i = 0; i < listeners1; i++)
			{
				Eventful.AddListener(e1, () => callCount++);
			}

			for (int i = 0; i < listeners2; i++)
			{
				Eventful.AddListener(e2, () => callCount++);
			}

			Eventful.Send(e1);
			Eventful.Send(e2);

			Eventful.RemoveAllListeners();

			Eventful.Send(e1);
			Eventful.Send(e2);

			switch (callCount)
			{
				case < listeners1 + listeners2:
					Assert.Inconclusive("Not all listeners called");
					break;
				case > listeners1 + listeners2:
					Assert.Fail("Listeners called more than once (possibly not removed)");
					break;
			}
		}

		[Test]
		public void ModifyCallbacksDuringInvoke()
		{
			// add a listener to the event that removes itself during invocation
			// removal should be queued and executed after event invocation
			const string eventName = "event";
			var calls = 0;
			var queuedListenerCalls = 0;

			void QueuedListener()
			{
				queuedListenerCalls++;
				Eventful.RemoveAllListeners(eventName);
			}

			void Listener()
			{
				calls++;
				Eventful.RemoveListener(eventName, Listener);
				Eventful.AddListener(eventName, QueuedListener);
			}

			Eventful.AddListener(eventName, Listener);
			Eventful.Send(eventName);
			Eventful.Send(eventName);
			Eventful.Send(eventName);

			Assert.AreEqual(calls, 1);
			Assert.AreEqual(queuedListenerCalls, 1);

			Eventful.RemoveAllListeners();
		}
	}
}