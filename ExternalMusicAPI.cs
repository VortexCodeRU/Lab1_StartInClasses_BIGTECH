using System;
using System.Collections.Generic;

namespace lab1
{
    public interface ITrackSource
    {
        MediaItem LoadById(string externalId);
    }

    // Чужой Api
    // Ответ внешнего сервиса - как приходят данные. в формате json крч
    public class ExternalTrackDto
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public ExternalArtistDto[] Artists { get; set; }
        public int DurationMs { get; set; }
        public int[] GenreCodes { get; set; }
    }

    public class ExternalArtistDto
    {
        public string Name { get; set; }
    }

    // Чужой музыкальный сервис
    public class ExternalMusicApi
    {
        public ExternalTrackDto Fetch(string id)
        {
            // Здесь должен быть http, но задал заглушку
            if (string.IsNullOrEmpty(id))
                return null;

            if (id == "fail")
                throw new Exception("Remote error 503");

            return new ExternalTrackDto
            {
                Id = id,
                Title = "External Song",
                Artists = new[]
                {
                    new ExternalArtistDto { Name = "Artist One" },
                    new ExternalArtistDto { Name = "Artist Two" }
                },
                DurationMs = 210_000, // 210 секунд в миллисекундах
                GenreCodes = new[] { 1, 2 } // 1=Pop и 2=HipHop
            };
        }
    }

    // Адаптер
    public class ExternalMusicApiAdapter : ITrackSource
    {
        private readonly ExternalMusicApi api;

        private static readonly Dictionary<int, string> GenreMap =
            new Dictionary<int, string>
            {
                { 1, "Pop" },
                { 2, "HipHop" },
                { 3, "Rock" },
                { 4, "Chill" }
            };

        public ExternalMusicApiAdapter(ExternalMusicApi api)
        {
            this.api = api ?? throw new ArgumentNullException(nameof(api));
        }

        public MediaItem LoadById(string externalId)
        {
            ExternalTrackDto dto;
            try
            {
                dto = api.Fetch(externalId);
            }
            catch (Exception ex)
            {
                // чужие ошибки
                throw new InvalidOperationException(
                    "Внешний сервис недоступен: " + ex.Message, ex);
            }

            if (dto == null)
                throw new InvalidOperationException("Трек не найден: " + externalId);

            int seconds = dto.DurationMs / 1000;
            if (seconds < 1) seconds = 1;
            if (seconds > 3600) seconds = 3600;

            string artist = ExtractArtistNames(dto.Artists);
            string[] genres = MapGenres(dto.GenreCodes);

            int key = Math.Abs(externalId.GetHashCode() % 100000);

            return new Track(
                key,
                dto.Title ?? "Unknown",
                artist,
                seconds,
                0,
                genres,
                new FreeAccess(),
                new NiceRating());
        }

        // Чужой формат: массив объектов { Name }, а наш - строка str
        private static string ExtractArtistNames(ExternalArtistDto[] artists)
        {
            if (artists == null || artists.Length == 0)
                return "Unknown";

            var names = new List<string>();
            foreach (var a in artists)
            {
                if (a != null && !string.IsNullOrWhiteSpace(a.Name))
                    names.Add(a.Name);
            }
            return names.Count > 0 ? string.Join(", ", names) : "Unknown";
        }

        // Преобразовать цифры в соответствующие жанры
        private static string[] MapGenres(int[] codes)
        {
            if (codes == null || codes.Length == 0)
                return new string[0];

            var list = new List<string>();
            foreach (int code in codes)
            {
                if (GenreMap.TryGetValue(code, out string name)) // зн-я по ключу
                    list.Add(name);
            }
            return list.ToArray();
        }
    }
}