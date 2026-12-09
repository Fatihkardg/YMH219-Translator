using System.Text;
using YMH219_Translator.Models;

namespace YMH219_Translator.Services;

/// <summary>
/// Çeviri geçmişini yerel .txt veya .csv dosyasına kaydeder.
/// </summary>
public static class GecmisDosyaServisi
{
    public static void Kaydet(string dosyaYolu, IEnumerable<CeviriSonucu> gecmis)
    {
        if (string.IsNullOrWhiteSpace(dosyaYolu))
            throw new ArgumentException("Dosya yolu boş olamaz.", nameof(dosyaYolu));

        List<CeviriSonucu> liste = gecmis.ToList();
        if (liste.Count == 0)
            throw new InvalidOperationException("Kaydedilecek çeviri geçmişi bulunmamaktadır.");

        string ext = Path.GetExtension(dosyaYolu).ToLowerInvariant();
        using var writer = new StreamWriter(dosyaYolu, append: false, Encoding.UTF8);

        if (ext == ".csv")
        {
            writer.WriteLine("Zaman,KaynakDil,HedefDil,KaynakMetin,CevrilenMetin");
            foreach (CeviriSonucu item in liste)
            {
                string src = item.KaynakMetin.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ");
                string dst = item.CevrilenMetin.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ");
                writer.WriteLine($"\"{item.Zaman:yyyy-MM-dd HH:mm:ss}\",\"{item.KaynakDilAdi}\",\"{item.HedefDilAdi}\",\"{src}\",\"{dst}\"");
            }
        }
        else
        {
            writer.WriteLine("=== YMH 219 - Çok Dilli Sözlük ve Çeviri Geçmişi ===");
            writer.WriteLine($"Oluşturulma Tarihi: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            writer.WriteLine($"Toplam Çeviri Sayısı: {liste.Count}");
            writer.WriteLine(new string('-', 62));
            foreach (CeviriSonucu item in liste)
            {
                writer.WriteLine(item.ToOzetSatir());
            }
        }
    }
}
