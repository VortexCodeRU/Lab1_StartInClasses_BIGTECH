using System;
using System.Collections.Generic;

namespace lab1
{
    // Ленивая загрузка
    public interface IAudioTrack
    {
        string Name { get; }
        bool IsLoaded { get; }
        void Play();
    }

    // Реальный тяжёлый объект (файл в памяти)
    public class RealAudioTrack : IAudioTrack
    {
        private readonly string path;
        private byte[] audioData; // null, пока не загрузили

        public RealAudioTrack(string path)
        {
            this.path = path ?? throw new ArgumentNullException(nameof(path));
        }

        public string Name => path;
        public bool IsLoaded => audioData != null;

        public void Load()
        {
            // имитация дорогой загрузки с диска или сети
            audioData = new byte[1024 * 64];
            Console.WriteLine($"[audio] загружен файл «{path}» ({audioData.Length} байт)");
        }

        public void Play()
        {
            if (audioData == null) Load();
            Console.WriteLine($"[audio] играет «{path}»");
        }
    }

    // А вот тут и добавлякем заместитель: RealAudioTrack создаётся только при первом Play
    public class LazyAudioProxy : IAudioTrack
    {
        private readonly string path;
        private RealAudioTrack real; // null до первого обращения

        public LazyAudioProxy(string path)
        {
            this.path = path ?? throw new ArgumentNullException(nameof(path));
        }

        public string Name => path;

        public bool IsLoaded => real != null && real.IsLoaded;

        public void Play()
        {
            if (real == null)
            {
                Console.WriteLine($"[proxy] первое обращение — создаём RealAudioTrack");
                real = new RealAudioTrack(path);
            }
            real.Play();
        }
    }

    // кеш обложек альбомов
    public interface ICoverService
    {
        byte[] GetCover(string albumId);
    }

    public class RemoteCoverService : ICoverService
    {
        public int RequestCount { get; private set; }

        public byte[] GetCover(string albumId)
        {
            RequestCount++;
            Console.WriteLine($"[cover-remote] запрос обложки «{albumId}» (всего запросов: {RequestCount})");
            return new byte[] { 1, 2, 3, 4 }; // заглушка картинки
        }
    }

    // Заместитель-кеш: TTL и сброс по истечении срока
    public class CachingCoverProxy : ICoverService
    {
        private readonly ICoverService inner;
        private readonly TimeSpan ttl;
        private readonly Dictionary<string, (byte[] data, DateTime expires)> cache =
            new Dictionary<string, (byte[] data, DateTime expires)>();

        public CachingCoverProxy(ICoverService inner, TimeSpan ttl)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
            this.ttl = ttl;
        }

        public byte[] GetCover(string albumId)
        {
            if (albumId == null)
                throw new ArgumentNullException(nameof(albumId));

            if (cache.TryGetValue(albumId, out var entry))
            {
                if (DateTime.UtcNow < entry.expires)
                {
                    Console.WriteLine($"[cover-cache] hit «{albumId}»");
                    return entry.data;
                }
                // срок истёк
                cache.Remove(albumId);
                Console.WriteLine($"[cover-cache] TTL истёк «{albumId}»");
            }

            byte[] data = inner.GetCover(albumId);
            cache[albumId] = (data, DateTime.UtcNow + ttl);
            return data;
        }

        // Принудительный сброс
        public void Invalidate(string albumId)
        {
            cache.Remove(albumId);
        }
    }
}