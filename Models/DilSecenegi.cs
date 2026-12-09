namespace YMH219_Translator.Models;

/// <summary>
/// Desteklenen kaynak ve hedef dil seçeneklerini temsil eder.
/// </summary>
public class DilSecenegi
{
    public string Kod { get; }
    public string Ad { get; }

    public DilSecenegi(string kod, string ad)
    {
        Kod = kod;
        Ad = ad;
    }

    public override string ToString() => $"{Ad} ({Kod.ToUpperInvariant()})";

    /// <summary>
    /// Uygulamada hazır olarak sunulan çok dilli menü listesi.
    /// </summary>
    public static List<DilSecenegi> HazirDiller() => new()
    {
        new("tr", "Türkçe"),
        new("en", "İngilizce"),
        new("de", "Almanca"),
        new("fr", "Fransızca"),
        new("es", "İspanyolca"),
        new("it", "İtalyanca"),
        new("ru", "Rusça"),
        new("ar", "Arapça"),
        new("pt", "Portekizce"),
        new("nl", "Hollandaca"),
        new("ja", "Japonca"),
        new("ko", "Korece"),
        new("zh-CN", "Çince (Basitleştirilmiş)"),
        new("az", "Azerbaycanca")
    };
}
