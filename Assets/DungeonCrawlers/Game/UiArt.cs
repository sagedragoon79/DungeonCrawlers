using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>A frame that can be drawn at any size, because only the parts between its corners grow.</summary>
    public sealed class UiSkin
    {
        public readonly Sprite Normal;

        /// <summary>Under the mouse, or where a gamepad or the keyboard is. The same as normal for what is no button.</summary>
        public readonly Sprite Focus;
        public readonly Sprite Pressed;

        /// <summary>The size of a corner, in pixels of the art.</summary>
        public readonly Vector2Int Corner;

        public UiSkin(Sprite[] states, int width, int height)
        {
            Normal = states[0];
            Focus = states[states.Length > 1 ? 1 : 0];
            Pressed = states[states.Length > 2 ? 2 : 0];
            Corner = new Vector2Int(width, height);
        }
    }

    /// <summary>The frames and icons of the interface, which Art/ui.py draws.</summary>
    public sealed class UiArt
    {
        private readonly SpriteSheet _sheet = new SpriteSheet("ui");

        public readonly UiSkin Button;

        /// <summary>Gold, for what the player most likely wants. Its letters are dark, see <see cref="UiKit.Ink"/>.</summary>
        public readonly UiSkin Primary;

        /// <summary>Red, for giving something up.</summary>
        public readonly UiSkin Danger;
        public readonly UiSkin Tab;

        /// <summary>A large button with a picture, in a frame with golden studs.</summary>
        public readonly UiSkin Card;

        /// <summary>The same with iron studs, for lists.</summary>
        public readonly UiSkin Row;
        public readonly UiSkin Panel;
        public readonly UiSkin Inset;

        /// <summary>Lies behind a button that is chosen and shows around its edge.</summary>
        public readonly UiSkin Chosen;

        /// <summary>Behind words and numbers in a fight.</summary>
        public readonly UiSkin Plate;
        public readonly UiSkin Bar;

        /// <summary>Grey, to be coloured in, like the slot.</summary>
        public readonly UiSkin Fill;
        public readonly UiSkin Slot;

        /// <summary>For the name of a screen. Always 54 units high.</summary>
        public readonly UiSkin Ribbon;

        /// <summary>Of an ability button. White, to be coloured in.</summary>
        public readonly Sprite Ring;
        public readonly Sprite Face;

        /// <summary>The alcove behind a portrait on a card.</summary>
        public readonly Sprite Niche;

        /// <summary>These two repeat.</summary>
        public readonly Sprite Bricks;
        public readonly Sprite Beam;
        public readonly Sprite Glow;

        /// <summary>The picture of the main menu, which is cut to fill the screen.</summary>
        public readonly Texture2D MainMenu = Resources.Load<Texture2D>("Art/mainmenu");

        /// <summary>What lies on that picture: "Play", "Sound", "Quit", "Name" and "Glow". Art/mainmenu.py makes both.</summary>
        public readonly SpriteSheet MainMenuParts = new SpriteSheet("mainmenu-parts");

        public UiArt()
        {
            Button = Skin("Button", 6, 6);
            Primary = Skin("Primary", 6, 6);
            Danger = Skin("Danger", 6, 6);
            Tab = Skin("Tab", 6, 6);
            Card = Skin("Card", 8, 8);
            Row = Skin("Row", 8, 8);
            Panel = Skin("Panel", 8, 8);
            Inset = Skin("Inset", 4, 4);
            Chosen = Skin("Chosen", 4, 4);
            Plate = Skin("Plate", 4, 4);
            Bar = Skin("Bar", 2, 2);
            Fill = Skin("Fill", 0, 2);
            Slot = Skin("Slot", 4, 4);
            Ribbon = Skin("Ribbon", 14, 13);
            Ring = _sheet.One("Ring");
            Face = _sheet.One("Face");
            Niche = _sheet.One("Niche");
            Bricks = _sheet.One("Bricks");
            Beam = _sheet.One("Beam");
            Glow = _sheet.One("Glow");
        }

        /// <summary>For example "Coin". The names are in Art/ui.py.</summary>
        public Sprite Icon(string name) => _sheet.One("Icon/" + name);

        private UiSkin Skin(string name, int width, int height) => new UiSkin(_sheet.Frames("Frame/" + name), width, height);
    }
}
