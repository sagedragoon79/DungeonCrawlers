using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>The restless light of the main menu: around the torches with their sparks, and in the bone king's eyes.</summary>
    public sealed class MovingLights : Image
    {
        private const int Sparks = 7;

        /// <summary>In pixels of the picture, counted from the bottom left.</summary>
        private static readonly Vector2[] Torches = { new Vector2(124f, 905f), new Vector2(1274f, 905f) };
        private static readonly Color Fire = new Color(1f, 0.55f, 0.15f), Ember = new Color(1f, 0.7f, 0.25f), Rage = new Color(1f, 0.1f, 0.08f);

        private CoverImage _picture;

        public static void Add(CoverImage picture, Sprite glow)
        {
            var child = new GameObject("Lights", typeof(RectTransform));
            child.transform.SetParent(picture.transform, false);
            var lights = child.AddComponent<MovingLights>();
            lights._picture = picture;
            lights.sprite = glow;
            lights.raycastTarget = false;
            UiKit.Fill(lights.rectTransform);
        }

        private void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_picture == null || canvas == null) return;
            float time = Time.unscaledTime;
            for (int i = 0; i < Torches.Length; i++) AddTorch(mesh, Torches[i], time + i * 37f);

            // A slow breath, and now and then a flare.
            float flare = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 0.9f)), 12f);
            float rage = 0.2f + 0.1f * Mathf.Sin(time * 2.4f) + 0.35f * flare;
            Vector2 look = MovingPicture.Look(time);
            foreach (Vector2 pupil in MovingPicture.Pupils)
            {
                Vector2 eye = pupil + look;
                AddLight(mesh, eye, 95f + 45f * flare, Rage, rage);
                AddLight(mesh, eye, 30f, Ember, rage * 0.6f);
            }
        }

        private void AddTorch(VertexHelper mesh, Vector2 torch, float time)
        {
            float flicker = 0.5f + 0.22f * Mathf.Sin(time * 5.3f) + 0.16f * Mathf.Sin(time * 11.9f + 1f) + 0.12f * Mathf.Sin(time * 19.1f);
            AddLight(mesh, torch, 330f + 25f * flicker, Fire, 0.04f + 0.24f * flicker);
            AddLight(mesh, torch, 110f, Ember, 0.05f + 0.2f * flicker);

            for (int i = 0; i < Sparks; i++)
            {
                // Each climbs, drifts and goes out, then starts again elsewhere.
                float life = time * (0.32f + 0.05f * (i % 3)) + i * 0.37f;
                int turn = (int)life;
                float age = life - turn;
                float side = Mathf.Sin((turn * 7 + i) * 12.9f);
                var spot = new Vector2(torch.x + side * (12f + 34f * age) + 9f * Mathf.Sin(age * 9f + i), torch.y + 40f + 250f * age);
                AddLight(mesh, spot, 8f - 3f * age, Ember, Mathf.Sin(age * Mathf.PI));
            }
        }

        private void AddLight(VertexHelper mesh, Vector2 spot, float radius, Color light, float strength)
        {
            light.a = Mathf.Clamp01(strength);
            Vector2 centre = rectTransform.InverseTransformPoint(_picture.OnScreen(spot));
            float reach = radius * _picture.Zoom / canvas.rootCanvas.scaleFactor;
            Vector4 uv = DataUtility.GetOuterUV(sprite);
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(centre.x - reach, centre.y - reach), light, new Vector2(uv.x, uv.y));
            mesh.AddVert(new Vector3(centre.x - reach, centre.y + reach), light, new Vector2(uv.x, uv.w));
            mesh.AddVert(new Vector3(centre.x + reach, centre.y + reach), light, new Vector2(uv.z, uv.w));
            mesh.AddVert(new Vector3(centre.x + reach, centre.y - reach), light, new Vector2(uv.z, uv.y));
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
