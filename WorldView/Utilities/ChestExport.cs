using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using MoreTerra.Structures;

namespace MoreTerra.Utilities
{
	// Chest list exports. Item and world names can contain commas, quotes and ampersands
	// (for example "Moonman & Company"), so CSV and XML are written with proper escaping.
	public static class ChestExport
	{
		private static string TypeName(Chest c, bool classicText = false) => c.Type switch
		{
			ChestType.GoldChest => "Gold Chest",
			ChestType.LockedGoldChest => "Gold Chest (Locked)",
			ChestType.ShadowChest => "Shadow Chest",
			ChestType.LockedShadowChest => "Shadow Chest (Locked)",
			ChestType.Barrel => "Barrel",
			ChestType.TrashCan => "Trash Can",
			ChestType.Chest => "Chest",
			// Classic text predates the newer styles and reports them as plain chests.
			_ when classicText && !c.IsDresser => "Chest",
			_ => Global.Instance.Info?.MarkerImageToName(c.Type.ToString()) is { Length: > 0 } name ? name : "Chest"
		};

		internal static void WriteFile(string path, string format, string worldName, IList<Chest> chests, bool classicText = false)
		{
			using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
			if (format == "xml")
			{
				WriteXml(file, worldName, chests);
				return;
			}
			using var writer = new StreamWriter(file);
			if (format == "csv")
			{
				WriteCsv(writer, chests);
				return;
			}
			if (format != "txt") throw new InvalidDataException("Invalid list format.");
			foreach (var chest in chests)
			{
				string empty = classicText && chest.Items.Count == 0 ? "Empty " : "";
				string name = classicText ? "" : " " + chest.Name;
				writer.WriteLine($"{empty}{TypeName(chest, classicText)} at {chest.Coordinates.X}, {chest.Coordinates.Y}{name}");
				foreach (var item in chest.Items)
					writer.WriteLine($"  #{item.Id + 1} - {item.Count} of {item.Name}");
				writer.WriteLine();
			}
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
