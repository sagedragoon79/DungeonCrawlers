# DungeonCrawlers

A fantasy survivor game for phones and handhelds. You build a party of four heroes and steer them together through a dungeon while they fight on their own.

This is milestone 2: full runs in five dungeons, and a town to grow stronger in between runs. Pick a party, level up, beat the boss that arrives after three minutes, and get out with its hoard.

## Play it

1. Install Unity 6000.7.1f1 with Android Build Support.
2. Open this folder as a project and open `Assets/DungeonCrawlers/Scenes/Combat.unity`.
3. Press Play. `Dungeon Crawlers > Build Android` and `Build Windows` in the menu bar write to `Builds/`.

| | Touch | Gamepad | Keyboard |
| --- | --- | --- | --- |
| Steer | Drag on the left half of the screen | Left stick or D-pad | WASD or arrows |
| Scoot | Round button with a winged boot | Right trigger | Space |
| Change formation | Formation button | Right shoulder | Tab |
| Signature abilities | Four round buttons | A, B, X, Y | 1, 2, 3, 4 |
| Auto-cast for one hero | Small Auto button | Left shoulder and their ability button | Shift and 1, 2, 3, 4 |
| Auto-cast for everyone | Auto-cast button | Left shoulder | C |
| Menus and upgrade cards | Tap | D-pad and A | Mouse, or arrows and Enter |
| What a menu button does | Press and hold it | Y | Point at it with the mouse, or I |
| Pause | Pause button, or the phone's back button | Start | Escape |
| Go back in menus | On-screen buttons, or the phone's back button | B | Escape |

**Scoot** makes the whole party run 80% faster for 1.5 seconds, to get out of a marked area. It is ready again 15 seconds after it was used. The numbers are in `SimConfig.cs`.

Pick four of eleven classes. Everyone has three abilities: an attack, one on a button, and one that goes off by itself. Most of those wait for enemies to crowd in, and the healing ones for someone to be hurt.

| Class | Attack | Button | By itself |
| --- | --- | --- | --- |
| Paladin | Holy sword sweeps | **Taunt:** enemies rush in, and most of their damage is blocked | Lay on Hands heals a badly hurt hero |
| Ranger | Piercing arrows | **Volley:** arrows rain on the thickest crowd and mark enemies to take 30% more damage | Caltrops hurt and slow a little |
| Wizard | Burning firebolts | **Ice Storm:** hurts the biggest group in range and slows it a little | Arcane Nova hurts everyone around |
| Cleric | Pulses that heal heroes and hurt the undead | **Sanctuary:** heals heroes who stay inside | Prayer heals a badly hurt hero |
| Rogue | Fast daggers with critical hits | **Shadow Strike:** six heavy hits that chain through a tight group | Smoke Bomb slows and weakens |
| Druid | Thorn patches that slow and hurt | **Entangle:** roots a crowd to the spot | Healing Bloom heals the whole party |
| Warlock | Shadow bolts whose curse bursts when an enemy dies | **Soul Drain:** turns a crowd's life into healing | Dread slows and weakens |
| Barbarian | A spinning axe that hits harder when wounded | **Leap:** crashes into the biggest crowd | Ground Stomp hurts and slows |
| Fighter | Spear thrusts up close, thrown spears at a distance | **Rally:** the whole party attacks faster | Parry pushes a crowd back |
| Bard | Music that jumps between enemies. The party attacks 10% faster | **Encore:** everyone else's abilities return 5 seconds sooner | Soothing Song heals the whole party |
| Shaman | Lightning that jumps between enemies | **Spirit Totem:** heals the whole party and strikes enemies around it | Thunder Ward shocks everyone around |

Some of them work together. Sweeps shatter frozen enemies, and burning enemies that die inside a Sanctuary heal the party.

At hero level 10 each class can take one of three prestige classes, listed in `PrestigeClass.cs`. A Ranger, for example, becomes a Monster Hunter, a Beastmaster or an Arcane Archer. Each brings a button and an automatic ability of its own:

| Class | Prestige class | Button | By itself |
| --- | --- | --- | --- |
| Paladin | Crusader | Consecration | Holy Flare |
| Paladin | Guardian | Divine Shield | Greater Lay on Hands |
| Paladin | Avenger | Day of Wrath | Rebuke |
| Ranger | Monster Hunter | Killing Shot | Bear Trap |
| Ranger | Beastmaster | Call of the Pack | Wolf Guard |
| Ranger | Arcane Archer | Starfall | Arcane Burst |
| Wizard | Pyromancer | Blastnova | Flame Wave |
| Wizard | Cryomancer | Blizzard | Frost Nova |
| Wizard | Archmage | Time Stop | A stronger Arcane Nova |
| Cleric | High Priest | Miracle | Guardian Angel |
| Cleric | War Priest | Holy Wrath | Smite |
| Cleric | Oracle | Hallowed Ground | Foresight |
| Rogue | Assassin | Assassinate | Backstab |
| Rogue | Shadowdancer | Shadow Dance | Shadowstep |
| Rogue | Trickster | Decoy | Flash Powder |
| Druid | Shapeshifter | Roar | Regrowth |
| Druid | Stormcaller | Tempest | Thunderclap |
| Druid | Grove Keeper | Ancient Grove | Great Bloom |
| Warlock | Necromancer | Raise the Dead | Bone Spikes |
| Warlock | Demonologist | Summon Demon | Hellfire |
| Warlock | Hexer | Doom | Hex |
| Barbarian | Berserker | Frenzy | Bloodlust |
| Barbarian | Juggernaut | Leap, ending in a shout | Unstoppable |
| Barbarian | Blood Reaver | Crimson Leap | Blood Nova |
| Fighter | Blademaster | A longer Rally | Blade Storm |
| Fighter | Dragoon | Dragon Leap | Spear Sweep |
| Fighter | Knight | Shield Wall | Hold the Line |
| Bard | Skald | War Song | Battle Shout |
| Bard | Virtuoso | Grand Encore | A quicker Soothing Song |
| Bard | Siren | Siren's Call | Lullaby |
| Shaman | Spiritwalker | Greater Totem | Spirit Link |
| Shaman | Elementalist | Fire Totem | Lava Burst |
| Shaman | Earthbinder | Earth Totem | Stone Spikes |

With two prestige classes, a hero keeps the button, the automatic ability and the kind of shot of the first one, and gets every other bonus of both.

A round button pulses white when its ability would do the most good. Auto-cast starts switched on and uses the same rule. Each hero has their own switch, which is remembered between runs.

The game opens on a main menu with Play, Sound and Quit. Play shows three saves, each with its party, deepest depth, heroes and gold. Pick one to play it, or an empty one for a new game. Delete empties a save for good, after a question. Pausing a run offers Resume, Leave the run and Quit game. Leaving or quitting ends the run but keeps the gold and experience it earned. The game also pauses by itself when it goes to the background.

When a hero falls, hold the party beside them for three seconds to revive them. A standing healer makes it faster: two seconds with a Cleric, and just over one with a High Priest. Only the best healer counts.

## Dungeons

The depths take turns through five dungeons, each with its own floor plan, enemies and boss. Pillars stand in different places every run. They block walkers and enemy shots, but not your own shots.

Every run builds a new map around a great hall. There are five layouts: a crossroads, long galleries, a ring of rooms like a cloister, one winding way, and very long halls. Each dungeon uses the ones that suit it. Side rooms can be open or have blocks, islands, columns, dividing walls or niches in them. Rooms stay dark until the party has looked into them, and the small map at the top right fills in along the way. Walls stop everyone's shots and sight, so a hallway is a good place to make a horde line up, but enemies come from both ends. Only Wraiths and the Gravewarden pass through walls. Arrows beside the party point along the way to walk.

- **The treasury** lies behind a locked door and holds the golden chest. Find the key in one of the side rooms, or pick, smash or knock the lock like that of a chest.
- **Secret passages** look like any other wall. A Rogue, Ranger, Bard or Halfling finds one when the party walks right along that wall: a crack shows, and a moment later the wall gives way. One leads to a hidden room with a chest, and others are shortcuts. Nothing the party needs is ever behind one.
- **Iron gates** hang in two hallways. When the party has walked through with a crowd at its heels, the gate falls behind it for six seconds. Shots and spells pass through the bars, and the horde has to wait or walk around. Then it stays up for at least twelve seconds. A boss smashes it for good.
- **A healing spring** stands in one of the rooms. It gives every hero 45% of their health back, once per dungeon, and waits until the party is really hurt.
- **Sleeping monsters** lie around the key, with a giant guardian that drops a power boost. They wake when someone comes close or hurts one of them.
- **Traps** lie in the hallways: spikes, webs, flames, spores or frost, depending on the dungeon. A trap goes off just after a hero steps on it and hits everyone on it, enemies too. Stay near a known trap without stepping on it to disarm it.

Rogues, Rangers, Bards and Halflings are scouts. Each point of scouting, up to three, lets the party notice traps and secrets from further away and disarm traps faster. With a scout, a disarmed trap is rebuilt: it then goes off six times under crowds of enemies and leaves heroes alone.

| Depths | Dungeon | New enemies | Boss |
| --- | --- | --- | --- |
| 1, 6, 11 and so on | The Crypt | The original five | **The Bone King:** bursts, charges, calls skeletons |
| 2, 7, 12 and so on | Spider Caverns | Spiderling packs; Webspinners, whose webs slow the party | **The Broodmother:** fans of webs, double charges, hatches spiderlings |
| 3, 8, 13 and so on | The Ember Forge | Imps throw fire at your feet; Embers blow themselves up; Shieldbearers shrug off plain shots | **The Cinder Golem:** the floor erupts under every hero |
| 4, 9, 14 and so on | Rotting Marsh | Sporecaps leave poison; Boars dash; Shamans heal others | **The Mire Queen:** poison pools and charges |
| 5, 10, 15 and so on | Pale Sanctum | Wraiths drift through pillars; Necromancers raise skeletons | **The Pale Lich:** spirals of shots, blinks around the room |

From depth 6, some enemies are champions with a coloured ring: gold giants, blue swift ones, and orange ones that explode after death. Bosses also attack faster below half health. From depth 11, every boss knows one more move.

At 60% health a boss changes and brings out a move of its own:

| Boss | Its own move | What to do |
| --- | --- | --- |
| The Bone King | Three rings of bone break through the floor, one further out after the other | Step into a ring that has just gone |
| The Broodmother | Lays four eggs that hatch into spiderlings after six seconds | Smash them |
| The Cinder Golem | Fire runs outward in a cross, then along the lines in between | Stand between the lines and strike, because it is worn out until the fire ends |
| The Mire Queen | Dives, follows the party under the floor and bursts out of it | Leave the red circle |
| The Pale Lich | Raises three soul lanterns. While one burns, he takes 40% of all damage | Break them, or wait ten seconds |

Step out of everything marked red. One charge takes about two thirds of the health of a hero who is no tank and more than a third of a tank's, other areas about half and a quarter. Shots of a boss fly through heroes and hit everyone in their way.

A boss that charges into a wall or a pillar is dazed for two seconds and takes half again as much damage.

### Loot draws a crowd

The more the party carries, the more monsters come for it. Gold, the sack and items picked up in this run all count, and gold in town does not. Gold is worth less the deeper the dungeon, so a run fills up at about the same pace at every depth. From a haul of 800 on, and with every 400 more, 5% more enemies come, up to twice as many. The number beside the gold shows how many. On the first floor that is about 10% when the boss falls; two floors further down it is about half again. During the escape the extra enemies come at their full rate, while the usual ones hold back. The crowd stays for the rest of the run, so the way to be rid of it is to boogie: get out of the gate and back to town. The numbers are in `SimConfig.cs` beside `HaulPerLevel`.

### After the boss

A fallen boss heals the party a little and spills its hoard: eight piles of gold around it. A gate opens a long walk away, with an arrow pointing to it, and the dungeon falls apart. Stones come down in the Crypt, eggs hatch in the Spider Caverns, cracks run through the Ember Forge, poison rises in the Rotting Marsh, and the Pale Lich's curse sends rows of shots through the Pale Sanctum.

The piles go into a sack, which only counts once the party is out. After 25 seconds the **Gravewarden** comes for anyone still inside. It is nearly as fast as the party, and any hero it touches falls at once. When someone is close, it raises its scythe, and a red half circle shows where the blow will land: it hits everyone inside and takes about three quarters of a Wizard's health. Afterwards it stands still for a moment. It carries gold for those who can beat it.

At the gate there are two ways to go:

- **Boogie** home to town with the sack and win the run.
- **Go deeper** into the next dungeon, up to four floors in one run. Upgrades stay, fallen heroes get back up, and the next boss arrives after a minute. Each floor has tougher enemies. Its boss doubles the sack and spills a hoard of its own, but a party that falls loses the whole sack.

Beating the first boss opens the next depth, even if the party falls afterwards.

## Treasure

Every dungeon holds four chests in its side rooms. The golden one is in the treasury, and one more is in the secret room. An arrow beside the party points to a chest that it has seen and is now off screen. Stay inside its ring to work on the lock, which takes six seconds, or nine for the golden one. Progress stays if you have to leave. Some heroes make it faster:

| Class | How they help |
| --- | --- |
| Rogue, Bard | Pick the lock |
| Wizard | Casts Knock, which undoes three seconds of the lock at once |
| Barbarian | Smashes the chest every second |
| Fighter, Druid, Warlock, Shaman | Pry it, grow roots into it, send an imp or ask the spirits, which helps a little |

Different classes add up, but two of the same class do not. Fallen heroes cannot help.

Not every chest is what it seems:

- **Trapped chests** look like any other until the party has had them in sight for five seconds, or half that with a standing Ranger, Rogue, Bard or Halfling. Then steel spikes stick out of the lid, and the lock has to wait until the trap is disarmed. Staying in the ring does that in four seconds, and scouts are up to seven times as fast. If the lock opens before anyone notices, the trap goes off in the whole ring just after.
- **Mimics** attack when the lock is half open. One lunges like a boar, and leaves the chest's treasure, three more coins and a rare item or better when it dies. Golden chests are never mimics.

Chests hold gold and boosts, and enemies sometimes drop them too. Boosts wait on the floor for 25 seconds until you walk over them: **Potion** heals, **Might**, **Haste** and **Shield** last eight seconds, **Magnet** pulls in every gem, and **Hourglass** makes all abilities ready.

## Puzzles

Every floor has a puzzle, in a side room or, for the mirrors, across several rooms. Nobody has to solve it, but a solved one brings up a golden chest that
opens quickly and is never trapped or a mimic. Every party can solve every puzzle, and some heroes make it easier.

| Puzzle | What to do | A mistake | Who helps |
| --- | --- | --- | --- |
| Dancing plates | Stand on all four plates at once. Three patterns come up in turn: one for Diamond, one for Square, one for Snake | None possible | Cleric, Druid, Shaman: hold still for half as long |
| Singing stones | Step on the slab, listen to the tune, then walk over the stones in the same order. Four notes, five from depth 6 | Monsters come, and the third mistake ends it | Anyone who scouts: the next stone glimmers |
| Light and mirrors | Follow the light of the lamp through several rooms and stand still beside a mirror to turn it, until the light falls on the crystal. Two mirrors lead nowhere. The small map shows the light and the mirrors seen so far | None possible | Paladin, Fighter, Barbarian: turn mirrors twice as fast |
| Stone face | Answer a riddle. The run waits, and the party can walk away and come back | Monsters come, and the face falls silent | Wizard, Warlock, Bard: each rules out a wrong answer, two at most |

Monsters keep coming in the meantime. Each floor of a run has another kind of puzzle, and
kinds from the last runs come up less often. The numbers are in `SimConfig.cs` beside `PuzzleChest`.

Riddles come in twelve kinds. The written ones are in `Sim/Riddle.Written.cs`, one line each. `Sim/Riddle.Made.cs` makes
new ones every time: sums, sequences, liars, hidden words, orders, and questions about the run and the dungeons. The save
remembers which ones a player has heard, so nothing comes back before the rest of its kind has been asked.

## Shrines

Two shrines stand in the side rooms of a dungeon. Stay inside the ring to charge one. The fight then waits while you choose.

- **Altar:** choose one of three blessings for the whole party, which last until the run ends. A Paladin or a Cleric prays, which charges it in four seconds instead of seven. Both together take less than three.
- **Cursed idol:** offers a handful of gold for one curse, or the whole hoard for three. Each curse gives every enemy, the boss included, 10% more health and 8% more damage until the run ends. A standing Warlock carries one curse at no cost, and you can always leave the gold. The idol falls asleep when the boss arrives.

| Blessing | What it does for everyone |
| --- | --- |
| War | 12% more damage and healing |
| Swiftness | Attacks 12% faster |
| Stone | Takes 12% less damage |
| Life | 20% more health |
| Renewal | Regains 1% of full health each second |
| Insight | Abilities return 25% sooner |
| Wind | Walks 15% faster and attacks 5% faster |

## Dungeon surprises

Something out of the ordinary happens in every run: one surprise at depth 1, and one or two further down. They come on the first floor, at 0:50 and 1:50. All but the vault are over when the boss arrives. A bar at the top shows how it is going.

- **Treasure goblin:** a goblin grabs a chest and runs. Catch it within 16 seconds and the chest opens at once, with the goblin's own coins on top. Otherwise both are gone.
- **Restless souls:** for 40 seconds, half of the dead leave a soul behind. Walk over it within eight seconds, or it rises as a Wraith. Every twelfth soul laid to rest leaves a boost. A standing Paladin or Cleric reaches souls from further away.
- **Cracked wall:** a weak spot in the left or right wall that only a Dwarf, a Paladin, a Fighter, a Barbarian or a Druid in bear form can break. One of them needs about eight seconds, a Fighter six and a Barbarian two, and several share the work. Without any of them the wall holds, and the party is told who could break it. Behind it lies a vault with a golden chest. Don't stay, because after seven seconds the ceiling starts to come down, harder and harder.
- **Darkness:** the lights go out for 45 seconds, and one hero carries a torch that burns down. Each of the four braziers lights it again once. Enemies outside the light are faster, tougher and hit harder, but drop three times the gold and more boosts. If the bearer falls, the closest hero takes the torch.
- **Waking dungeon:** every kill disturbs the dungeon, and every quiet moment or fallen hero calms it. When it wakes, it sends one or two champions that carry coins and a boost.

## Heroes and races

A new player starts with four heroes: a Paladin, a Ranger, a Wizard and a Cleric. The rest are found along the way. There is one hero for every race and class, 80 in all, each with their own name.

- **Captives:** a cage appears partway through a run, with an arrow pointing to it. Stay inside its ring to open it, the same way as a chest. The hero inside joins for good, even if the run is lost. There is a captive in every run until you have every class, and after that a rescue is followed by one run without.
- **Tavern:** three adventurers wait to be hired for gold, and each hire makes the next one dearer. New ones come after every finished run, or when you buy a round.

Heroes found deeper down join at a higher level, up to 15.

| Race | Bonus |
| --- | --- |
| Human | 4% more damage, healing and health; learns 15% faster |
| Elf | Attacks 8% faster |
| Dwarf | Takes 10% less damage, and breaks cracked walls |
| Halfling | 12% more chance of a critical hit |
| Orc | Up to 25% more damage when wounded |
| Gnome | Abilities return 15% sooner |
| Dragonkin | Attacks set enemies on fire, or burn hotter |
| Fiendkin | 1.5% of damage dealt returns as health |

Saves from before there were races keep every hero. Each gets the race that suits their class. A copy of the old save stays beside it as `profile.json.v1`.

## Party traits

Every hero brings one trait from their class and one from their race. Any two heroes who share a trait switch its bonus on for the whole party and the whole run, even if they fall. A third hero with the same trait adds nothing, so a mixed party gets more than four of a kind.

| Trait | Classes | Races | Bonus |
| --- | --- | --- | --- |
| Martial | Fighter, Barbarian | Dwarf, Orc | Everyone takes 8% less damage |
| Holy | Paladin, Cleric | Dragonkin | Healing by heroes is 10% stronger, and everyone slowly regains health |
| Arcane | Wizard, Bard | Gnome | Everyone's abilities return 12% sooner |
| Wild | Ranger, Druid, Shaman | Elf | The party walks 8% faster |
| Shadow | Rogue, Warlock | Halfling, Fiendkin | Everyone has 6% more chance of a critical hit |

A Human fills in for one trait that is a hero short, whichever the party needs. Three more bonuses have rules of their own:

- **Motley Crew:** four different classes and four different races make everyone's damage and healing 4% stronger.
- **Partners in Crime:** with a Rogue and a Bard, coins are worth 50% more.
- **Uneasy Truce:** a Paladin and a Warlock each deal 15% more damage, but refuse each other's healing.

Hero cards at the dungeon gate and in the tavern show both traits beside the portrait. At the gate, a trait has colour when it is on. The Party traits button there and in the pause menu lists them all.

## Team techniques

When two heroes each raise the right upgrade to level 5 in the same run, they learn a shared attack. It works by itself every few seconds, for as long as both are standing, and grows with their level, skills and gear. Upgrade cards show which techniques they lead to. Once a technique is begun, one card on every level-up leads to it. Techniques last until the run ends.

### Re-rolls

A button below the upgrade cards swaps them for others. Each re-roll costs a third of the gold the run had when the cards came up. The price stays the same until a card is taken, so three re-rolls take all of it. Gold in town is never touched. Cards that were passed over only come back when there are no others, or when one leads to a technique that is already begun. The crowd that the gold has drawn stays, but it doesn't grow again until the haul is bigger than before. Without enough gold the button is grey and says so. `RerollsPerOffer` in `SimConfig.cs` sets how many there are.

Every two classes have one together, so any four different classes can learn six. One upgrade can lead to more than one of them. The pause menu and the dungeon gate list the ones a party can learn.

| Technique | Upgrades | What it does |
| --- | --- | --- |
| **Meteor Volley** | Wizard's Big Blast, Ranger's Split Shot | Burning meteors crash down on enemies all around. |
| **Sunfire Blade** | Wizard's Hot Flames, Paladin's Heavy Blade | Three rings of holy fire spread out from the party. |
| **Dawn Aegis** | Cleric's Mending, Paladin's Iron Skin | When the party is hurt, a shield of light heals it and blocks most damage for 3 seconds. |
| **Sunlance** | Paladin's Long Reach, Ranger's Sharp Arrows | A lance of light pierces enemies and ricochets off walls, stronger with every bounce. |
| **Blessed Barrage** | Cleric's Wide Grace, Ranger's Quick Draw | Holy arrows rain all around the party and mark enemies to take 30% more damage. |
| **Judgement** | Cleric's Holy Might, Wizard's Quick Casting | Pillars of light strike the strongest enemies nearby. |
| **Dagger Dance** | Rogue's Quick Hands, Bard's Quick Fingers | Daggers circle the party to the music and cut anyone who comes close. |
| **Kiss of Death** | Warlock's Dark Power, Rogue's Weak Spots | One terrible blow to the strongest enemy nearby, and a curse on everyone beside it. |
| **Funeral Song** | Warlock's Fast Whispers, Bard's Echo | Three waves of dark music curse and slow every enemy they reach. |
| **Stampede** | Barbarian's Great Axe, Druid's Wild Power | Spirit beasts charge past the party and trample the biggest crowd. |
| **Thornwall** | Druid's Spreading Reach, Fighter's Long Arm | Spears of thorn burst from the floor, and hold and hurt everyone around the party. |
| **Whirlwind** | Barbarian's Wild Swings, Fighter's Footwork | A whirlwind of blades chases enemies and pulls them in. |
| **Thousand Cuts** | Rogue's Keen Edge, Fighter's Weapon Drill | Twenty lightning-fast cuts jump from enemy to enemy. |
| **War Drums** | Barbarian's Thick Hide, Bard's Sharp Notes | Three thundering beats throw enemies back and stop them in their tracks. |
| **Blighted Grove** | Warlock's Spite, Druid's Deep Roots | Cursed roots hold a whole crowd and feed its life to the party. |
| **Silent Verdict** | Paladin's Heavy Blade, Rogue's Shadow Flurry | Ghostly blades fall on the strongest enemies nearby and mark them to take 30% more damage. |
| **Sacred Grove** | Paladin's Iron Skin, Druid's Spreading Reach | Holy roots hold everyone around the party, and their life heals it. |
| **Eclipse** | Warlock's Soul Hunger, Paladin's Challenge | Rings of light and shadow spread out from the party, burning and cursing enemies. |
| **Hammers of Dawn** | Barbarian's Earthshaker, Paladin's Long Reach | Golden hammers crash down all around and stop enemies in their tracks. |
| **Ricochet Shield** | Fighter's War Cry, Paladin's Challenge | A thrown shield bashes through enemies and ricochets off walls, harder with every bounce. |
| **Battle Hymn** | Paladin's Challenge, Bard's Showstopper | Three waves of song slow enemies, and every blow heals the party. |
| **Crossfire** | Ranger's Sharp Arrows, Rogue's Weak Spots | Arrows and daggers fly through enemies and ricochet off walls, harder with every bounce. |
| **Falcon Dive** | Druid's Fast Growth, Ranger's Arrow Storm | A flock of falcons dives at enemies all around and slows them. |
| **Black Arrow** | Warlock's Soul Hunger, Ranger's Split Shot | A giant cursed arrow flies through everything in a long line. |
| **Giant Slayer** | Ranger's Arrow Storm, Barbarian's Thick Hide | One enormous shot at the strongest enemy nearby, which throws back everyone beside it. |
| **Spear Rain** | Ranger's Arrow Storm, Fighter's Weapon Drill | Spears rain on the biggest crowd and pin it to the floor. |
| **Whistling Arrows** | Ranger's Quick Draw, Bard's Showstopper | A singing stream of arrows sweeps all the way round the party. |
| **Shadowflame** | Wizard's Big Blast, Rogue's Keen Edge | A black flame hunts enemies down and sets them alight. |
| **Wildfire** | Wizard's Hot Flames, Druid's Fast Growth | Thorns grow under the biggest crowd and go up in flames. |
| **Void Rift** | Wizard's Deep Freeze, Warlock's Spite | A hole in the world opens under the biggest crowd and pulls everyone in. |
| **Earthquake** | Wizard's Deep Freeze, Barbarian's Earthshaker | The whole floor shakes, and enemies near and far can hardly walk. |
| **Dragon Lance** | Wizard's Deep Freeze, Fighter's War Cry | Dragon fire bursts from a spear and burns everything in a long line. |
| **Chain Lightning** | Wizard's Quick Casting, Bard's Showstopper | Lightning jumps from enemy to enemy in time with the music. |
| **Last Rites** | Rogue's Shadow Flurry, Cleric's Hallowed Ground | A final blow to the strongest enemy nearby. Its life heals the party. |
| **Spring Rain** | Cleric's Holy Might, Druid's Wild Power | When the party is hurt, warm rain heals it and slows every enemy nearby. |
| **Soul Harvest** | Cleric's Hallowed Ground, Warlock's Soul Hunger | Rings of pale light draw the life out of enemies and give it to the party. |
| **Wrath of Heaven** | Cleric's Mending, Barbarian's Wild Swings | Lightning strikes the strongest enemies nearby and stuns everyone beside them. |
| **Spirit Guard** | Cleric's Wide Grace, Fighter's War Cry | Ghostly shields circle the party and push away anyone who comes close. |
| **Choir of Light** | Cleric's Hallowed Ground, Bard's Sharp Notes | Beams of light shine out in six directions and mark enemies to take 30% more damage. |
| **Viper Nest** | Rogue's Shadow Flurry, Druid's Deep Roots | Snakes pour over the biggest crowd. Their venom makes it take 30% more damage. |
| **Blood Frenzy** | Barbarian's Earthshaker, Rogue's Quick Hands | Axe and dagger tear from enemy to enemy, and every cut heals the party. |
| **Angry Swarm** | Druid's Fast Growth, Bard's Echo | Bees follow the tune, chase enemies and slow them. |
| **Infernal Axe** | Warlock's Dark Power, Barbarian's Great Axe | A demon's axe sweeps all the way round the party and curses everyone it hits. |
| **Ghost Riders** | Warlock's Fast Whispers, Fighter's Footwork | Dead knights ride through the biggest crowd and leave a curse behind. |
| **Grand Finale** | Fighter's Long Arm, Bard's Quick Fingers | On the last note, spears shoot out in six directions and throw enemies back. |
| **Ancestral Shield** | Shaman's Quick Spirits, Paladin's Heavy Blade | When the party is hurt, the spirits of old heroes heal it and block most damage for 3 seconds. |
| **Storm Arrow** | Shaman's Forked Lightning, Ranger's Sharp Arrows | An arrow of lightning tears through everything in a long line and slows it. |
| **Thunderstorm** | Shaman's Ancient Totem, Wizard's Quick Casting | A storm breaks over the party, and lightning strikes all around. |
| **Spirit Spring** | Shaman's Thunderstruck, Cleric's Wide Grace | A spring wells up where the party stands. It slows enemies, and their life heals the party. |
| **Ball Lightning** | Shaman's Ancient Totem, Rogue's Quick Hands | A ball of lightning shoots through enemies and ricochets off walls, harder with every bounce. |
| **Cyclone** | Shaman's Thunderstruck, Druid's Spreading Reach | A cyclone settles on the biggest crowd, slows it and pulls it together. |
| **Restless Dead** | Warlock's Spite, Shaman's Quick Spirits | Angry spirits rise from under the strongest enemies and curse everyone beside them. |
| **Fist of Thunder** | Shaman's Thunderstruck, Barbarian's Thick Hide | One thundering blow to the strongest enemy nearby, which stuns everyone beside it. |
| **Storm Spear** | Shaman's Quick Spirits, Fighter's Weapon Drill | A spear of lightning sweeps all the way round the party and throws enemies back. |
| **Song of Ages** | Shaman's Forked Lightning, Bard's Echo | Three waves of an old song mark enemies to take 30% more damage, and every hit heals the party. |

## Music

The Sound button in the main menu and in the pause menu opens a list of songs. Every genre and every song has a switch with a tick, and only what is ticked plays, in random order, each song once before any comes back. Everything starts switched on, songs added later too. The first switch turns everything on, or everything off if it was all on; with nothing on, the game is silent. Pressing the name of a genre lists its songs, and pressing the name of a song plays it right away, even one that is switched off. A genre can have songs of its own for boss fights and for the escape: they start with the boss or the escape, and an ordinary song follows. A genre without them just plays on. A boss song of the genre that is playing goes first, and otherwise one of any genre that is on. The volume goes down to off. The game remembers the switches and the volume on each device.

## Sound effects

Attacks, abilities, bosses, treasure and menus have sounds of their own, with a volume beside that of the music. In a crowd only some of the small ones play, so there is always room for the rest. When a boss is about to strike, everything else gets quieter for a moment and a rough double note warns of it. A rumble means that the floor is about to break open. Things far from the party sound fainter, and those to the side come from that side.

## Omens, gods and oaths

Three ways to change a whole run. All of them open once the first boss is beaten.

**Omens** come from the fortune teller in town, who draws three. Take one for the next run, or none. The next run uses up the draw, and gold buys three others.

| Omen | What it does |
|---|---|
| **Blood Moon** | Healing also burns enemies close by, the undead most of all. Enemies hit harder. |
| **Falling Stars** | Stars crash down on the horde. Heroes who stay in the circle are hurt too. |
| **Year of the Swarm** | A third more enemies, each with less health. |
| **Rise of Giants** | Champions roam every depth and drop coins. |
| **Eclipse** | Abilities return much sooner, and all other attacks are slower. |
| **Burning Comet** | Heroes deal and heal more, but have less health. |
| **The Long Night** | The first boss comes later. |
| **Open Graves** | Fallen heroes stand up without help. Enemies hit harder. |

**Gods** wait in the temple. The party can follow one, for as many runs as it likes. On every second level, one of the cards on offer is a gift from that god, which helps all four heroes and has three levels.

- **Korrag**, god of war: Bloodlust, First Blood, Last Stand and Battle Drill, which turns a change of formation into a shockwave.
- **Nim**, the trickster: Loaded Dice, Smoke and Mirrors, Double or Nothing and Sticky Fingers.
- **Morwen**, keeper of graves: Grave Chill, Corpse Burst, Soul Harvest and Not Yet, which saves a hero from a deadly blow.

**Oaths** are sworn at the dungeon gate, in any combination, and hold until they are taken back. They add up: every 100% also brings one more rune stone from every boss.

| Oath | What it forbids | Gold |
|---|---|---|
| **Silence** | The abilities on the buttons | +50% |
| **Poverty** | Chests and vaults | +25% |
| **The Long Road** | Every formation but the Snake | +25% |
| **Fasting** | Half of all healing | +50% |
| **Valor** | Weak enemies: they have 30% more health and deal 15% more damage | +60% |
| **Sacrifice** | Reviving anyone before the next floor | +40% |

## Between runs

Every run earns gold and hero experience, won or lost. Heroes level up in the middle of a fight and keep their levels, but a fallen hero earns no experience until revived.

Every hero has their own level, skills, prestige class and gear. Two Rangers in the party are two heroes who share nothing. Heroes who leave the party wait in town with everything they own. Pick a hero's class again in the same place to switch to the next hero of that class.

Heroes stop at level 60, and the dungeon at depth 30. Later levels bring more than a skill point:

| Level | What opens |
| --- | --- |
| 10 | A prestige class |
| 30 | Mastery: every skill goes up to rank 10 instead of 5 |
| 40 | A second prestige class on top of the first. A Shapeshifter cannot be a Stormcaller too |
| 50 | Runs can start with the second level of an upgrade |

Gold is worth 25% more with each depth down to 10, and 15% more after that. The blacksmith's prices rise faster than that, so there is always something to spend it on. The great works help every hero in every run:

| Great work | Price | What it does |
| --- | --- | --- |
| War room | 75,000, then 187,500 and 468,750 | Runs begin with one, two or three free upgrade cards |
| Runic anvil | 300,000 | Every weapon holds one more rune |
| Phoenix statue | 1,000,000 | Once per run, a party that has fallen rises again in a burst of flame. The Oath of Sacrifice forbids it |
| Hall of heroes | 50,000, and 15% more each time | 2% more health, damage and healing per rank, up to rank 50 |

- **Dungeon gate:** choose the party and the depth. Beating its boss opens the next depth, where enemies are tougher and rewards are better.
- **Blacksmith:** heroes put on the loot from the dungeons here. Gold improves items and buys mystery ones, runes and trinkets.
- **Training hall:** each level gives a skill point for permanent skills. From level 5, two points let a hero start every run with one of their upgrades. From level 10, a hero can take a prestige class. Skills can be forgotten for free, but changing to another prestige class costs that hero 10,000 gold the first time and twice as much each time after, up to 100,000. A second prestige class is given up with the change, and can be chosen again for free.
- **Guild hall:** gold buys improvements that help every party, and great works that cost a fortune.
- **Tavern:** gold hires new heroes.
- **Quest board:** goals for your runs, with rewards to collect.
- **Fortune teller:** omens for the next run.
- **Temple:** gods to follow.

### Quests

All 43 quests are open from the start and count by themselves, so there is nothing to pick up first. The pause menu shows how a run is doing on each of them, and which ones it can no longer finish.

- **Gold:** most quests pay some, from 300 for a first win to 250,000 for winning at the last depth.
- **New cards:** winning three runs with a class unlocks a fifth upgrade card for it, for good. A Wizard, for example, gets Twin Flames, which adds one more bolt to every cast.
- **Titles:** the four heroes who finish a hard quest earn its title, such as "Mara the Unbroken" for a win in which nobody fell. The quest board is also the place to choose between a hero's titles.

Gold and cards wait at the quest board until you collect them there. Titles arrive at once.

### Runes

Every boss leaves behind the stone of its own rune. From depth 6 it leaves one more, and another every five depths. The party keeps stones even if it falls on the way out. The blacksmith carves them into one hero's weapon, up to rank 3, which makes them work more often. A weapon holds one to three runes, more on better ones. Swapping them is free.

| Rune | From | What an attack does every few seconds |
| --- | --- | --- |
| Bone | The Bone King | Bursts and hurts everything close to the target |
| Webs | The Broodmother | Holds the crowd in place, and slows bosses |
| Embers | The Cinder Golem | Sets the crowd on fire |
| Leeches | The Mire Queen | Heals the most hurt hero |
| Echoes | The Pale Lich | Strikes a second time |
| Reaping | The Gravewarden | Hits the target hard, and three times as hard when it is badly hurt |

### Loot

Enemies, champions, chests, goblins and bosses drop weapons, armour and charms with random bonuses. The party keeps what it picks up, win or lose, and gathers what is left when it walks out of the gate.

| Rarity | Colour | Bonuses |
|---|---|---|
| Common | White | Only what every item of its kind has |
| Magic | Blue | 1 or 2 random ones |
| Rare | Yellow | 3 or 4 random ones |
| Set | Purple | 3 or 4 random ones, all numbers 12% bigger than on a rare item, and what the pieces of a class set do together |
| Legendary | Orange | 3 or 4 random ones, all numbers 24% bigger than on a rare item, and a power of its own, such as a star that falls on the biggest crowd |

Deeper dungeons and deeper floors drop better items. There are 17 kinds, and each class uses only some of them: a Ranger shoots a bow or crossbow. Most drops suit someone in the party.

The blacksmith's page shows how much better or worse each item in the bag is for the chosen hero. "Wear the best" dresses all four heroes at once. The blacksmith can also:

- change one bonus of an item for another random one, for a higher price each time;
- reforge an old favourite to the level of the deepest open dungeon;
- sell a mystery item of the chosen kind, which is at least magic;
- disenchant items into essence. Changing a bonus and reforging cost essence as well as gold. A reforge takes about as much as two items of the same rarity hold.

An item belongs to the first hero who puts it on. That hero can take it off and wear it again, but nobody else can: it can only be sold or disenchanted. What heroes wore in older saves is theirs too.

The bag holds 60 items. When it is full, the least valuable one is sold. Gear from before there was loot becomes an item with the hero's name that is at least as good, and keeps its runes.

### Class sets

Every class has a set of three items: a weapon, armour and a charm. Only that class can wear them. Two pieces give a small bonus, and all three change how the class fights. The numbers are in `SimConfig`, and the rules in `CombatSim.Sets.cs`.

| Class | Set | Two pieces | All three |
| --- | --- | --- | --- |
| Paladin | Dawnguard | Health +12% | The button ability also shields the whole party, which takes 35% less damage for 4 seconds. |
| Ranger | Thousand Quills | Attack speed +8% | Every fourth attack also shoots in all directions. |
| Wizard | Threefold Star | Power of abilities +15% | Every third attack splits into three, and the two new shots hit twice as hard. |
| Cleric | Overflowing Grace | Healing +15% | Healing that nobody needs becomes holy fire around the Cleric. |
| Rogue | Night's Edge | Critical damage +30% | Every critical hit brings the button ability back 0.9 seconds sooner. |
| Druid | Wildheart | Ability recharge +12% | Every fourth attack roots everyone around its target and heals the party by 2%. |
| Warlock | Soulbinder | Damage and healing +8% | Every sixth cursed enemy that dies rises and fights for the Warlock for 8 seconds. |
| Barbarian | Red Harvest | Damage returned as health +0.5% | Every kill makes the Barbarian hit 3% harder, up to 75%. It lasts until 4 seconds pass without one. |
| Fighter | Unbroken Line | Damage blocked +7% | Every third attack also strikes everyone around the Fighter and throws them back. |
| Bard | Grand Finale | Ability recharge +12% | The button ability also readies everyone's automatic ability, and the party attacks 15% faster for 5 seconds. |
| Shaman | Storm Circle | Damage and healing +8% | Every fourth attack calls lightning down on five enemies around the party. |

From item level 10 on, every boss and the Gravewarden can leave a piece for someone in the party, with a chance of 40% that grows to 80% deeper down. This roll is separate from all other loot. A set piece that is disenchanted also leaves a relic shard, and three shards make a missing piece.

### Trinkets

A hero wears one trinket, which only works while they stand in the right place. In a run its icon beside the hero's health is bright while it works, so changing formation changes which trinkets help.

| Trinket | Works | Bonus at rank 1 to 5 |
| --- | --- | --- |
| Vanguard Banner | In front | 10 to 26% less damage taken |
| Duelist's Gauntlet | In front | 15 to 35% more damage |
| Flanker's Spurs | In the middle | 8 to 20% faster attacks |
| Field Satchel | In the middle | Regains 0.4 to 1.2% health a second |
| Sage's Lantern | At the back | 15 to 35% faster ability recharge |
| Rearguard Cloak | Last in a Snake | 15 to 35% more critical hits |
| Firewalker's Anklet | At the back | Sprints off dangerous ground, which hurts 25 to 55% less |

A Diamond has the first hero in front, the last at the back and the other two in the middle. A Square has two in front and two at the back. A Snake has a first, two in the middle and a last.

Progress is saved in Unity's persistent data folder: `profile.json` is the first save, `profile-2.json` and `profile-3.json` are the others, and each has a backup that ends in `.old`. Deleting a save in the game removes its files.

The same folder holds `runs.jsonl`, a history with one line per run: which save, party, depth, result, shrines and each hero's totals. It is only for checking balance, stays on the device, and can be deleted at any time.

## Code

- `Assets/DungeonCrawlers/Sim`: the combat rules in plain C#, with no Unity code. Every tunable number is in `SimConfig.cs`, what each dungeon changes is in `Dungeon.cs`, the floor plans are in `DungeonMap.cs` and what happens in them in `CombatSim.Map.cs`, the upgrades are in `Upgrade.cs`, the team techniques are in `Technique.cs`, the party traits are in `PartyTrait.cs`, the blessings are in `Shrine.cs`, the surprises are in `CombatSim.Surprises.cs`, loot is in `Item.cs`, `ItemBase.cs`, `Affix.cs`, `LegendaryPower.cs` and `CombatSim.Loot.cs`, runes and trinkets are in `Rune.cs` and `Trinket.cs`, and omens, gods and oaths are in `RunRule.cs` and `PatronCard.cs`. The quests are in `Sim/Progress/Quest.cs`. `Sim/Progress` holds everything that lasts between runs, with its prices.
- `Assets/DungeonCrawlers/Game`: input, drawing and the on-screen controls.
- `Assets/DungeonCrawlers/Editor`: project setup and build menu.
- `Music`: the script that puts songs into the game.
- `Sounds`: the scripts that make the sound effects, or put recordings in their place.
- `Art`: Python code that draws every sprite, in 32x32 pixels and the Endesga 32 colours. The frames, buttons, bars and icons of the menus are in `Art/ui.py`, and `Menus.Look.cs` puts them together. `Art/fonts.py` makes the fonts from Jersey 10 and Jersey 25, and from Roboto for the painted main menu.
- `Tests/Sim.Tests`: tests of the rules, including bots that play whole runs to check difficulty.

To change a sprite, edit its drawing in `Art` and make the sheet again. This needs Python with Pillow and NumPy:

```
cd Art && python3 build.py
```

The main menu is a painting. `Art/mainmenu.jpeg` is the picture and `Art/mainmenu-buttons.jpeg` the same one with painted buttons. After changing one, run `python3 mainmenu.py` in `Art`: it takes the name of the game and the buttons out as parts of their own, which the game places to suit the screen, and fills in the wall behind the name. The flickering torches (`MovingPicture.cs`, `MovingLights.cs`) and the eyes of the bone king are at fixed places in the picture, so move them there too.

All sprites share one scale, 32 pixels to a unit, and the camera only zooms in whole steps. Draw something bigger on a bigger canvas instead of scaling it up.

To add a song, give the script a sound file, a genre and a title. It needs Python with NumPy, and ffmpeg:

```
cd Music && python3 add_song.py song.wav Tavern "Last Round"
```

Add `Boss` or `Escape` at the end for a song that this genre plays in those moments. The script keeps the part of the song that repeats best, usually 40 to 60 seconds, makes all songs equally loud, shrinks them and writes the list that the music screen shows. A new genre gets its own button, up to nine of them, and a genre can have any number of songs. The game repeats a loop for two minutes and then fades to the next song. One song adds about 0.7 MB to the game.

Every sound effect is made by a function in `Sounds/make_sounds.py`. After changing one, make it again by its name. To use a recording instead, name the sound and one or more files, which then take turns. Both need Python with NumPy and SciPy, and ffmpeg:

```
cd Sounds && python3 make_sounds.py Chest
cd Sounds && python3 add_sound.py Chest chest.wav
```

The names are in `SoundKind.cs`, `SoundMap.cs` says when each one plays, and `SoundTraits.cs` how loud and how often.

The tests need the .NET 10 SDK but not Unity:

```
dotnet test Tests/Sim.Tests
```

To compare the difficulty of the dungeons, run the test `DungeonReport` the same way as the one below.

`DungeonMapReport` compares each dungeon with one open room, and `CampReport` shows how far a party gets that never leaves a hallway.

To see how many parties survive the floors below the first, and what it pays, run `FloorReport` the same way.

To compare the races, run the test `RaceReport` the same way.

`BlessingReport` compares the blessings of an altar, and `BargainReport` the bargains of an idol.

`SurpriseReport` compares runs with each of the surprises.

`RuleReport` compares omens, gods, their cards and oaths.

`TraitReport` compares the party traits, and `EquipmentReport` the runes and trinkets. `PowerReport` compares the legendary powers, `DropReport` counts the loot of a run, and `VeteranReport` plays with a save full of gold and old gear.

`CardReport` compares the quest cards with the other cards of each class.

`TechniqueReport` compares the team techniques, and `LearningReport` shows how soon a run gets one.

To see how a player's first 25 runs go with the current prices and depths:

```
dotnet test Tests/Sim.Tests --filter Name=Campaign --logger "console;verbosity=detailed" -- NUnit.ExplicitMode=None
```
