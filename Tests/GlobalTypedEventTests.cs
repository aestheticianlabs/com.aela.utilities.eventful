using NUnit.Framework;

namespace AeLa.Utilities.Eventful.Tests
{
	public class GlobalTypedEventTests
	{
		private readonly struct NumberEvent
		{
			public readonly int Number;

			public NumberEvent(int number)
			{
				Number = number;
			}
		}

		private readonly struct EmptyEvent
		{
		}

		private readonly struct EmptyEvent2
		{
		}

		[Test]
		public void Listen()
		{
			const int numberValue = 10;
			var called = false;
			var eventDataValue = -1;

			Eventful.AddListener((in NumberEvent data) =>
				{
					called = true;
					eventDataValue = data.Number;
				}
			);

			Eventful.Send(new NumberEvent(numberValue));

			Assert.True(called, "Listener not called");

			Assert.AreEqual(numberValue, eventDataValue, nameof(eventDataValue));

			Eventful.RemoveAllListeners();
		}

		[Test]
		public void SendEventWithoutListeners()
		{
			// this should fail silently
			Eventful.Send(new EmptyEvent());

			Eventful.AddListener((in EmptyEvent2 _) => { });

			// this should fail silently
			Eventful.Send(new EmptyEvent());

			Eventful.RemoveAllListeners();
		}

		[Test]
		public void RemoveListener()
		{
			var callCount = 0;

			void Listener(in EmptyEvent _) => callCount++;
			Eventful.AddListener<EmptyEvent>(Listener);
			Eventful.Send(new EmptyEvent());
			Eventful.RemoveListener<EmptyEvent>(Listener);
			Eventful.Send(new EmptyEvent());

			Assert.Less(callCount, 2);

			Eventful.RemoveAllListeners();
		}

		[Test]
		public void RemoveAllListenersForEvent()
		{
			var callCount = 0;

			const int listeners = 3;

			for (int i = 0; i < listeners; i++)
			{
				Eventful.AddListener((in EmptyEvent _) => callCount++);
			}

			Eventful.Send(new EmptyEvent());
			Eventful.RemoveAllListeners<EmptyEvent>();
			Eventful.Send(new EmptyEvent());

			Eventful.RemoveAllListeners();

			switch (callCount)
			{
				case < listeners:
					Assert.Inconclusive("Not all listeners called");
					break;
				case > listeners:
					Assert.Fail("Listeners called more than once (possibly not removed)");
					break;
			}
		}

		[Test]
		public void RemoveAllListeners()
		{
			var callCount = 0;

			const int listeners1 = 3;
			const int listeners2 = 5;

			for (int i = 0; i < listeners1; i++)
			{
				Eventful.AddListener((in EmptyEvent _) => callCount++);
			}

			for (int i = 0; i < listeners2; i++)
			{
				Eventful.AddListener((in EmptyEvent _) => callCount++);
			}

			Eventful.Send(new EmptyEvent());
			Eventful.Send(new EmptyEvent2());

			Eventful.RemoveAllListeners();

			Eventful.Send(new EmptyEvent());
			Eventful.Send(new EmptyEvent2());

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
			var calls = 0;
			var queuedListenerCalls = 0;

			void QueuedListener(in EmptyEvent _)
			{
				queuedListenerCalls++;
				Eventful.RemoveAllListeners<EmptyEvent>();
			}

			void Listener(in EmptyEvent _)
			{
				calls++;
				Eventful.RemoveListener<EmptyEvent>(Listener);
				Eventful.AddListener<EmptyEvent>(QueuedListener);
			}

			Eventful.AddListener<EmptyEvent>(Listener);

			Eventful.Send(new EmptyEvent());
			Eventful.Send(new EmptyEvent());
			Eventful.Send(new EmptyEvent());

			Assert.AreEqual(calls, 1);
			Assert.AreEqual(queuedListenerCalls, 1);

			Eventful.RemoveAllListeners();
		}
	}
}