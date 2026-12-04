using System.Collections.Generic;
using UnityEngine;

namespace Orasyon.Battle
{
    /// <summary>
    /// Enemy speech bubbles (Bookworm Adventures style). Each creature has a few lines for intro, taunts,
    /// weakness reactions and low-HP desperation. Bosses also have phase-change lines.
    /// </summary>
    public static class EnemyDialogue
    {
        private static readonly System.Random rng = new System.Random();

        public static string Intro(CharacterDefinition enemy)
        {
            if (enemy == null) return "";
            if (!table.TryGetValue(enemy.name, out var lines)) return "";
            return Pick(lines.intro);
        }

        public static string Taunt(CharacterDefinition enemy)
        {
            if (enemy == null) return "";
            if (!table.TryGetValue(enemy.name, out var lines)) return "";
            return Pick(lines.taunt);
        }

        public static string Weakness(CharacterDefinition enemy)
        {
            if (enemy == null) return "";
            if (!table.TryGetValue(enemy.name, out var lines)) return "";
            return Pick(lines.weakness);
        }

        public static string LowHP(CharacterDefinition enemy)
        {
            if (enemy == null) return "";
            if (!table.TryGetValue(enemy.name, out var lines)) return "";
            return Pick(lines.lowHp);
        }

        public static string PhaseChange(CharacterDefinition enemy)
        {
            if (enemy == null) return "";
            if (!table.TryGetValue(enemy.name, out var lines)) return "";
            return Pick(lines.phase);
        }

        private static string Pick(string[] arr) => arr != null && arr.Length > 0 ? arr[rng.Next(arr.Length)] : "";

        private sealed class Lines
        {
            public string[] intro, taunt, weakness, lowHp, phase;
        }

        private static readonly Dictionary<string, Lines> table = new Dictionary<string, Lines>
        {
            // Chapter 1
            { "Ch1_1_DuwendeMinion", new Lines {
                intro = new[] { "You woke the king. Big mistake!", "Nobody trespasses here!" },
                taunt = new[] { "My club's bigger than your book!", "The king will deal with you!", "Hehe, you can't spell!" },
                weakness = new[] { "Ow! My beard!", "Not the club!" },
                lowHp = new[] { "The king won't like this...", "I'm telling!" }
            } },
            { "Ch1_2_EnchantedMushroom", new Lines {
                intro = new[] { "Breathe deep... just a little nap...", "*glow glow*" },
                taunt = new[] { "Sleepy yet?", "My spores are everywhere...", "You look tired." },
                weakness = new[] { "Stop stepping on me!", "My cap!" },
                lowHp = new[] { "Fading...", "The glow... going out..." }
            } },
            { "Ch1_3_DuwendeKing", new Lines {
                intro = new[] { "You dare enter my mound without asking permission? Tabi tabi po is NOT optional!", "Disrespect my home, face my wrath!" },
                taunt = new[] { "My minions softened you up nicely.", "Still standing? Impressive. Pointless, but impressive.", "This mound has stood for centuries. You won't." },
                weakness = new[] { "GOLD?! Where did you— Give that back!", "My treasure! How dare you!", "GNOME?! I am a KING!" },
                lowHp = new[] { "Perhaps... I underestimated you.", "The mound... remembers..." },
                phase = new[] { "Enough games! MOUND COLLAPSE!" }
            } },

            // Chapter 2
            { "Ch2_1_Bat", new Lines {
                intro = new[] { "Eeeee! Fresh blood!", "The trees whisper you're lost..." },
                taunt = new[] { "Can't catch me!", "The night is ours!", "Fly away, fly away~" },
                weakness = new[] { "My wing!", "Eeee! Stop that!" },
                lowHp = new[] { "Back to the cave...", "Too bright... too bright..." }
            } },
            { "Ch2_2_BaleteTree", new Lines {
                intro = new[] { "You pointed at me. Big mistake.", "My roots remember every insult..." },
                taunt = new[] { "Can't run from roots.", "The forest is on my side.", "Should've walked around." },
                weakness = new[] { "Not the bark!", "My leaves!" },
                lowHp = new[] { "Rotting... crumbling...", "Back to the soil..." }
            } },
            { "Ch2_3_Kapre", new Lines {
                intro = new[] { "You interrupt my smoke. Rude.", "This balete is MINE. Leave, or stay as fertilizer." },
                taunt = new[] { "Choke on this.", "Can't see through the smoke, can you?", "My cigar never goes out. Neither does my patience... oh wait, it just did." },
                weakness = new[] { "My smoke! You're clearing it!", "ASH?! Who told you that word?!", "The balete won't like this..." },
                lowHp = new[] { "Fine. You've earned passage.", "The smoke... fading..." },
                phase = new[] { "GREAT CLOUD! Drown in smoke!" }
            } },

            // Chapter 3
            { "Ch3_1_Santelmo", new Lines {
                intro = new[] { "Follow the light... follow me...", "Lost? I can help... hehe..." },
                taunt = new[] { "This way! No, that way!", "Round and round you go~", "What a pretty GLOW, yes?" },
                weakness = new[] { "Too bright!", "SPARK! Stop it!" },
                lowHp = new[] { "Flickering...", "The light... fades..." }
            } },
            { "Ch3_2_Sigbin", new Lines {
                intro = new[] { "Your shadow smells delicious.", "Walking backwards is faster than you think." },
                taunt = new[] { "Can't catch your own shadow!", "Midnight's coming...", "Hehehe... so dark..." },
                weakness = new[] { "My SHADOW! Give it back!", "The NIGHT betrays me?!" },
                lowHp = new[] { "Fading into darkness...", "Shadows... leaving..." }
            } },
            { "Ch3_3_Tiyanak", new Lines {
                intro = new[] { "Waaaah! Help meee! I'm lost!", "Please... take me home... heheheHEHEHE!" },
                taunt = new[] { "Fooled you!", "Wanna hold me? I bite!", "Aw, you look tired. GOOD." },
                weakness = new[] { "Stop singing that LULLABY!", "BABY?! I'm a MONSTER!", "The FOREST rejects me?!" },
                lowHp = new[] { "No! Not back to the trees!", "This isn't over!" },
                phase = new[] { "WAAAAAAHHHHH! INCONSOLABLE WAIL!" }
            } },

            // Chapter 4
            { "Ch4_1_Amalanhig", new Lines {
                intro = new[] { "I never tire. You will.", "Crawled out just for you..." },
                taunt = new[] { "Can't escape the grave.", "I'll drag you down.", "Death is patient." },
                weakness = new[] { "GRAVE?! Back already?!", "The BONES... crumbling..." },
                lowHp = new[] { "Back to the tomb...", "Dust... to dust..." }
            } },
            { "Ch4_2_Mangkukulam", new Lines {
                intro = new[] { "A new doll for my collection...", "Let's see... where should I put the first pin?" },
                taunt = new[] { "Does it hurt? Good.", "This PIN is for your knees...", "My dolls never complain." },
                weakness = new[] { "My DOLL! You broke it!", "WITCH?! I prefer 'artisan'!", "Stop cursing the CURSE!" },
                lowHp = new[] { "The pins... turning on me...", "Perhaps I used too many..." }
            } },
            { "Ch4_3_Wakwak", new Lines {
                intro = new[] { "WAK WAK WAK! Hear that? I'm close.", "The louder I call, the closer SHE is." },
                taunt = new[] { "WAK! Can't hit a moving target!", "SCREECH!", "My FEATHERS are sharper than your words!" },
                weakness = new[] { "My WING!", "The SKY rejects me?!", "Not the BEAK!" },
                lowHp = new[] { "Falling... can't... fly...", "The ROOST calls..." }
            } },
            { "Ch4_4_Manananggal", new Lines {
                intro = new[] { "By day, your neighbor. By night, your nightmare.", "My wings will carry me over every rooftop. Yours is next." },
                taunt = new[] { "Short words? Adorable. Try harder.", "DAWN is hours away.", "Blood... I smell it..." },
                weakness = new[] { "SALT?! Who told you?!", "GARLIC! Get it away!", "The DAWN! Already?!" },
                lowHp = new[] { "My body... where is it?!", "The SUN... it burns..." },
                phase = new[] { "I'm splitting apart! Now you face my TRUE form!" }
            } },

            // Chapter 5
            { "Ch5_1_Berberoka", new Lines {
                intro = new[] { "*glug glug glug* Ahhhh. Tasty pond.", "FLOOD incoming!" },
                taunt = new[] { "Can't swim? Shame.", "The MUD is hungry.", "Swallowing it alllll up!" },
                weakness = new[] { "FLOOD?! You're drowning ME?!", "The SWAMP betrays me!", "TOAD?! RUDE!" },
                lowHp = new[] { "Deflating...", "No more water..." }
            } },
            { "Ch5_2_Magindara", new Lines {
                intro = new[] { "My song carries far... listen closely...", "Sailors never forget my voice. You won't either." },
                taunt = new[] { "Sing with me~", "The WAVE obeys me.", "Beautiful, isn't it?" },
                weakness = new[] { "SIREN?! I prefer 'artist'!", "My SONG! You're breaking it!", "The CORAL... it's cutting me!" },
                lowHp = new[] { "The tide... turning...", "Fading beneath the WAVE..." }
            } },
            { "Ch5_3_Siyokoy", new Lines {
                intro = new[] { "You trespass in MY reef.", "The TRIDENT has tasted many sailors. You're next." },
                taunt = new[] { "Can't breathe underwater, can you?", "The TIDE is mine.", "SCALE by SCALE, I'll wear you down." },
                weakness = new[] { "My TRIDENT! It's bending!", "The REEF! It turns against me!", "FISH?! I am ROYALTY!" },
                lowHp = new[] { "Retreating to the deep...", "The ocean... calls me back..." }
            } },
            { "Ch5_4_Bakunawa", new Lines {
                intro = new[] { "The moon looks delicious tonight. So do you.", "I've swallowed SIX moons. What's one more healer?" },
                taunt = new[] { "Your words are weak. The ECLIPSE grows.", "Long ago, they banged pots and GONGS. All you have is that little book.", "The SERPENT never stops." },
                weakness = new[] { "GONG! No! Not again!", "MOON! Give it back!", "The ECLIPSE... fading!" },
                lowHp = new[] { "The moons... I must... release them...", "DRAGON defeated... impossible..." },
                phase = new[] { "The moon is MINE! TOTAL ECLIPSE!" }
            } }
        };
    }
}
