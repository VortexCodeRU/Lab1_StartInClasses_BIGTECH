using System;

namespace lab1
{
    // Фасад сценария «запуск подборки».
    // Подсистема: репозиторий, плейлист, правило порядка, настройки плеера.
    public class PlaybackFacade
    {
        private readonly ITrackRepository repository;
        private readonly PlayList playList;
        private readonly IPlayerSettings settings;

        public PlaybackFacade(ITrackRepository repository, PlayList playList, IPlayerSettings settings)
        {
            this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
            this.playList = playList ?? throw new ArgumentNullException(nameof(playList));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        // 1) загрузка списка по ключам
        // 2) применение порядка воспроизведения
        // 3) подготовка первого трека
        // 4) «запуск» (Play)
        public MediaItem StartPlaylist(int[] trackKeys, SelectionRule orderRule)
        {
            if (trackKeys == null || trackKeys.Length == 0) throw new ArgumentException("Список ключей пуст");
            if (orderRule == null) throw new ArgumentNullException(nameof(orderRule));

            // 1. Загрузка из репозитория в плейлист
            foreach (int key in trackKeys)
            {
                Track track = repository.FindByKey(key);
                if (track == null)
                    throw new InvalidOperationException($"Трек с ключом {key} не найден в репозитории");

                playList.Add(track);
            }

            // 2. Порядок воспроизведения
            playList.SetRule(orderRule);
            playList.ApplySort();

            // 3. Первый трек после сортировки
            MediaItem[] items = playList.GetItems();
            if (items.Length == 0) throw new InvalidOperationException("Подборка пуста");

            MediaItem first = items[0];

            // 4. Старт
            first.Play(1);
            Console.WriteLine($"[facade] Старт: «{first.Title}» — {first.Artist}, " + $"громкость {settings.Volume}, режим {settings.Replay}");
            return first;
        }
    }
}