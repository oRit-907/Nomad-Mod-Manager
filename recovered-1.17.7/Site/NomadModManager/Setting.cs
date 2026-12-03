using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;

namespace NomadModManager;

internal sealed class Setting
{
	public string Section = "";

	public string Key = "";

	public string Description = "";

	public string TypeName = "";

	public string Value = "";

	public string Default = "";

	public List<string> Options;

	public double? Min;

	public double? Max;

	public ConfigEntryBase Live;

	public bool IsBool => TypeName == "Boolean";

	public bool IsInteger
	{
		get
		{
			if (!(TypeName == "Int32") && !(TypeName == "Int64") && !(TypeName == "Int16") && !(TypeName == "Byte") && !(TypeName == "UInt32") && !(TypeName == "UInt16"))
			{
				return TypeName == "SByte";
			}
			return true;
		}
	}

	public bool IsNumber
	{
		get
		{
			if (!IsInteger && !(TypeName == "Single") && !(TypeName == "Double"))
			{
				return TypeName == "Decimal";
			}
			return true;
		}
	}

	public bool IsKey
	{
		get
		{
			if (!(TypeName == "KeyboardShortcut"))
			{
				return TypeName == "KeyCode";
			}
			return true;
		}
	}

	public bool IsDefault => string.Equals(Value, Default, StringComparison.Ordinal);

	public double Step
	{
		get
		{
			if (IsInteger)
			{
				if (!Min.HasValue || !Max.HasValue || !(Max - Min > 200.0))
				{
					return 1.0;
				}
				return Math.Max(1.0, Math.Round((Max.Value - Min.Value) / 100.0));
			}
			if (Min.HasValue && Max.HasValue)
			{
				return NiceStep((Max.Value - Min.Value) / 20.0);
			}
			double num = Math.Abs(Num(Value) ?? 1.0);
			if (!(num >= 100.0))
			{
				if (!(num >= 10.0))
				{
					return 0.1;
				}
				return 1.0;
			}
			return 10.0;
		}
	}

	private static double NiceStep(double raw)
	{
		if (raw <= 0.0)
		{
			return 0.1;
		}
		double num = Math.Pow(10.0, Math.Floor(Math.Log10(raw)));
		double num2 = raw / num;
		return (double)((num2 < 1.5) ? 1 : ((num2 < 3.5) ? 2 : ((num2 < 7.5) ? 5 : 10))) * num;
	}

	public static double? Num(string s)
	{
		if (!double.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return null;
		}
		return result;
	}
}
