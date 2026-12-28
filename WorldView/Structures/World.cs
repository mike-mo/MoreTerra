using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Drawing;
using System.ComponentModel;
using System.Timers;

namespace MoreTerra.Structures
{
	public class World
	{
		// All the parts of a Terraria world.
		private WorldHeader header;
		private List<Chest> chests;
		private List<Sign> signs;
		private List<NPC> npcs;
		private Footer footer;

		// Various file reading items.
		private BinaryReader reader;
		private FileStream stream;

		// Quick lookup for the world sizes.
		private int MaxX, MaxY;

		private long progressPosition;
		private BackgroundWorker bw;

		// Lookup table for important tiles.
		private Boolean[] tileImportant;

		private Single readWorldPerc = 50;

		int[] sectionPointers;

		// List generated from reading in chest tiles.
		private Dictionary<Point, ChestType> chestTypeList;

		// Marker tiles hidden under liquid: position -> tile type the marker comes from.
		private Dictionary<Point, Int32> submergedMarkers = new Dictionary<Point, Int32>();

		// These two-wide piles share their resolved tile IDs with loose gems and larger caches.
		internal HashSet<Point> SmallPileAnchors { get; } = new();

		#region ReadFunctions

		private Timer StartProgress(BackgroundWorker worker, int percentage)
		{
			bw = worker;
			progressPosition = 0;
			readWorldPerc = percentage;
			if (worker == null) return null;

			var timer = new Timer(333);
			timer.Elapsed += (_, _) => ReportProgress();
			timer.Start();
			return timer;
		}

		private void ReportProgress(string message = null)
		{
			bw?.ReportProgress((Int32)(((Single)progressPosition / stream.Length) * readWorldPerc), message);
		}

		// Terraria 1.3.0 is the first version with the "relogic" file metadata and section table.
		public const Int32 MinimumVersion = 135;

		private void ReadHeader()
		{
			ReportProgress("Reading Header");

			Int32 version = reader.ReadInt32();
			if (version < MinimumVersion)
				throw new Exception(String.Format("This world was saved by an old version of Terraria (file version {0}). " +
					"MoreTerra needs a world from Terraria 1.3 or newer.", version));

			// 7 bytes of "relogic" followed by the file type, where 2 is a world.
			UInt64 fileFormat = reader.ReadUInt64();
			if ((fileFormat & 0x00FFFFFFFFFFFFFFUL) != 0x6369676F6C6572UL || (fileFormat >> 56) != 2)
				throw new Exception("This is not a Terraria world file.");

			reader.ReadUInt32(); // Revision
			reader.ReadUInt64(); // Favorite

			Int16 sectionCount = reader.ReadInt16();
			sectionPointers = new Int32[sectionCount];
			for (Int32 j = 0; j < sectionCount; j++)
				sectionPointers[j] = reader.ReadInt32();

			if (sectionCount < 5)
				throw new Exception("The world file's section table is incomplete.");

			Int16 tileTypeCount = reader.ReadInt16();
			tileImportant = new Boolean[tileTypeCount];
			Byte flags = 0;
			Byte mask = 0x80;
			for (Int32 k = 0; k < tileTypeCount; k++)
			{
				if (mask == 0x80)
				{
					flags = reader.ReadByte();
					mask = 0x01;
				}
				else
				{
					mask <<= 1;
				}

				if ((flags & mask) == mask)
					tileImportant[k] = true;
			}

			Int32 x, y, w, h;
			Int32 i;

			header = new WorldHeader();
			header.sectionPointers = sectionPointers;
			header.ReleaseNumber = version;

			stream.Seek(sectionPointers[0], SeekOrigin.Begin);

			header.Name = reader.ReadString();

			if (version >= 179)
			{
				// Seed, then the world generator version.
				header.Seed = version == 179
					? reader.ReadInt32().ToString(CultureInfo.InvariantCulture)
					: reader.ReadString();
				reader.ReadUInt64();
			}

			if (version >= 181)
			{
				var guid = reader.ReadBytes(16);
				if (guid.Length != 16) throw new EndOfStreamException();
				header.WorldGuid = new Guid(guid);
			}

			header.Id = reader.ReadInt32();

			x = reader.ReadInt32();
			w = reader.ReadInt32();
			y = reader.ReadInt32();
			h = reader.ReadInt32();
			header.WorldCoords = new Rect(x, w, y, h);

			MaxY = reader.ReadInt32();
			MaxX = reader.ReadInt32();
			header.MaxTiles = new Point(MaxX, MaxY);

			header.GameMode = version switch
			{
				>= 209 => reader.ReadInt32(),
				208 => reader.ReadBoolean() ? 2 : 0, // Master
				_ => reader.ReadBoolean() ? 1 : 0 // Expert
			};
			header.Progress = new WorldProgress(reader, version);

			if (version >= 141)
				header.Created = ReadWorldDate();
			if (version >= 284)
				header.LastPlayed = ReadWorldDate();

			header.TreeX = new Int32[3];
			header.TreeStyle = new Int32[4];
			header.CaveBackX = new Int32[3];
			header.CaveBackStyle = new Int32[4];
			header.MoonType = reader.ReadByte();

			for (i = 0; i < 3; i++)
				header.TreeX[i] = reader.ReadInt32();
			for (i = 0; i < 4; i++)
				header.TreeStyle[i] = reader.ReadInt32();
			for (i = 0; i < 3; i++)
				header.CaveBackX[i] = reader.ReadInt32();
			for (i = 0; i < 4; i++)
				header.CaveBackStyle[i] = reader.ReadInt32();

			header.IceBackStyle = reader.ReadInt32();
			header.JungleBackStyle = reader.ReadInt32();
			header.HellBackStyle = reader.ReadInt32();

			header.SpawnPoint = new Point(reader.ReadInt32(), reader.ReadInt32());
			header.SurfaceLevel = reader.ReadDouble();
			header.RockLayer = reader.ReadDouble();
			header.TemporaryTime = reader.ReadDouble();
			header.IsDayTime = reader.ReadBoolean();
			header.MoonPhase = reader.ReadInt32();
			header.IsBloodMoon = reader.ReadBoolean();
			header.IsEclipse = reader.ReadBoolean();

			header.DungeonPoint = new Point(reader.ReadInt32(), reader.ReadInt32());
			header.Crimson = reader.ReadBoolean();
			header.IsBoss1Dead = reader.ReadBoolean();
			header.IsBoss2Dead = reader.ReadBoolean();
			header.IsBoss3Dead = reader.ReadBoolean();

			header.IsQueenBeeDead = reader.ReadBoolean();
			header.IsMechBoss1Dead = reader.ReadBoolean();
			header.IsMechBoss2Dead = reader.ReadBoolean();
			header.IsMechBoss3Dead = reader.ReadBoolean();
			header.IsMechBossAnyDead = reader.ReadBoolean();
			header.IsPlantBossDead = reader.ReadBoolean();
			header.IsGolemBossDead = reader.ReadBoolean();

			if (version >= 118)
				header.IsSlimeKingDead = reader.ReadBoolean();

			header.IsGoblinSaved = reader.ReadBoolean();
			header.IsWizardSaved = reader.ReadBoolean();
			header.IsMechanicSaved = reader.ReadBoolean();
			header.IsGoblinArmyDefeated = reader.ReadBoolean();
			header.IsClownDefeated = reader.ReadBoolean();
			header.IsFrostDefeated = reader.ReadBoolean();
			header.IsPiratesDefeated = reader.ReadBoolean();
			header.IsShadowOrbSmashed = reader.ReadBoolean();
			header.IsMeteorSpawned = reader.ReadBoolean();
			header.ShadowOrbsSmashed = reader.ReadByte();

			header.AltarsDestroyed = reader.ReadInt32();
			header.HardMode = reader.ReadBoolean();
			if (version >= 257)
				reader.ReadBoolean(); // Party of doom

			header.InvasionDelay = reader.ReadInt32();
			header.InvasionSize = reader.ReadInt32();
			header.InvasionType = reader.ReadInt32();
			header.InvasionPointX = reader.ReadDouble();

			if (version >= 118)
				header.SlimeRainTime = reader.ReadDouble();
			if (version >= 113)
				header.SundialCooldown = (Int32)reader.ReadByte();

			header.OreTiers = new Int32[3];
			header.Styles = new Byte[8];

			header.IsRaining = reader.ReadBoolean();
			header.RainTime = reader.ReadInt32();
			header.MaxRain = reader.ReadSingle();

			for (i = 0; i < 3; i++)
				header.OreTiers[i] = reader.ReadInt32();
			for (i = 0; i < 8; i++)
				header.Styles[i] = reader.ReadByte();

			header.CloudsActive = reader.ReadInt32();
			header.NumClouds = reader.ReadInt16();
			header.WindSpeed = reader.ReadSingle();

			if (MaxX <= 0 || MaxY <= 0 || header.SpawnPoint.X < 0 || header.SpawnPoint.X >= MaxX
				|| header.SurfaceLevel <= 0 || header.SurfaceLevel >= MaxY)
				throw new Exception(String.Format("Could not read the header of this world (file version {0}).", version));

			header.Progress.ReadFlags(reader, header, sectionPointers[1]);
			progressPosition = stream.Position;
		}

		private DateTime? ReadWorldDate()
		{
			long value = reader.ReadInt64();
			if (value == 0) return null;
			try
			{
				return DateTime.FromBinary(value);
			}
			catch (ArgumentException)
			{
				// An invalid optional timestamp must not prevent rendering.
				return null;
			}
		}

		private void ReadChests()
		{
			Int16 itemCount;
			Chest theChest = null;
			Item theItem;
			Int32 i, j;
			Int32 maxChests;
			Int32 maxItems = 40;
			Int32 chestItems;
			Int32 version = header.ReleaseNumber;
			chests = new List<Chest>();

			ReportProgress("Reading Chests");

			stream.Seek(sectionPointers[2], SeekOrigin.Begin);

			maxChests = reader.ReadInt16();

			// Starting with file version 294 each chest stores its own size.
			if (version < 294)
				maxItems = reader.ReadInt16();

			for (i = 0; i < maxChests; i++)
			{
				theChest = new Chest();
				theChest.ChestId = i;
				theChest.Active = true;

				theChest.Coordinates = new Point(reader.ReadInt32(), reader.ReadInt32());
				theChest.Name = reader.ReadString();

				if (chestTypeList.TryGetValue(theChest.Coordinates, out var type))
					theChest.Type = type;

				chestItems = (version >= 294) ? reader.ReadInt32() : maxItems;

				for (j = 0; j < chestItems; j++)
				{
					itemCount = reader.ReadInt16();

					if (itemCount > 0)
					{
						theItem = new Item();
						theItem.Id = j;
						theItem.Count = itemCount;
						theItem.Name = Global.Instance.Info.GetItemName(reader.ReadInt32());
						theItem.Prefix = reader.ReadByte();

						theChest.Items.Add(theItem);
					}
				}
				chests.Add(theChest);

				progressPosition = stream.Position;
			}
		}

		private void ReadSigns()
		{
			Sign theSign;
			signs = new List<Sign>(1000);

			ReportProgress("Reading Signs");

			stream.Seek(sectionPointers[3], SeekOrigin.Begin);

			Int32 maxSigns = reader.ReadInt16();

			for (Int32 i = 0; i < maxSigns; i++)
			{
				theSign = new Sign();
				theSign.Id = i;
				theSign.Active = true;

				theSign.Text = reader.ReadString();
				theSign.Position = new Point(reader.ReadInt32(), reader.ReadInt32());

				signs.Add(theSign);

				progressPosition = stream.Position;
			}
		}

		private void ReadNPCs()
		{
			Boolean nextNPC;
			NPC theNPC;
			Int32 i;
			Int32 version = header.ReleaseNumber;

			npcs = new List<NPC>(20);
			i = 0;

			ReportProgress("Reading NPCs");

			stream.Seek(sectionPointers[4], SeekOrigin.Begin);

			// Town NPCs that have been through shimmer.
			if (version >= 268)
			{
				for (Int32 count = reader.ReadInt32(); count > 0; count--)
					reader.ReadInt32();
			}

			nextNPC = reader.ReadBoolean();
			while (nextNPC == true)
			{
				theNPC = new NPC();
				theNPC.Id = i;
				theNPC.Active = nextNPC;

				if (version >= 190)
					theNPC.Type = NPCTypeFromId(reader.ReadInt32());
				else
					theNPC.Type = NPCTypeFromName(reader.ReadString());

				theNPC.Name = reader.ReadString();
				theNPC.Position = new PointSingle(reader.ReadSingle(), reader.ReadSingle());
				theNPC.Homeless = reader.ReadBoolean();
				theNPC.HomeTile = new Point(reader.ReadInt32(), reader.ReadInt32());

				if (version >= 213 && (reader.ReadByte() & 1) == 1)
					reader.ReadInt32(); // Town NPC variation

				if (version >= 315)
					reader.ReadBoolean(); // Homeless despawn

				npcs.Add(theNPC);
				i++;

				nextNPC = reader.ReadBoolean();

				progressPosition = stream.Position;
			}
		}

		private static NPCType NPCTypeFromId(Int32 id)
		{
			// NPCs added after 1.3 (Zoologist, Golfer, town pets...) don't have markers.
			if (id != (Int32)NPCType.None && Enum.IsDefined(typeof(NPCType), id))
				return (NPCType)id;

			return NPCType.Unknown;
		}

		private static NPCType NPCTypeFromName(String name)
		{
			NPCType npcType;
			String key = name.Replace(" ", "").Replace("Travelling", "Traveling");

			if (Enum.TryParse(key, true, out npcType) && Enum.IsDefined(typeof(NPCType), npcType))
				return npcType;

			return NPCType.Unknown;
		}

		private void ReadFooter()
		{
			footer = new Footer();

			ReportProgress("Reading Footer");

			// The last entry in the section table points at the footer.
			Int32 footerPos = 0;
			foreach (Int32 pos in sectionPointers)
			{
				if (pos > footerPos)
					footerPos = pos;
			}

			if (footerPos <= sectionPointers[0] || footerPos >= stream.Length)
				return;

			try
			{
				stream.Seek(footerPos, SeekOrigin.Begin);
				footer.Active = reader.ReadBoolean();
				footer.Name = reader.ReadString();
				footer.Id = reader.ReadInt32();
			}
			catch (EndOfStreamException)
			{
				footer = new Footer();
			}

			if (footer.Name != header.Name || footer.Id != header.Id)
				footer.Active = false;

			progressPosition = stream.Position;
		}

		private Int32 BackgroundTypeForRow(Int32 row)
		{
			if (row < header.SurfaceLevel)
				return TileProperties.BackgroundOffset;
			else if (row == header.SurfaceLevel)
				return TileProperties.BackgroundOffset + 1; // Dirt Transition
			else if (row < (header.RockLayer + 38))
				return TileProperties.BackgroundOffset + 2; // Dirt
			else if (row == (header.RockLayer + 38))
				return TileProperties.BackgroundOffset + 4; // Rock Transition
			else if (row < (header.MaxTiles.Y - 202))
				return TileProperties.BackgroundOffset + 3; // Rock
			else if (row == (header.MaxTiles.Y - 202))
				return TileProperties.BackgroundOffset + 6; // Underworld Transition
			else
				return TileProperties.BackgroundOffset + 5; // Underworld
		}

		// Turns a framed tile into the pseudo tile MoreTerra uses for its marker, if it has one,
		// and records chest styles.
		private Int32 ResolveFramedTile(Int32 tileType, Int16 typeX, Int16 typeY, Int32 col, Int32 row)
		{
			if (tileType == TileProperties.ExposedGems)
			{
				if (typeX == 0)
					tileType = TileProperties.Amethyst;
				else if (typeX == 18)
					tileType = TileProperties.Topaz;
				else if (typeX == 36)
					tileType = TileProperties.Sapphire;
				else if (typeX == 54)
					tileType = TileProperties.Emerald;
				else if (typeX == 72)
					tileType = TileProperties.Ruby;
				else if (typeX == 90)
					tileType = TileProperties.Diamond;
				// If it's 108 we keep it as ExposedGems so it get the Amber marker.
			}
			else if (tileType == TileProperties.SmallDetritus)
			{
				if ((typeX % 36 == 0) && (typeY == 18))
				{
					Int32 type = typeX / 36;

					if (type == 16)
						tileType = TileProperties.CopperCache;
					else if (type == 17)
						tileType = TileProperties.SilverCache;
					else if (type == 18)
						tileType = TileProperties.GoldCache;
					else if (type == 19)
						tileType = TileProperties.Amethyst;
					else if (type == 20)
						tileType = TileProperties.Topaz;
					else if (type == 21)
						tileType = TileProperties.Sapphire;
					else if (type == 22)
						tileType = TileProperties.Emerald;
					else if (type == 23)
						tileType = TileProperties.Ruby;
					else if (type == 24)
						tileType = TileProperties.Diamond;
					if (tileType != TileProperties.SmallDetritus)
						SmallPileAnchors.Add(new Point(col, row));
				}
			}
			else if (tileType == TileProperties.LargeDetritus)
			{
				if ((typeX % 54 == 0) && (typeY == 0))
				{
					Int32 type = typeX / 54;

					if (type == 16 || type == 17)
						tileType = TileProperties.CopperCache;
					else if (type == 18 || type == 19)
						tileType = TileProperties.SilverCache;
					else if (type == 20 || type == 21)
						tileType = TileProperties.GoldCache;
				}
			}
			else if (tileType == TileProperties.LargeDetritus2)
			{
				if ((typeX % 54 == 0) && (typeY == 0))
				{
					if (typeX / 54 == 17)
						tileType = TileProperties.EnchantedSword;
				}
			}
			else if (tileType == TileProperties.Dresser)
			{
				if (typeX >= 0 && typeX % 54 == 0 && typeY == 0)
				{
					int style = typeX / 54;
					chestTypeList[new Point(col, row)] = style <= ChestType.BoulderDresser - ChestType.Dresser
						? ChestType.Dresser + style : ChestType.UnknownDresser;
				}
			}
			else if (tileType == TileProperties.Chest || tileType == TileProperties.Chest2)
			{
				if ((typeX % 36 == 0) && (typeY == 0))
				{
					Int32 style = typeX / 36;
					ChestType chestType = ChestType.Chest;

					// Styles MoreTerra doesn't know yet use the plain chest marker.
					if (tileType == TileProperties.Chest && style <= (Int32)ChestType.MarbleChest)
						chestType = (ChestType)style;
					else if (tileType == TileProperties.Chest2 && style <= ChestType.BoulderChest - ChestType.CrystalChest)
						chestType = ChestType.CrystalChest + style;

					chestTypeList[new Point(col, row)] = chestType;
				}
			}

			return tileType;
		}

		public int[,] ReadAndProcessWorld(String worldPath, BackgroundWorker worker)
		{
			using var input = new FileStream(worldPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			using var binary = new BinaryReader(input);
			stream = input;
			reader = binary;
			using var timer = StartProgress(worker, 45);
			try
			{
				ReadHeader();

				MaxX = header.MaxTiles.X;
				MaxY = header.MaxTiles.Y;

				var retTiles = new Int32[MaxX, MaxY];

				if (bw != null)
					bw.ReportProgress(0, "Reading and Processing Tiles");

				ReadAndProcessTiles(retTiles);

				ReadChests();
				ReadSigns();
				ReadNPCs();
				ReadFooter();
				return retTiles;
			}
			finally
			{
				bw = null;
			}
		}

		private void ReadAndProcessTiles(Int32[,] retTiles)
		{
			Int32 version = header.ReleaseNumber;
			Int32 wallCount = Global.Instance.Info.Walls.Count;
			Int32 run = 0;
			Int32 runType = 0;
			Boolean runIsBackground = false;
			Int32 runSubmergedMarker = -1;

			chestTypeList = new Dictionary<Point, ChestType>();
			submergedMarkers = new Dictionary<Point, Int32>();
			SmallPileAnchors.Clear();
			stream.Seek(sectionPointers[1], SeekOrigin.Begin);

			for (Int32 ncolumn = 0; ncolumn < MaxX; ncolumn++)
			{
				for (Int32 nrow = 0; nrow < MaxY; nrow++)
				{
					if (run > 0)
					{
						retTiles[ncolumn, nrow] = runIsBackground ? BackgroundTypeForRow(nrow) : runType;
						if (runSubmergedMarker >= 0)
							submergedMarkers[new Point(ncolumn, nrow)] = runSubmergedMarker;
						run--;
						continue;
					}

					Int32 ntileType = BackgroundTypeForRow(nrow);
					Boolean isBackground = true;
					Int32 submergedMarker = -1;
					Byte header2 = 0, header3 = 0;

					Byte header1 = reader.ReadByte();
					if ((header1 & 1) == 1)
					{
						header2 = reader.ReadByte();
						if ((header2 & 1) == 1)
						{
							header3 = reader.ReadByte();

							// 1.4.4 added a fourth header byte (invisible/fullbright paint coatings).
							if (version >= 269 && (header3 & 1) == 1)
								reader.ReadByte();
						}
					}

					if ((header1 & 2) == 2)
					{
						Int32 tileType;
						if ((header1 & 32) == 32)
							tileType = reader.ReadUInt16();
						else
							tileType = reader.ReadByte();

						Boolean framed = (tileType >= tileImportant.Length) || tileImportant[tileType];
						if (framed)
						{
							Int16 typeX = reader.ReadInt16();
							Int16 typeY = reader.ReadInt16();
							if (retTiles != null || tileType is TileProperties.Chest or TileProperties.Chest2 or TileProperties.Dresser)
								tileType = ResolveFramedTile(tileType, typeX, typeY, ncolumn, nrow);
						}

						if ((header3 & 8) == 8)
							reader.ReadByte(); // Tile paint

						ntileType = (tileType < TileProperties.Unknown) ? tileType : TileProperties.Unknown;
						isBackground = false;
					}

					Int32 wallType = 0;
					if ((header1 & 4) == 4)
					{
						wallType = reader.ReadByte();
						if ((header3 & 16) == 16)
							reader.ReadByte(); // Wall paint
					}

					Int32 liquidType = (header1 >> 3) & 3;
					if (liquidType != 0)
					{
						reader.ReadByte(); // Liquid amount

						// The liquid is drawn over the tile, but a marker tile (Larva in honey, an
						// ore under water...) still needs its marker, so remember where it is.
						if (retTiles != null && !isBackground && TileProperties.tileTypeDefs[ntileType].MarkerType != MarkerType.Unknown)
							submergedMarker = ntileType;

						if (version >= 269 && (header3 & 128) == 128)
							ntileType = TileProperties.Shimmer;
						else if (liquidType == 1)
							ntileType = TileProperties.Water;
						else if (liquidType == 2)
							ntileType = TileProperties.Lava;
						else
							ntileType = TileProperties.Honey;
						isBackground = false;
					}

					// Walls past 255 store their high byte here.
					if (version >= 222 && (header3 & 64) == 64)
						wallType |= reader.ReadByte() << 8;

					if (wallType != 0 && isBackground)
					{
						ntileType = (wallType <= wallCount) ? wallType + TileProperties.WallOffset : TileProperties.Unknown;
						isBackground = false;
					}

					Int32 rleType = header1 >> 6;
					if (rleType == 1)
						run = reader.ReadByte();
					else if (rleType > 1)
						run = reader.ReadInt16();

					if (retTiles == null)
					{
						nrow += Math.Max(0, run);
						run = 0;
						continue;
					}
					runType = ntileType;
					runIsBackground = isBackground;
					runSubmergedMarker = submergedMarker;

					retTiles[ncolumn, nrow] = ntileType;
					if (submergedMarker >= 0)
						submergedMarkers[new Point(ncolumn, nrow)] = submergedMarker;
				}

				progressPosition = stream.Position;
			}
		}

		// This is used to get only the chests from the file.  For the LoadInformation button.
		public List<Chest> GetChests(String world, BackgroundWorker worker = null)
		{
			using var input = new FileStream(world, FileMode.Open, FileAccess.Read);
			using var binary = new BinaryReader(input);
			stream = input;
			reader = binary;
			using var timer = StartProgress(worker, 100);

			try
			{
				ReadHeader();
				// Container styles live in the tile frames. Skip whole runs without allocating terrain.
				ReadAndProcessTiles(null);
				ReadChests();
				return chests;
			}
			finally
			{
				bw = null;
			}
		}
		#endregion

		#region GetSet Functions
		public WorldHeader Header
		{
			get
			{
				return header;
			}
			set
			{
				header = value;
			}
		}

		public Dictionary<Point, ChestType> ChestTypeList
		{
			get
			{
				return chestTypeList;
			}
			set
			{
				this.chestTypeList = value;
			}
		}

		public List<Chest> Chests
		{
			get
			{
				return chests;
			}
			set
			{
				this.chests = value;
			}
		}

		public List<Sign> Signs
		{
			get
			{
				return signs;
			}
			set
			{
				this.signs = value;
			}
		}

		public List<NPC> Npcs
		{
			get
			{
				return npcs;
			}
			set
			{
				this.npcs = value;
			}
		}

		public Dictionary<Point, Int32> SubmergedMarkers
		{
			get
			{
				return submergedMarkers;
			}
		}

		public Footer Footer
		{
			get
			{
				return footer;
			}
		}
		#endregion

		public String GetWorldName(String worldFile)
		{
			String worldName;

			try
			{
				stream = new FileStream(worldFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
				reader = new BinaryReader(stream);
			}
			catch (Exception)
			{
				return "Error loading worldname";
			}

			try
			{
				ReadHeader();
				ReadFooter();

				if (footer.Active == true)
					worldName = header.Name;
				else
					worldName = "Not a valid World file";
			}
			catch (Exception)
			{
				worldName = "Not a valid World file";
			}

			reader.Close();

			return worldName;
		}
	}
}
