namespace YMH219_Translator.Models;

/// <summary>
/// Tek bir çeviri isteğinin giriş/çıkış bilgilerini, alternatiflerini ve hata durumunu tutar.
/// </summary>
public class CeviriSonucu
{
    public string KaynakMetin { get; init; } = string.Empty;
    public string CevrilenMetin { get; init; } = string.Empty;
    public string KaynakDilKodu { get; init; } = string.Empty;
    public string HedefDilKodu { get; init; } = string.Empty;
    public string KaynakDilAdi { get; init; } = string.Empty;
    public string HedefDilAdi { get; init; } = string.Empty;
    public DateTime Zaman { get; init; } = DateTime.Now;
    public bool Basarili { get; init; }
    public string HataMesaji { get; init; } = string.Empty;
    public List<SozlukOnerisi> Alternatifler { get; init; } = new();

    public string DilCiftiMetni => $"{KaynakDilKodu.ToUpperInvariant()} → {HedefDilKodu.ToUpperInvariant()}";

    public string ToOzetSatir()
    {
        return $"[{Zaman:yyyy-MM-dd HH:mm:ss}] ({DilCiftiMetni}) \"{KaynakMetin}\" => \"{CevrilenMetin}\"";
    }
}
