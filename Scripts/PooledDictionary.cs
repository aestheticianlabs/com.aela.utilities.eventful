using System;
using System.Collections.Generic;
using UnityEngine.Pool;

namespace AeLa.Utilities.Eventful
{
	internal struct PooledDictionary<TKey, TValue> : IDisposable
	{
		public Dictionary<TKey, TValue> Dictionary { get; private set; }

		private PooledDictionary(Dictionary<TKey, TValue> dictionary)
		{
			Dictionary = dictionary;
		}

		public void Dispose()
		{
			if (Dictionary != null)
			{
				DictionaryPool<TKey, TValue>.Release(Dictionary);
				Dictionary = null;
			}
		}

		internal static PooledDictionary<TKey, TValue> Get()
		{
			// todo: possibly manage our own dict pool so we can set default capacity
			return new(DictionaryPool<TKey, TValue>.Get());
		}
	}
}