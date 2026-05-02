using System;
using System.Collections.Generic;
using UnityEngine.Pool;

namespace AeLa.Utilities.Eventful
{
	internal class PooledList<TItem> : IDisposable
	{
		public List<TItem> List { get; private set; }

		private PooledList(List<TItem> list)
		{
			List = list;
		}

		public void Dispose()
		{
			if (List != null)
			{
				ListPool<TItem>.Release(List);
				List = null;
			}
		}

		internal static PooledList<TItem> Get()
		{
			// todo: possibly manage our own pool so we can set default capacity
			return new(ListPool<TItem>.Get());
		}
	}
}