using System;
using System.Collections.Generic;
using System.IO;

namespace MoreTerra.Structures;

// PC header layout: TEdit.Terraria/World.FileV2.cs, LoadHeaderFlags and LoadBanners
// at 6bb94b44d6073ea717e940ee5ac718daa57296e6. Missing flags are not negative answers.
public sealed class WorldProgress
{
    private readonly Dictionary<string, bool> modifiers = new();
    private readonly Dictionary<string, bool> bosses = new();
    private readonly Dictionary<string, bool> rescued = new();
    private readonly Dictionary<string, bool> pets = new();
    private readonly Dictionary<string, bool> slimes = new();

    public IReadOnlyDictionary<string, bool> Modifiers => modifiers;
    public IReadOnlyDictionary<string, bool> Bosses => bosses;
    public IReadOnlyDictionary<string, bool> Rescued => rescued;
    public IReadOnlyDictionary<string, bool> Pets => pets;
    public IReadOnlyDictionary<string, bool> TownSlimes => slimes;
    public IReadOnlyList<int> BasicOres { get; private set; }
    public bool Incomplete { get; private set; }

    internal WorldProgress(BinaryReader reader, int version)
    {
        if (version >= 222) modifiers.Add("Drunk world", reader.ReadBoolean());
        if (version >= 227) modifiers.Add("For the worthy", reader.ReadBoolean());
        if (version >= 238) modifiers.Add("Celebrationmk10", reader.ReadBoolean());
        if (version >= 239) modifiers.Add("The Constant", reader.ReadBoolean());
        if (version >= 241) modifiers.Add("Not the bees", reader.ReadBoolean());
        if (version >= 249) modifiers.Add("Don't dig up", reader.ReadBoolean());
        if (version >= 266) modifiers.Add("No traps", reader.ReadBoolean());
        if (version >= 267) modifiers.Add("Get fixed boi", reader.ReadBoolean());
        if (version >= 302) modifiers.Add("Skyblock", reader.ReadBoolean());
    }

    internal void ReadFlags(BinaryReader reader, WorldHeader header, long tileStart)
    {
        bosses.Add("King Slime", header.IsSlimeKingDead);
        bosses.Add("Eye of Cthulhu", header.IsBoss1Dead);
        bosses.Add("Eater of Worlds / Brain of Cthulhu", header.IsBoss2Dead);
        bosses.Add("Queen Bee", header.IsQueenBeeDead);
        bosses.Add("Skeletron", header.IsBoss3Dead);
        bosses.Add("The Destroyer", header.IsMechBoss1Dead);
        bosses.Add("The Twins", header.IsMechBoss2Dead);
        bosses.Add("Skeletron Prime", header.IsMechBoss3Dead);
        bosses.Add("Plantera", header.IsPlantBossDead);
        bosses.Add("Golem", header.IsGolemBossDead);
        rescued.Add("Goblin Tinkerer", header.IsGoblinSaved);
        rescued.Add("Wizard", header.IsWizardSaved);
        rescued.Add("Mechanic", header.IsMechanicSaved);

        try
        {
            ReadExtension(reader, header.ReleaseNumber, Math.Min(tileStart, reader.BaseStream.Length));
        }
        catch (InvalidDataException)
        {
            // Keep the confirmed fields and the independently addressed tiles and chests.
            Incomplete = true;
        }
        catch (FormatException)
        {
            // Invalid 7-bit encoded angler name length.
            Incomplete = true;
        }
    }

    private void ReadExtension(BinaryReader reader, int version, long end)
    {
        Stream stream = reader.BaseStream;
        void Require(long bytes)
        {
            if (bytes < 0 || bytes > end - stream.Position)
                throw new InvalidDataException("Progress data exceeds the world header.");
        }

        void Skip(long bytes)
        {
            Require(bytes);
            stream.Position += bytes;
        }

        bool Flag()
        {
            Require(1);
            return reader.ReadByte() switch
            {
                0 => false,
                1 => true,
                _ => throw new InvalidDataException("Invalid world flag.")
            };
        }

        int Count(bool shortCount = false)
        {
            Require(shortCount ? sizeof(short) : sizeof(int));
            int count = shortCount ? reader.ReadInt16() : reader.ReadInt32();
            Require(count);
            return count;
        }

        // Skip the UTF-8 bytes, not the character count. No allocation per player or banner.
        for (int names = Count(); names > 0; names--)
        {
            Require(5); // Maximum length prefix, followed by at least five bytes of quest data.
            Skip(reader.Read7BitEncodedInt());
        }
        rescued.Add("Angler", Flag());
        Skip(sizeof(int)); // Quest
        rescued.Add("Stylist", Flag());
        if (version >= 140) rescued.Add("Tax Collector", Flag());
        if (version >= 201) rescued.Add("Golfer", Flag());
        Skip(2 * sizeof(int)); // Invasion size and cultist delay
        Skip((long)Count(shortCount: true) * sizeof(int)); // Kill counts
        if (version >= 289) Skip((long)Count(shortCount: true) * sizeof(ushort)); // Claimable banners
        if (version >= 140) Skip(1); // Fast forward
        bosses.Add("Duke Fishron", Flag());
        if (version >= 140)
        {
            Skip(1); // Martians
            bosses.Add("Lunatic Cultist", Flag());
            bosses.Add("Moon Lord", Flag());
        }
        bosses.Add("Pumpking", Flag());
        bosses.Add("Mourning Wood", Flag());
        bosses.Add("Ice Queen", Flag());
        bosses.Add("Santa-NK1", Flag());
        bosses.Add("Everscream", Flag());
        if (version < 140) return;
        bosses.Add("Solar Pillar", Flag());
        bosses.Add("Vortex Pillar", Flag());
        bosses.Add("Nebula Pillar", Flag());
        bosses.Add("Stardust Pillar", Flag());
        Skip(5); // Active pillars and lunar event

        if (version >= 170)
        {
            Skip(2 + sizeof(int)); // Party flags and cooldown
            Skip((long)Count() * sizeof(int)); // Party NPCs
        }
        if (version >= 174) Skip(1 + sizeof(int) + 2 * sizeof(float)); // Sandstorm
        if (version >= 178)
        {
            rescued.Add("Tavernkeep", Flag());
            Skip(3); // Old One's Army tiers
        }
        if (version >= 195) Skip(4); // Mushroom and tree backgrounds
        if (version >= 215) Skip(1); // Underworld background
        if (version >= 204) Skip(1); // Combat book
        if (version >= 207) Skip(sizeof(int) + 3); // Lantern night
        if (version >= 211) Skip((long)Count() * sizeof(int)); // Tree tops
        if (version >= 212) Skip(2); // Seasonal events
        if (version >= 216)
        {
            Require(4 * sizeof(int));
            BasicOres = new[] { reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32() };
        }
        if (version >= 217)
        {
            pets.Add("Cat", Flag());
            pets.Add("Dog", Flag());
            pets.Add("Bunny", Flag());
        }
        if (version >= 223)
        {
            bosses.Add("Empress of Light", Flag());
            bosses.Add("Queen Slime", Flag());
        }
        if (version >= 240) bosses.Add("Deerclops", Flag());
        if (version >= 250) slimes.Add("Nerdy", Flag());
        if (version >= 251) Skip(8); // Town NPC spawn unlocks, not rescues
        if (version >= 259) Skip(1); // Combat book volume two
        if (version >= 260) Skip(1); // Peddler's satchel
        if (version >= 261)
        {
            slimes.Add("Cool", Flag());
            slimes.Add("Elder", Flag());
            slimes.Add("Clumsy", Flag());
            slimes.Add("Diva", Flag());
            slimes.Add("Surly", Flag());
            slimes.Add("Mystic", Flag());
            slimes.Add("Squire", Flag());
        }

        if (version >= 264) Skip(2); // Moondial
        if (version >= 287) Skip(2); // Permanent seasonal events
        if (version >= 288) modifiers.Add("Vampire", Flag());
        if (version >= 296) modifiers.Add("Infected", Flag());
        if (version >= 291) Skip(2 * sizeof(int)); // Meteor shower and coin rain
        if (version >= 297)
        {
            modifiers.Add("Team-based spawns", Flag());
            Require(1);
            Skip(reader.ReadByte() * 2 * sizeof(short));
        }
        if (version >= 304) modifiers.Add("Dual dungeons", Flag());
        if (version >= 323)
        {
            modifiers.Add("More lightning", Flag());
            modifiers.Add("No lightning", Flag());
        }
        if (version >= 328) modifiers.Add("No spiders", Flag());
    }
}
