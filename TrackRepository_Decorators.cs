using System;
using System.Collections.Generic;
using System.Linq;

namespace lab1
{
    public interface ITrackRepository
    {
        void Save(Track track);
        Track[] GetAll();
        Track FindByKey(int key);
        Track[] SearchByTitle(string query);
    }

    // Журнал
    public class LoggingTrackRepository : ITrackRepository
    {
        private readonly ITrackRepository inner;

        public LoggingTrackRepository(ITrackRepository inner)
        {
            this.inner = inner ?? throw new ArgumentNullException("inner");
        }

        public void Save(Track track)
        {
            Console.WriteLine($"[log] Save key={track?.Key}, title={track?.Title}");
            inner.Save(track);
        }

        public Track[] GetAll()
        {
            Console.WriteLine("[log] GetAll");
            return inner.GetAll();
        }

        public Track FindByKey(int key)
        {
            Console.WriteLine($"[log] FindByKey({key})");
            return inner.FindByKey(key);
        }

        public Track[] SearchByTitle(string query)
        {
            Console.WriteLine($"[log] SearchByTitle(\"{query}\")");
            return inner.SearchByTitle(query);
        }
    }

    // Кэш
    public class CachingTrackRepository : ITrackRepository
    {
        private readonly ITrackRepository inner;
        private readonly Dictionary<int, Track> findCache = new Dictionary<int, Track>();
        private readonly Dictionary<string, Track[]> searchCache = new Dictionary<string, Track[]>();

        public CachingTrackRepository(ITrackRepository inner)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
        }

        public void Save(Track track)
        {
            inner.Save(track);
            // данные изменились — кеш невалиден
            searchCache.Clear();
            if (track != null)
                findCache.Remove(track.Key);
        }

        public Track[] GetAll()
        {
            return inner.GetAll();
        }

        public Track FindByKey(int key)
        {
            if (findCache.TryGetValue(key, out Track hit))
            {
                Console.WriteLine($"[cache] FindByKey hit key={key}");
                return hit;
            }

            Track track = inner.FindByKey(key);
            if (track != null)
                findCache[key] = track;
            return track;
        }

        public Track[] SearchByTitle(string query)
        {
            string q = query ?? "";
            if (searchCache.TryGetValue(q, out Track[] hit)) // Если есть - показываем
            {
                Console.WriteLine($"[cache] Search hit \"{q}\"");
                return hit;
            }

            Track[] result = inner.SearchByTitle(q);
            searchCache[q] = result;
            return result;
        }
    }

    // Повтор при сбое
    public class RetryTrackRepository : ITrackRepository
    {
        private readonly ITrackRepository inner;
        private readonly int attempts;

        public RetryTrackRepository(ITrackRepository inner, int attempts = 3)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
            this.attempts = attempts < 1 ? 1 : attempts;
        }

        private T ExecuteWithRetry<T>(Func<T> action)
        {
            Exception last = null;
            for (int i = 0; i < attempts; i++)
            {
                try
                {
                    return action();
                }
                catch (Exception ex)
                {
                    last = ex;
                    Console.WriteLine($"[retry] попытка {i + 1} не удалась: {ex.Message}");
                }
            }
            throw new InvalidOperationException(
                $"Сервис недоступен после {attempts} попыток", last);
        }

        public void Save(Track track)
        {
            ExecuteWithRetry(() =>
            {
                inner.Save(track);
                return true;
            });
        }

        public Track[] GetAll() => ExecuteWithRetry(() => inner.GetAll());

        public Track FindByKey(int key) => ExecuteWithRetry(() => inner.FindByKey(key));

        public Track[] SearchByTitle(string query) =>
            ExecuteWithRetry(() => inner.SearchByTitle(query));
    }
}