using System;

namespace DungeonCrawlers.Sim
{
    /// <summary>What a blow is made of. Armor stops the first kind, and each of the others has its own resistance.</summary>
    public enum DamageKind
    {
        Physical,
        Fire,
        Frost,
        Poison,
        Shadow,
        Holy
    }

    /// <summary>One number for each <see cref="DamageKind"/>. A struct, so the numbers of a hero can be copied in one go.</summary>
    public struct ByKind
    {
        public float Physical;
        public float Fire;
        public float Frost;
        public float Poison;
        public float Shadow;
        public float Holy;

        public float this[DamageKind kind]
        {
            readonly get => kind switch
            {
                DamageKind.Physical => Physical,
                DamageKind.Fire => Fire,
                DamageKind.Frost => Frost,
                DamageKind.Poison => Poison,
                DamageKind.Shadow => Shadow,
                DamageKind.Holy => Holy,
                _ => throw new ArgumentOutOfRangeException(nameof(kind))
            };
            set
            {
                switch (kind)
                {
                    case DamageKind.Physical: Physical = value; break;
                    case DamageKind.Fire: Fire = value; break;
                    case DamageKind.Frost: Frost = value; break;
                    case DamageKind.Poison: Poison = value; break;
                    case DamageKind.Shadow: Shadow = value; break;
                    case DamageKind.Holy: Holy = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(kind));
                }
            }
        }
    }
}
