using System;
using System.Collections.Generic;

namespace AeLa.Utilities.Eventful
{
	internal interface IEventList : IDisposable
	{
		bool IsEmpty { get; }
		bool IsInvoking { get; }
	}

	// todo: eventlists should be pooled
	internal abstract class EventListBase<TAction> : IEventList
	{
		private enum DeferredJobOp
		{
			Add,
			Remove
		}

		private readonly struct DeferredJob
		{
			private readonly EventListBase<TAction> target;
			private readonly DeferredJobOp mode;
			private readonly TAction listener;

			private DeferredJob(EventListBase<TAction> target, DeferredJobOp mode, TAction listener)
			{
				this.mode = mode;
				this.listener = listener;
				this.target = target;
			}

			public void Execute()
			{
				switch (mode)
				{
					case DeferredJobOp.Add:
						target.Add(listener);
						break;
					case DeferredJobOp.Remove:
						target.Remove(listener);
						break;
					default:
						throw new ArgumentOutOfRangeException();
				}
			}

			public static DeferredJob Add(EventListBase<TAction> target, TAction listener)
			{
				return new(target, DeferredJobOp.Add, listener);
			}

			public static DeferredJob Remove(EventListBase<TAction> target, TAction listener)
			{
				return new(target, DeferredJobOp.Remove, listener);
			}
		}

		// todo: no need to pool this if the whole EventList is pooled
		protected readonly PooledList<TAction> Listeners = PooledList<TAction>.Get();
		private readonly Queue<DeferredJob> deferredOperations = new(Constants.DefaultQueuedActionsCapacity);
		protected int InvocationDepth;
		private bool isDisposed;

		public bool IsEmpty
		{
			get
			{
				ThrowIfDisposed();
				return deferredOperations.Count == 0 && Listeners.List.Count == 0;
			}
		}

		public bool IsInvoking => InvocationDepth > 0;

		public void Add(TAction listener)
		{
			ThrowIfDisposed();

			if (InvocationDepth > 0)
			{
				deferredOperations.Enqueue(DeferredJob.Add(this, listener));
				return;
			}

			Listeners.List.Add(listener);
		}

		public bool Remove(TAction listener)
		{
			ThrowIfDisposed();

			if (InvocationDepth > 0)
			{
				deferredOperations.Enqueue(DeferredJob.Remove(this, listener));
				return true;
			}

			return Listeners.List.Remove(listener);
		}

		protected void BeforeSend()
		{
			InvocationDepth++;
		}

		protected void AfterSend()
		{
			InvocationDepth--;
			if (InvocationDepth == 0)
			{
				InvokeActionQueue();
			}
		}

		private void InvokeActionQueue()
		{
			while (deferredOperations.TryDequeue(out var op))
			{
				op.Execute();
			}
		}

		public void Dispose()
		{
			ThrowIfDisposed();

			Listeners.Dispose();
			isDisposed = true;
		}

		protected void ThrowIfDisposed()
		{
			if (isDisposed)
			{
				throw new ObjectDisposedException("This object has already been disposed");
			}
		}
	}

	internal class EventList : EventListBase<Action>
	{
		public void Send()
		{
			ThrowIfDisposed();

			BeforeSend();

			try
			{
				foreach (var listener in Listeners.List)
				{
					listener.Invoke();
				}
			}
			finally
			{
				AfterSend();
			}
		}
	}

	internal class EventList<TEvent> : EventListBase<EventDelegate<TEvent>> where TEvent : struct
	{
		public void Send(TEvent eventData)
		{
			ThrowIfDisposed();

			BeforeSend();

			try
			{
				foreach (var listener in Listeners.List)
				{
					listener.Invoke(eventData);
				}
			}
			finally
			{
				AfterSend();
			}
		}
	}
}