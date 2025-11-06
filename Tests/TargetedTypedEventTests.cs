using NUnit.Framework;
using UnityEngine;

namespace AeLa.Utilities.Eventful.Tests
{
	public class TargetedTypedEventTests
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

			var target = new GameObject();
			var badTarget = new GameObject();
			var eventDataValue = -1;

			Eventful.AddListener(
				target, (in NumberEvent data) => { eventDataValue = data.Number; }
			);

			Eventful.Send(target, new NumberEvent(numberValue));

			Assert.AreEqual(numberValue, eventDataValue, nameof(eventDataValue));
			eventDataValue = -1;

			Eventful.Send(new NumberEvent(numberValue));
			Assert.AreEqual(-1, eventDataValue);

			Eventful.Send(badTarget, new NumberEvent(numberValue));
			Assert.AreEqual(-1, eventDataValue);

			Eventful.RemoveAllListeners();
			Object.Destroy(target);
			Object.Destroy(badTarget);
		}

		[Test]
		public void SendEventWithoutListeners()
		{
			var target = new GameObject();

			// this should fail silently
			Eventful.Send(target, new EmptyEvent());

			Eventful.AddListener(target, (in EmptyEvent2 _) => { });

			// this should fail silently
			Eventful.Send(target, new EmptyEvent());

			Eventful.RemoveAllListeners();
			Object.Destroy(target);
		}

		[Test]
		public void RemoveListener()
		{
			var target = new GameObject();

			var callCount = 0;

			void Listener(in EmptyEvent _) => callCount++;

			Eventful.AddListener<EmptyEvent>(target, Listener);
			Eventful.Send(target, new EmptyEvent());
			Eventful.RemoveListener<EmptyEvent>(target, Listener);
			Eventful.Send(target, new EmptyEvent());

			Assert.AreEqual(1, callCount);

			Eventful.RemoveAllListeners();
			Object.Destroy(target);
		}

		[Test]
		public void RemoveAllListenersForEvent()
		{
			var target = new GameObject();

			var callCount = 0;
			const int listeners = 3;

			for (int i = 0; i < listeners; i++)
			{
				Eventful.AddListener(target, (in EmptyEvent _) => callCount++);
			}

			Eventful.Send(target, new EmptyEvent());
			Eventful.RemoveAllListeners<EmptyEvent>(target);
			Eventful.Send(target, new EmptyEvent());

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

			Object.Destroy(target);
		}

		[Test]
		public void RemoveAllListenersForTarget()
		{
			var target = new GameObject();

			var callCount = 0;
			const int listeners = 3;

			for (int i = 0; i < listeners; i++)
			{
				Eventful.AddListener(target, (in EmptyEvent _) => callCount++);
			}

			Eventful.Send(target, new EmptyEvent());
			Eventful.RemoveAllListeners(target);
			Eventful.Send(target, new EmptyEvent());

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
		public void RemoveAllListeners()
		{
			var target = new GameObject();
			var callCount = 0;

			const int listeners1 = 3;
			const int listeners2 = 5;

			for (int i = 0; i < listeners1; i++)
			{
				Eventful.AddListener(target, (in EmptyEvent _) => callCount++);
			}

			for (int i = 0; i < listeners2; i++)
			{
				Eventful.AddListener(target, (in EmptyEvent2 _) => callCount++);
			}

			Eventful.Send(target, new EmptyEvent());
			Eventful.Send(target, new EmptyEvent2());

			Eventful.RemoveAllListeners();

			Eventful.Send(target, new EmptyEvent());
			Eventful.Send(target, new EmptyEvent2());

			switch (callCount)
			{
				case < listeners1 + listeners2:
					Assert.Inconclusive("Not all listeners called");
					break;
				case > listeners1 + listeners2:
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
			var target = new GameObject();
			var calls = 0;
			var queuedListenerCalls = 0;

			void QueuedListener(in EmptyEvent _)
			{
				queuedListenerCalls++;
				Eventful.RemoveAllListeners(target);
			}

			void Listener(in EmptyEvent _)
			{
				calls++;
				Eventful.RemoveListener<EmptyEvent>(target, Listener);
				Eventful.AddListener<EmptyEvent>(target, QueuedListener);
			}

			Eventful.AddListener<EmptyEvent>(target, Listener);

			Eventful.Send(target, new EmptyEvent());
			Eventful.Send(target, new EmptyEvent());
			Eventful.Send(target, new EmptyEvent());

			Assert.AreEqual(calls, 1);
			Assert.AreEqual(queuedListenerCalls, 1);

			Eventful.RemoveAllListeners();
		}
	}
}