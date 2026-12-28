namespace MoreTerra.Structures
{
    using System;
    using System.ComponentModel;
    using System.Drawing;

    public struct WorldHeader
    {
        private Point maxTiles;

        public int[] sectionPointers;

        [Category("General"), DisplayName("Seed")]
        public string Seed { get; internal set; }
        internal Guid WorldGuid { get; set; }

        [Browsable(false)]
        public int? GameMode { get; internal set; }

        [Category("General"), DisplayName("Difficulty")]
        public string DifficultyName => GameMode switch
        {
            0 => "Classic",
            1 => "Expert",
            2 => "Master",
            3 => "Journey",
            _ => "Unknown"
        };

        // Only mapped save versions, not intervening development builds or exact patches.
        // TEdit.Terraria/Data/versions.json at 6bb94b44d6073ea717e940ee5ac718daa57296e6.
        [Category("General"), DisplayName("Terraria series")]
        public string TerrariaSeries => ReleaseNumber switch
        {
            146 or 147 or 149 or 151 or >= 153 and <= 156 => "1.3.0",
            168 or 169 => "1.3.1",
            172 or 173 => "1.3.2",
            >= 175 and <= 177 => "1.3.3",
            >= 184 and <= 188 => "1.3.4",
            >= 191 and <= 194 => "1.3.5",
            >= 225 and <= 228 or 230 => "1.4.0",
            >= 232 and <= 234 => "1.4.1",
            >= 235 and <= 238 => "1.4.2",
            >= 242 and <= 248 => "1.4.3",
            >= 269 and <= 279 => "1.4.4",
            >= 315 and <= 319 or 325 or 326 => "1.4.5",
            329 => "1.4.6",
            _ => null
        };

        [Category("General")]
        public DateTime? Created { get; internal set; }

        [Category("General"), DisplayName("Last played")]
        public DateTime? LastPlayed { get; internal set; }

        [Browsable(false)]
        public WorldProgress Progress { get; internal set; }

        [CategoryAttribute("General"), ReadOnlyAttribute(true)]
        public int ReleaseNumber { get; set; }

        [CategoryAttribute("General"), ReadOnlyAttribute(true)]
        public string Name { get; set; }

        [CategoryAttribute("General"), ReadOnlyAttribute(true)]
        public int Id { get; set; }

        [CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
        public Rect WorldCoords { get; set; }

        [CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
        public Point MaxTiles
        {
            get
            {
                return this.maxTiles;
            }
            set
            {
				// For some very odd reason the Y coord on the map is stored first.
				// Maps are always longer than tall so we flip it if it's the other way around.
				if (value.X < value.Y)
				{
					int t = value.X;
					value.X = value.Y;
					value.Y = t;
				}
                this.maxTiles = value;
            }
        }

        [CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
		public byte MoonType { get; set; }

		[CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
		public int[] TreeX { get; set; }

		[CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
		public int[] TreeStyle { get; set; }

		[CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
		public int[] CaveBackX { get; set; }

		[CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
		public int[] CaveBackStyle { get; set; }

		[CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
		public int IceBackStyle { get; set; }

		[CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
		public int JungleBackStyle { get; set; }

		[CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
		public int HellBackStyle { get; set; }

		[CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
        public Point SpawnPoint { get; set; }

        [CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
        public double SurfaceLevel { get; set; }

        [CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
        public double RockLayer { get; set; }

        [CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
        public double TemporaryTime { get; set; }

        [CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
        public bool IsDayTime { get; set; }

        [CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
        public int MoonPhase { get; set; }

        [CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
        public bool IsBloodMoon { get; set; }

        [CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
        public bool IsEclipse { get; set; }

        [CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
        public Point DungeonPoint { get; set; }

        [CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
		public bool Crimson { get; set; }

        [CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
        public bool IsBoss1Dead { get; set; }

        [CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
        public bool IsBoss2Dead { get; set; }

        [CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
        public bool IsBoss3Dead { get; set; }

        [CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
		public bool IsQueenBeeDead { get; set; }

		[CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
        public bool IsMechBoss1Dead { get; set; }

		[CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
		public bool IsMechBoss2Dead { get; set; }

		[CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
		public bool IsMechBoss3Dead { get; set; }

		[CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
		public bool IsMechBossAnyDead { get; set; }

		[CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
		public bool IsSlimeKingDead { get; set; }



		[CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
		public bool IsPlantBossDead { get; set; }

		[CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
		public bool IsGolemBossDead { get; set; }

		[CategoryAttribute("NPC Information"), ReadOnlyAttribute(true)]
		public Boolean IsGoblinSaved { get; set; }

		[CategoryAttribute("NPC Information"), ReadOnlyAttribute(true)]
		public Boolean IsWizardSaved { get; set; }

		[CategoryAttribute("NPC Information"), ReadOnlyAttribute(true)]
		public Boolean IsMechanicSaved { get; set; }

		[CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
		public Boolean IsClownDefeated { get; set; }

        [CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
		public Boolean IsFrostDefeated { get; set; }

		[CategoryAttribute("Boss Information"), ReadOnlyAttribute(true)]
		public Boolean IsPiratesDefeated { get; set; }

		[CategoryAttribute("Meteor Information"), ReadOnlyAttribute(true)]
        public bool IsShadowOrbSmashed { get; set; }

        [CategoryAttribute("Meteor Information"), ReadOnlyAttribute(true)]
        public bool IsMeteorSpawned { get; set; }

        [CategoryAttribute("Meteor Information"), ReadOnlyAttribute(true)]
        public byte ShadowOrbsSmashed { get; set; }

		[CategoryAttribute("Hard Mode Information"), ReadOnlyAttribute(true)]
		public Int32 AltarsDestroyed { get; set; }

		[CategoryAttribute("Hard Mode Information"), ReadOnlyAttribute(true)]
		public Boolean HardMode { get; set; }

		[CategoryAttribute("Invasion Information"), ReadOnlyAttribute(true)]
        public int InvasionDelay { get; set; }

        [CategoryAttribute("Invasion Information"), ReadOnlyAttribute(true)]
        public int InvasionSize { get; set; }

        [CategoryAttribute("Invasion Information"), ReadOnlyAttribute(true)]
        public int InvasionType { get; set; }

		[CategoryAttribute("Invasion Information"), ReadOnlyAttribute(true)]
		public double InvasionPointX { get; set; }

		[CategoryAttribute("Invasion Information"), ReadOnlyAttribute(true)]
		public double SlimeRainTime { get; set; }
		[CategoryAttribute("Invasion Information"), ReadOnlyAttribute(true)]
		public int SundialCooldown { get; set; }

		[CategoryAttribute("Invasion Information"), ReadOnlyAttribute(true)]
		public Boolean IsGoblinArmyDefeated { get; set; }

		[CategoryAttribute("Weather Information"), ReadOnlyAttribute(true)]
		public bool IsRaining { get; set; }

		[CategoryAttribute("Weather Information"), ReadOnlyAttribute(true)]
		public int RainTime { get; set; }

		[CategoryAttribute("Weather Information"), ReadOnlyAttribute(true)]
		public Single MaxRain { get; set; }

		[CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
		public int[] OreTiers { get; set; }

		[CategoryAttribute("World Information"), ReadOnlyAttribute(true)]
		public byte[] Styles { get; set; }

		[CategoryAttribute("Weather Information"), ReadOnlyAttribute(true)]
		public int CloudsActive { get; set; }

		[CategoryAttribute("Weather Information"), ReadOnlyAttribute(true)]
		public short NumClouds { get; set; }

		[CategoryAttribute("Weather Information"), ReadOnlyAttribute(true)]
		public Single WindSpeed { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String MerchantsName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String NursesName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String ArmsDealersName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String DryadsName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String GuidesName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String ClothiersName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String DemolitionistsName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String TinkerersName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String WizardsName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String MechanicsName { get; set; }

        [CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String TrufflesName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String SteamPunkersName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String DyeTradersName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String PartyGirlsName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String CyborgsName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String PaintersName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String WitchDoctorsName { get; set; }

		[CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
		public String PiratesName { get; set; }

        [CategoryAttribute("NPC Names"), ReadOnlyAttribute(true)]
        public String StylistName { get; set; }


	}
}
