using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// A sheet that Art/build.py draws, for characters and things or for effects. Its text file names every row of
    /// animation frames, so sprites are looked up by name, such as "Enemy/Bat".
    /// </summary>
    public sealed class SpriteSheet
    {
        /// <summary>One world unit. Every picture uses the same scale, so all pixels in the game have the same size.</summary>
        public const int PixelsPerUnit = 32;

        private readonly struct Row
        {
            public readonly Rect First;
            public readonly Vector2 Pivot;
            public readonly int Count;

            public Row(Rect first, Vector2 pivot, int count)
            {
                First = first;
                Pivot = pivot;
                Count = count;
            }
        }

        /// <summary>Empty pixels between two frames.</summary>
        private const int Gap = 2;

        private readonly Texture2D _texture;
        private readonly Dictionary<string, Row> _rows = new Dictionary<string, Row>();
        private readonly Dictionary<string, Sprite[]> _sprites = new Dictionary<string, Sprite[]>();

        /// <param name="name">Of the picture and its text file, without the extension.</param>
        public SpriteSheet(string name)
        {
            string path = "Art/" + name;
            _texture = Resources.Load<Texture2D>(path);
            var layout = Resources.Load<TextAsset>(path);
            if (_texture == null || layout == null) throw new InvalidOperationException($"The sheet {name} is missing. Run Art/build.py.");

            foreach (string line in layout.text.Split('\n'))
            {
                string[] parts = line.Trim().Split(' ');
                if (parts.Length < 8) continue;
                float Number(int i) => float.Parse(parts[i], CultureInfo.InvariantCulture);
                float width = Number(3), height = Number(4);
                // The file counts from the top, Unity from the bottom.
                _rows[parts[0]] = new Row(new Rect(Number(1), _texture.height - Number(2) - height, width, height),
                    new Vector2(Number(5) / width, Number(6) / height), (int)Number(7));
            }
        }

        public bool Has(string name) => _rows.ContainsKey(name);

        public Sprite One(string name) => Frames(name)[0];

        /// <summary>Made when they are first needed, because a run shows only a few of the 80 heroes.</summary>
        public Sprite[] Frames(string name)
        {
            if (_sprites.TryGetValue(name, out Sprite[] frames)) return frames;
            Row row = _rows[name];
            frames = new Sprite[row.Count];
            for (int i = 0; i < frames.Length; i++)
            {
                Rect rect = row.First;
                rect.x += i * (rect.width + Gap);
                frames[i] = Sprite.Create(_texture, rect, row.Pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            }

            _sprites[name] = frames;
            return frames;
        }
    }
}
