using System;
using System.Collections.Generic;

namespace lab1
{
    // Общий узел дерева библиотеки
    public interface ILibraryNode
    {
        string Name { get; }
        int TotalDurationSeconds();
    }

    // Листом является медиаэлемент (трек, подкаст)
    public class TrackLeaf : ILibraryNode
    {
        private readonly MediaItem item;

        public TrackLeaf(MediaItem item)
        {
            this.item = item ?? throw new ArgumentNullException(nameof(item));
        }

        public string Name => item.Title;

        public int TotalDurationSeconds() => item.GetDuration();
    }

    // Узел - подборка или вся библиотека
    public class PlaylistNode : ILibraryNode
    {
        private readonly string name;
        private readonly List<ILibraryNode> children = new List<ILibraryNode>();

        public PlaylistNode(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) // Пустая ли str
                throw new ArgumentException("Имя подборки не может быть пустым");
            this.name = name;
        }

        public string Name => name;

        public IReadOnlyList<ILibraryNode> Children => children.AsReadOnly();

        public void Add(ILibraryNode child)
        {
            if (child == null)
                throw new ArgumentNullException(nameof(child));

            // нельзя добавить себя в себя
            if (ReferenceEquals(child, this))
                throw new InvalidOperationException("Нельзя добавить узел в самого себя");

            children.Add(child);
        }

        public void Remove(ILibraryNode child)
        {
            children.Remove(child);
        }

        // Обход поддерева без проверок типа
        public int TotalDurationSeconds()
        {
            int sum = 0;
            foreach (ILibraryNode child in children)
                sum += child.TotalDurationSeconds();
            return sum;
        }
    }
}