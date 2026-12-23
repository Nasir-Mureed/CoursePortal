using System.Globalization;

namespace CoursePortal.Helpers;

public static class CourseMarks
{
    public const double SectionalMax = 25;
    public const double MidtermMax = 35;
    public const double FinalMax = 40;
    public const double TotalMax = 100;

    public static double? Total(double? sectional, double? midterm, double? final)
    {
        if (sectional == null || midterm == null || final == null)
            return null;

        return sectional + midterm + final;
    }

    public static string Format(double? value)
    {
        return value == null ? "—" : value.Value.ToString("0.##");
    }

    public static string FormatOutOf(double? value, double max)
    {
        return value == null ? "—" : $"{Format(value)} / {max:0}";
    }

    public static int Percent(double? value, double max)
    {
        if (value == null || max <= 0)
            return 0;

        return (int)Math.Round(Math.Clamp(value.Value / max * 100, 0, 100));
    }

    public static bool TryParseOptional(string? raw, double max, out double? value, out string error)
    {
        value = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(raw))
            return true;

        if (!double.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            error = "Marks must be a number.";
            return false;
        }

        if (parsed < 0 || parsed > max)
        {
            error = $"Marks must be between 0 and {max:0}.";
            return false;
        }

        value = Math.Round(parsed, 2);
        return true;
    }
}
