using System;
using System.Collections.Generic;
using System.Linq;

using NuciDAL.Repositories;

using TransliterationAPI.Service.Entities;

namespace TransliterationAPI.UnitTests.Service
{
    public sealed class FakeCachedTransliterationRepository : IFileRepository<CachedTransliteration>
    {
        private readonly Dictionary<string, CachedTransliteration> entries = new();

        public List<CachedTransliteration> AddedEntries { get; } = [];

        public int SaveChangesCallCount { get; private set; }

        public int TryGetCallCount { get; private set; }

        public List<string> RequestedIds { get; } = [];

        public int EntitiesCount => entries.Count;

        public void Seed(CachedTransliteration entity)
            => entries[entity.Id] = entity;

        public void Add(CachedTransliteration entity)
        {
            AddedEntries.Add(entity);
            entries[entity.Id] = entity;
        }

        public bool TryAdd(CachedTransliteration entity)
        {
            Add(entity);
            return true;
        }

        public bool ContainsId(string id)
            => entries.ContainsKey(id);

        public CachedTransliteration Get(string id)
            => entries[id];

        public CachedTransliteration GetRandom()
            => entries.Values.First();

        public CachedTransliteration GetFirst(Func<CachedTransliteration, bool> predicate)
            => entries.Values.First(predicate);

        public CachedTransliteration TryGet(string id)
        {
            TryGetCallCount++;
            RequestedIds.Add(id);
            return entries.TryGetValue(id, out CachedTransliteration entity) ? entity : null;
        }

        public CachedTransliteration TryGetFirst(Func<CachedTransliteration, bool> predicate)
            => entries.Values.FirstOrDefault(predicate);

        public IEnumerable<CachedTransliteration> GetAll()
            => entries.Values.ToList();

        public IEnumerable<CachedTransliteration> Find(Func<CachedTransliteration, bool> predicate)
            => entries.Values.Where(predicate).ToList();

        public void Update(CachedTransliteration entity)
            => entries[entity.Id] = entity;

        public bool TryUpdate(CachedTransliteration entity)
        {
            Update(entity);
            return true;
        }

        public void Upsert(CachedTransliteration entity)
            => entries[entity.Id] = entity;

        public void Remove(CachedTransliteration entity)
            => entries.Remove(entity.Id);

        public void Remove(string id)
            => entries.Remove(id);

        public bool TryRemove(CachedTransliteration entity)
            => entries.Remove(entity.Id);

        public bool TryRemove(string id)
            => entries.Remove(id);

        public void SaveChanges()
            => SaveChangesCallCount++;
    }
}
