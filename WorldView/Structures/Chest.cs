using System;
using System.Collections.Generic;
using System.Drawing;

namespace MoreTerra.Structures
{
	public enum ChestType
	{
		Unknown = -1,
		Chest = 0,
		GoldChest,
		LockedGoldChest,
		ShadowChest,
		LockedShadowChest,
        Barrel = 5,
        TrashCan,
        EbonwoodChest,
        RichMahoganyChest,
        PearlwoodChest,
        IvyChest = 10,
        IceChest,
        LivingWoodChest,
        SkywareChest,
        ShadewoodChest,
        WebCoveredChest = 15,
        LihzahrdChest,
        WaterChest,
        JungleChest,
        CorruptionChest,
        CrimsonChest = 20,
        HallowedChest,
        FrozenChest,
        LockedJungleChest,
        LockedCorruptionChest,
        LockedCrimsonChest = 25,
        LockedHallowedChest,
        LockedFrozenChest = 27,

		// Tile 21, styles 28-51
		DynastyChest = 28,
		HoneyChest = 29,
		SteampunkChest = 30,
		PalmWoodChest = 31,
		MushroomChest = 32,
		BorealWoodChest = 33,
		SlimeChest = 34,
		GreenDungeonChest = 35,
		LockedGreenDungeonChest = 36,
		PinkDungeonChest = 37,
		LockedPinkDungeonChest = 38,
		BlueDungeonChest = 39,
		LockedBlueDungeonChest = 40,
		BoneChest = 41,
		CactusChest = 42,
		FleshChest = 43,
		ObsidianChest = 44,
		PumpkinChest = 45,
		SpookyChest = 46,
		GlassChest = 47,
		MartianChest = 48,
		MeteoriteChest = 49,
		GraniteChest = 50,
		MarbleChest = 51,

		// Tile 467 (second chest sheet): 52 + style
		CrystalChest = 52,
		GoldenChest = 53,
		SpiderChest = 54,
		LesionChest = 55,
		DeadMansChest = 56,
		SolarChest = 57,
		VortexChest = 58,
		NebulaChest = 59,
		StardustChest = 60,
		GolfChest = 61,
		SandstoneChest = 62,
		BambooChest = 63,
		DesertChest = 64,
		LockedDesertChest = 65,
		ReefChest = 66,
		BalloonChest = 67,
		AshWoodChest = 68,
		AetheriumChest = 69,
		FallenStarChest = 70,
		FeywoodChest = 71,
		FancyHallowedChest = 72,
		GothicChest = 73,
		DemoniteChest = 74,
		CrimtaneChest = 75,
		SnowChest = 76,
		FlinxFurChest = 77,
		PineChest = 78,
		EasterChest = 79,
		StoneChest = 80,
		JellyfishChest = 81,
		HarpyChest = 82,
		CloudChest = 83,
		DuskwareChest = 84,
		LibrarianChest = 85,
		SpikeChest = 86,
		OfficeChest = 87,
		ForbiddenChest = 88,
		BoulderChest = 89,

		// Tile 88, in frame style order.
		Dresser = 90,
		EbonwoodDresser = 91,
		RichMahoganyDresser = 92,
		PearlwoodDresser = 93,
		ShadewoodDresser = 94,
		BlueDungeonDresser = 95,
		GreenDungeonDresser = 96,
		PinkDungeonDresser = 97,
		GoldenDresser = 98,
		ObsidianDresser = 99,
		BoneDresser = 100,
		CactusDresser = 101,
		SpookyDresser = 102,
		SkywareDresser = 103,
		HoneyDresser = 104,
		LihzahrdDresser = 105,
		PalmWoodDresser = 106,
		MushroomDresser = 107,
		BorealWoodDresser = 108,
		SlimeDresser = 109,
		PumpkinDresser = 110,
		SteampunkDresser = 111,
		GlassDresser = 112,
		FleshDresser = 113,
		MartianDresser = 114,
		MeteoriteDresser = 115,
		GraniteDresser = 116,
		MarbleDresser = 117,
		CrystalDresser = 118,
		DynastyDresser = 119,
		FrozenDresser = 120,
		LivingWoodDresser = 121,
		SpiderDresser = 122,
		LesionDresser = 123,
		SolarDresser = 124,
		VortexDresser = 125,
		NebulaDresser = 126,
		StardustDresser = 127,
		SandstoneDresser = 128,
		BambooDresser = 129,
		ReefDresser = 130,
		BalloonDresser = 131,
		AshWoodDresser = 132,
		AetheriumDresser = 133,
		FallenStarDresser = 134,
		FeywoodDresser = 135,
		HallowedDresser = 136,
		GothicDresser = 137,
		DemoniteDresser = 138,
		CrimtaneDresser = 139,
		SnowDresser = 140,
		FlinxFurDresser = 141,
		PineDresser = 142,
		EasterDresser = 143,
		StoneDresser = 144,
		JellyfishDresser = 145,
		HarpyDresser = 146,
		CloudDresser = 147,
		DuskwareDresser = 148,
		LibrarianDresser = 149,
		SpikeDresser = 150,
		OfficeDresser = 151,
		ForbiddenDresser = 152,
		AquariumDresser = 153,
		BoulderDresser = 154,
		UnknownDresser = 155
	}


    public class Chest
    {
		private Boolean activeChest;
        private int chestId;
        private Point coordinates;
        private List<Item> items;
		private ChestType chestType;


		#region Constructors
        public Chest(int chestId, Point coordinates)
        {
			this.activeChest = true;
            this.chestId = chestId;
            this.coordinates = coordinates;
            this.items = new List<Item>();
			this.chestType = ChestType.Unknown;
        }

		public Chest()
		{
			this.chestId = 0;
			this.items = new List<Item>();
			this.chestType = ChestType.Unknown;
		}
		#endregion

        public void AddItem(Item item)
        {
            this.items.Add(item);
        }

		#region GetSet Functions
        public string Name { get; set; }

		internal bool IsDresser => Type is >= ChestType.Dresser and <= ChestType.UnknownDresser;

		// The original chest marker range is followed by NPCs, not dressers.
		internal MarkerType Marker => IsDresser ? MarkerType.Dresser + (Type - ChestType.Dresser)
			: Type == ChestType.Unknown ? MarkerType.Unknown : MarkerType.Chest + (int)Type;

        public Point Coordinates
        {
            get
            {
                return this.coordinates;
            }
			set
			{
				this.coordinates = value;
			}
        }

        public List<Item> Items
        {
            get
            {
                return this.items;
            }
			set
			{
				this.items = value;
			}
        }

        public int ChestId
        {
            get
            {
                return this.chestId;
            }
			set
			{
				this.chestId = value;
			}
        }

		public Boolean Active
		{
			get
			{
				return this.activeChest;
			}
			set
			{
				this.activeChest = value;
			}
		}

		public ChestType Type
		{
			get
			{
				return this.chestType;
			}
			set
			{
				this.chestType = value;
			}
		}
		#endregion
    }
}
