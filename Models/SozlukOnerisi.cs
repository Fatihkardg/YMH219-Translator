namespace YMH219_Translator.Models;

/// <summary>
/// MyMemory API yanıtındaki alternatif sözlük/çeviri eşleşmesini temsil eder.
/// </summary>
public class SozlukOnerisi
{
    public string KaynakIfade { get; }
    public string CeviriIfade { get; }
    public double EslesmeOrani { get; }

    public SozlukOnerisi(string kaynakIfade, string ceviriIfade, double eslesmeOrani)
    {
        KaynakIfade = kaynakIfade;
        CeviriIfade = ceviriIfade;
        EslesmeOrani = Math.Clamp(eslesmeOrani, 0.0, 1.0);
    }
}
