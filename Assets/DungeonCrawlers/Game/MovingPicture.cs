using System;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// Brings a few places of the main menu's picture to life by bending them: the torches flicker and the eyes of the
    /// bone king look around. Each place is drawn once more over itself, on a grid whose corners wander over the picture.
    /// The bending fades towards the edges, so no seam shows.
    /// </summary>
    public sealed class MovingPicture : RawImage
    {
        private const int Columns = 8, Rows = 16;

        /// <summary>In pixels of the picture, counted from the bottom left like everything here.</summary>
        private static readonly Rect[] Flames = { new Rect(58f, 864f, 132f, 230f), new Rect(1208f, 864f, 132f, 230f) };

        /// <summary>The middle of each pupil, and how far the picture bends around it. Beyond that starts the bone.</summary>
        internal static readonly Vector2[] Pupils = { new Vector2(2237f, 984f), new Vector2(2388f, 1001f) };
        private const float PupilReach = 38f;

        private CoverImage _picture;

        public static void Add(CoverImage picture)
        {
            var child = new GameObject("Flames and eyes", typeof(RectTransform));
            child.transform.SetParent(picture.transform, false);
            var moving = child.AddComponent<MovingPicture>();
            moving._picture = picture;
            moving.texture = picture.texture;
            moving.raycastTarget = false;
            UiKit.Fill(moving.rectTransform);
        }

        private void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_picture == null || canvas == null) return;
            float time = Time.unscaledTime;
            for (int i = 0; i < Flames.Length; i++) AddPlace(mesh, Flames[i], spot => Flicker(spot, time + i * 37f));
            Vector2 look = Look(time);
            foreach (Vector2 pupil in Pupils)
                AddPlace(mesh, new Rect(pupil - Vector2.one * PupilReach, Vector2.one * (2f * PupilReach)), spot => Turn(spot, look));
        }

        /// <param name="bend">How far the picture moves at a spot of the place, which is 1 wide and 1 high. Also in pixels.</param>
        private void AddPlace(VertexHelper mesh, Rect place, Func<Vector2, Vector2> bend)
        {
            int first = mesh.currentVertCount;
            var whole = new Vector2(texture.width, texture.height);
            for (int y = 0; y <= Rows; y++)
            {
                for (int x = 0; x <= Columns; x++)
                {
                    var spot = new Vector2((float)x / Columns, (float)y / Rows);
                    Vector2 pixel = place.min + spot * place.size;
                    Vector2 from = pixel - bend(spot);
                    mesh.AddVert(rectTransform.InverseTransformPoint(_picture.OnScreen(pixel)), color, new Vector2(from.x / whole.x, from.y / whole.y));
                    if (x == 0 || y == 0) continue;
                    int corner = first + y * (Columns + 1) + x;
                    mesh.AddTriangle(corner - Columns - 2, corner - 1, corner);
                    mesh.AddTriangle(corner, corner - Columns - 1, corner - Columns - 2);
                }
            }
        }

        /// <summary>Waves that climb the flame and grow on their way, while its tip leaps and sinks.</summary>
        private static Vector2 Flicker(Vector2 spot, float time)
        {
            float loose = Mathf.Sin(spot.x * Mathf.PI) * Mathf.Sin(Mathf.Min(1f, spot.y * 1.25f) * Mathf.PI * 0.5f) * Mathf.Min(1f, (1f - spot.y) * 4f);
            float sway = 6f * Mathf.Sin(time * 6.1f - spot.y * 7f) + 4f * Mathf.Sin(time * 10.7f - spot.y * 13f + 1.7f)
                + 2.5f * Mathf.Sin(time * 17.3f - spot.y * 21f + spot.x * 4f);
            float leap = 9f * Mathf.Sin(time * 4.3f + 0.6f) + 7f * Mathf.Sin(time * 9.1f - spot.x * 3f) + 3f * Mathf.Sin(time * 15.7f);
            return new Vector2(sway, leap) * loose;
        }

        /// <summary>Holds still for a while, then glances somewhere else, mostly down at the heroes.</summary>
        internal static Vector2 Look(float time)
        {
            const float hold = 2.3f;
            float turn = time / hold;
            int glance = (int)turn;
            float moved = Mathf.SmoothStep(0f, 1f, (turn - glance) * hold / 0.35f);
            return Vector2.Lerp(Target(glance - 1), Target(glance), moved);
        }

        private static Vector2 Target(int glance) => new Vector2(7f * Mathf.Sin(glance * 2.4f) - 2f, 3f * Mathf.Sin(glance * 1.7f + 1f) - 2f);

        private static Vector2 Turn(Vector2 spot, Vector2 look)
        {
            // The pupil moves as a whole. Around it the picture bends less and less.
            float away = ((spot - Vector2.one * 0.5f) * 2f).magnitude;
            return look * Mathf.SmoothStep(1f, 0f, (away - 0.35f) / 0.65f);
        }
    }
}
