using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

namespace NuciAPI.Middleware.UnitTests.Security
{
    internal sealed class RecordingMemoryCache : IMemoryCache
    {
        private readonly Dictionary<object, CacheEntrySnapshot> entries = [];
        private bool isDisposed;

        internal IReadOnlyDictionary<object, CacheEntrySnapshot> Entries => entries;

        internal CacheEntrySnapshot GetEntry(object key) => entries[key];

        public bool TryGetValue(object key, [MaybeNullWhen(false)] out object? value)
        {
            if (entries.TryGetValue(key, out CacheEntrySnapshot? snapshot))
            {
                value = snapshot.Value;
                return true;
            }

            value = null;
            return false;
        }

        public ICacheEntry CreateEntry(object key)
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            ArgumentNullException.ThrowIfNull(key);

            return new RecordingCacheEntry(key, Store);
        }

        public void Remove(object key) => entries.Remove(key);

        public void Dispose()
        {
            isDisposed = true;
            entries.Clear();
        }

        private void Store(object key, CacheEntrySnapshot snapshot) => entries[key] = snapshot;

        internal sealed class CacheEntrySnapshot
        {
            internal object? Value { get; init; }

            internal DateTimeOffset? AbsoluteExpiration { get; init; }

            internal TimeSpan? AbsoluteExpirationRelativeToNow { get; init; }

            internal TimeSpan? SlidingExpiration { get; init; }

            internal CacheItemPriority Priority { get; init; }
        }

        private sealed class RecordingCacheEntry(
            object key,
            Action<object, CacheEntrySnapshot> store)
            : ICacheEntry
        {
            public object Key { get; } = key;

            public object? Value { get; set; }

            public DateTimeOffset? AbsoluteExpiration { get; set; }

            public TimeSpan? AbsoluteExpirationRelativeToNow { get; set; }

            public TimeSpan? SlidingExpiration { get; set; }

            public long? Size { get; set; }

            public CacheItemPriority Priority { get; set; } = CacheItemPriority.Normal;

            public IList<IChangeToken> ExpirationTokens { get; } = new List<IChangeToken>();

            public IList<PostEvictionCallbackRegistration> PostEvictionCallbacks { get; }
                = new List<PostEvictionCallbackRegistration>();

            public void Dispose()
                => store(
                    Key,
                    new CacheEntrySnapshot
                    {
                        Value = Value,
                        AbsoluteExpiration = AbsoluteExpiration,
                        AbsoluteExpirationRelativeToNow = AbsoluteExpirationRelativeToNow,
                        SlidingExpiration = SlidingExpiration,
                        Priority = Priority,
                    });
        }
    }
}