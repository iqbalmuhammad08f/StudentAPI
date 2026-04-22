namespace StudentAPI.Helpers;

public static class NilaiHelper
{
    public static string HitungNilaiHuruf(decimal? angka)
    {
        if (angka == null) return string.Empty;
        return angka switch
        {
            >= 85 => "A",
            >= 75 => "AB",
            >= 65 => "B",
            >= 60 => "BC",
            >= 50 => "C",
            >= 40 => "D",
            _ => "E"
        };
    }
}