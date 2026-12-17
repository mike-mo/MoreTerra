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
		BoulderChest = 89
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
