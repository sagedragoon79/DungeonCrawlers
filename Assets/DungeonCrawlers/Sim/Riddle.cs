using System.Collections.Generic;

namespace DungeonCrawlers.Sim
{
    /// <summary>What a stone face asks. Exactly one answer is right.</summary>
    public sealed class Riddle
    {
        public readonly string Question;
        public readonly string Answer;
        public readonly IReadOnlyList<string> Wrong;

        private Riddle(string question, string answer, params string[] wrong)
        {
            Question = question;
            Answer = answer;
            Wrong = wrong;
        }

        public static readonly IReadOnlyList<Riddle> All = new[]
        {
            new Riddle("I speak only when spoken to, and always have the last word.", "An echo", "A parrot", "A judge", "A ghost"),
            new Riddle("The more you take of me, the more you leave behind.", "Footsteps", "Gold", "Time", "Breath"),
            new Riddle("Feed me and I live. Give me a drink and I die.", "Fire", "A plant", "A wolf", "Rust"),
            new Riddle("I grow when you take from me, and shrink when you fill me.", "A hole", "A purse", "A candle", "A beard"),
            new Riddle("I have teeth but never eat, and I fear a tangle.", "A comb", "A saw", "A wolf", "A key"),
            new Riddle("I follow you all day and leave you when the light goes out.", "Your shadow", "Your hunger", "Your dog", "Your name"),
            new Riddle("It belongs to you, but your friends use it far more than you do.", "Your name", "Your sword", "Your purse", "Your shadow"),
            new Riddle("I run all day and never tire. I have a bed and never sleep.", "A river", "A horse", "The wind", "A clock"),
            new Riddle("I am tall when I am young and short when I am old.", "A candle", "A tree", "A mountain", "A king"),
            new Riddle("Whoever makes me sells me. Whoever buys me does not need me. Whoever needs me never sees me.", "A coffin", "A crown", "A sword", "A map"),
            new Riddle("I have cities without houses, forests without trees and rivers without water.", "A map", "A dream", "A desert", "A ruin"),
            new Riddle("I must be broken before anyone can use me.", "An egg", "A plate", "A sword", "A boot"),
            new Riddle("Say my name and I am gone.", "Silence", "A ghost", "A demon", "A dragon"),
            new Riddle("I have one eye and cannot see, but I mend what is torn.", "A needle", "A cyclops", "A storm", "A healer"),
            new Riddle("I fly without wings and weep without eyes.", "A cloud", "A bat", "An arrow", "A banshee"),
            new Riddle("I get wetter the more I dry.", "A towel", "A well", "A desert", "A sword"),
            new Riddle("I have a neck but no head, and I wear a cork for a hat.", "A bottle", "A swan", "A headless knight", "A lute"),
            new Riddle("I can be cracked, told, played and made, and a bard has a hundred of me.", "A joke", "A nut", "A lute", "A crown"),
            new Riddle("I guard the house but never bark, and only one small friend can open my mouth.", "A lock", "A dog", "A gargoyle", "A knight"),
            new Riddle("I come once in a minute, twice in a moment, and never in a thousand years.", "The letter M", "A heartbeat", "A blink", "Good luck"),
            new Riddle("Two brothers live side by side and never see each other.", "Your eyes", "Two kings", "The sun and moon", "Two rivers"),
            new Riddle("Light as a feather, yet the strongest giant cannot hold me for long.", "Breath", "A cloud", "An apple", "A spear"),
            new Riddle("I am always coming but never arrive.", "Tomorrow", "The tide", "Winter", "The tax man"),
            new Riddle("I am full of holes, and still I hold water.", "A sponge", "A sieve", "A net", "A broken cup"),
            new Riddle("You can keep me only after giving me to someone.", "Your word", "Your gold", "Your sword", "Your coat"),
            new Riddle("I have a hundred legs and cannot stand. I sweep all day and own no floor.", "A broom", "A centipede", "A spider", "A table"),
            new Riddle("The day I am born I am a sliver. In two weeks I am whole. In four I am gone.", "The moon", "A mayfly", "A loaf of bread", "A wound"),
            new Riddle("I climb the chimney, but never come back down it.", "Smoke", "A thief", "A stone", "A cat"),
            new Riddle("I bite without teeth, whistle without lips, and nobody has ever seen my face.", "The wind", "A snake", "A ghost", "A flute"),
            new Riddle("Turn me on my side and I am everything. Cut me in half and I am nothing.", "The number 8", "A coin", "A snake", "A ring"),
            new Riddle("I have a face and two hands, but no arms and no legs.", "A clock", "A mermaid", "A statue", "A doll"),
            new Riddle("I have leaves but no branches, and a spine but no bones.", "A book", "A tree", "A fern", "A snake"),
            new Riddle("White as a bone, I fall without a sound. Hold me and I am water.", "Snow", "A feather", "Milk", "A pearl"),
            new Riddle("Door one hides a fire, door two a lion that has not eaten for three years, door three a pit of blades. Which is safest?",
                "Door two", "Door one", "Door three", "None of them"),
            new Riddle("Four heroes share one torch and four loaves. Each hero takes one, and one loaf is still in the bag. How?",
                "One took the whole bag", "One hero was a ghost", "A baker joined them", "They ate the torch"),
            new Riddle("A dwarf has more than three coins and fewer than nine. He can share them evenly with one friend or with two. How many?",
                "Six", "Four", "Five", "Eight")
        };
    }
}
