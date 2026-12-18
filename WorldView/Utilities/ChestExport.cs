using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using MoreTerra.Structures;

namespace MoreTerra.Utilities
{
	// Chest list exports. Item and world names can contain commas, quotes and ampersands
	// (for example "Moonman & Company"), so CSV and XML are written with proper escaping.
	public static class ChestExport
	{
		public static String TypeName(Chest c)
		{
			String chestType;
			switch (c.Type)
			{
				case ChestType.GoldChest:
					chestType = "Gold Chest";
					break;
				case ChestType.LockedGoldChest:
					chestType = "Gold Chest (Locked)";
					break;
				case ChestType.ShadowChest:
					chestType = "Shadow Chest";
					break;
				case ChestType.LockedShadowChest:
					chestType = "Shadow Chest (Locked)";
					break;
				case ChestType.Barrel:
					chestType = "Barrel";
					break;
				case ChestType.TrashCan:
					chestType = "Trash Can";
					break;
				case ChestType.Chest:
					chestType = "Chest";
					break;
				default:
					// Keep the original export labels above, and use the map labels for newer styles.
					chestType = Global.Instance.Info?.MarkerImageToName(c.Type.ToString());
					if (String.IsNullOrEmpty(chestType))
						chestType = "Chest";
					break;
			}
			return chestType;
		}

		public static void WriteCsv(TextWriter writer, IList<Chest> chests)
		{
			// Chests hold up to 40 items; keep at least the original 20 slot columns.
			Int32 slots = Global.ChestMaxItems;
			foreach (Chest c in chests)
				foreach (Item i in c.Items)
					slots = Math.Max(slots, i.Id + 1);

			List<String> header = new List<String> { "Chest Type", "X Coordinate", "Y Coordinate" };
			for (Int32 n = 1; n <= slots; n++)
			{
				header.Add(String.Format("Item {0} Count", n));
				header.Add(String.Format("Item {0} Name", n));
			}
			writer.WriteLine(CsvFormat.Row(header));

			foreach (Chest c in chests)
			{
				String chestType = TypeName(c);
				if (c.Items.Count == 0)
					chestType = "Empty " + chestType;

				List<String> row = new List<String> { chestType, c.Coordinates.X.ToString(CultureInfo.InvariantCulture), c.Coordinates.Y.ToString(CultureInfo.InvariantCulture) };
				Dictionary<Int32, Item> bySlot = new Dictionary<Int32, Item>();
				foreach (Item i in c.Items)
					bySlot[i.Id] = i;

				for (Int32 j = 0; j < slots; j++)
				{
					Item i;
					if (bySlot.TryGetValue(j, out i))
					{
						row.Add(i.Count.ToString(CultureInfo.InvariantCulture));
						row.Add(i.Name);
					}
					else
					{
						row.Add(String.Empty);
						row.Add(String.Empty);
					}
				}
				writer.WriteLine(CsvFormat.Row(row));
			}
		}

		public static void WriteXml(Stream stream, String worldName, IList<Chest> chests)
		{
			XmlWriterSettings settings = new XmlWriterSettings
			{
				Indent = true,
				IndentChars = "  ",
				Encoding = new UTF8Encoding(false),
			};
			using (XmlWriter w = XmlWriter.Create(stream, settings))
			{
				w.WriteStartDocument();
				w.WriteStartElement("chests");
				w.WriteAttributeString("worldName", worldName ?? String.Empty);
				foreach (Chest c in chests)
				{
					w.WriteStartElement("chest");
					w.WriteAttributeString("type", TypeName(c));
					w.WriteAttributeString("xPosition", c.Coordinates.X.ToString(CultureInfo.InvariantCulture));
					w.WriteAttributeString("yPosition", c.Coordinates.Y.ToString(CultureInfo.InvariantCulture));
					foreach (Item i in c.Items)
					{
						w.WriteStartElement("item");
						w.WriteAttributeString("id", i.Id.ToString(CultureInfo.InvariantCulture));
						w.WriteAttributeString("name", i.Name ?? String.Empty);
						w.WriteAttributeString("count", i.Count.ToString(CultureInfo.InvariantCulture));
						w.WriteEndElement();
					}
					w.WriteEndElement();
				}
				w.WriteEndElement();
				w.WriteEndDocument();
			}
		}
	}
}
