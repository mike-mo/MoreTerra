using System;
using System.Collections.Generic;
using System.Text;

namespace MoreTerra.Utilities
{
	// Writes RFC 4180 CSV: fields are separated by a plain comma and quoted when they contain a
	// comma, quote, line break or leading/trailing space. Quotes inside a field are doubled.
	public static class CsvFormat
	{
		public static String Field(String value)
		{
			if (String.IsNullOrEmpty(value))
				return String.Empty;

			Boolean quote = value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ||
				Char.IsWhiteSpace(value[0]) || Char.IsWhiteSpace(value[value.Length - 1]);

			return quote ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
		}

		public static String Row(IEnumerable<String> fields)
		{
			StringBuilder sb = new StringBuilder();
			Boolean first = true;
			foreach (String f in fields)
			{
				if (!first)
					sb.Append(',');
				sb.Append(Field(f));
				first = false;
			}
			return sb.ToString();
		}
	}
}
