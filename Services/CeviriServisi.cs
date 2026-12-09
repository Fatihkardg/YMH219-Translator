using System.Net;
using System.Net.Http;
using System.Text.Json;
using YMH219_Translator.Models;

namespace YMH219_Translator.Services;

/// <summary>
/// Ücretsiz ve API anahtarı gerektirmeyen MyMemory Translation API üzerinden
/// asenkron (async/await) çeviri ve sözlük eşleşmesi sorgulayan servis sınıfı.
/// </summary>
public class CeviriServisi : IDisposable
{
    private const string ApiBaseUrl = "https://api.mymemory.translated.net/get";
    private readonly HttpClient _httpClient;

    public CeviriServisi(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(12)
        };
        if (!_httpClient.DefaultRequestHeaders.UserAgent.Any())
        {
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("YMH219-Translator/1.0");
        }
    }

    /// <summary>
    /// Verilen metni kaynak dilden hedef dile asenkron olarak çevirir.
    /// Ağ veya servis hatalarında uygulama çökmez; Basarili = false ve anlaşılır HataMesaji döner.
    /// </summary>
    public async Task<CeviriSonucu> CevirAsync(
        string metin,
        DilSecenegi kaynakDil,
        DilSecenegi hedefDil,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(metin))
        {
            return HataSonucu(metin, kaynakDil, hedefDil, "Lütfen çevirmek için bir metin girin.");
        }

        if (string.Equals(kaynakDil.Kod, hedefDil.Kod, StringComparison.OrdinalIgnoreCase))
        {
            return HataSonucu(metin, kaynakDil, hedefDil, "Kaynak dil ile hedef dil aynı olamaz. Lütfen farklı bir hedef dil seçin.");
        }

        if (metin.Length > 500)
        {
            return HataSonucu(metin, kaynakDil, hedefDil, "MyMemory ücretsiz API tek seferde en fazla 500 karakter desteklemektedir.");
        }

        string query = Uri.EscapeDataString(metin.Trim());
        string langPair = Uri.EscapeDataString($"{kaynakDil.Kod}|{hedefDil.Kod}");
        string requestUrl = $"{ApiBaseUrl}?q={query}&langpair={langPair}";

        try
        {
            using HttpResponseMessage response = await _httpClient.GetAsync(requestUrl, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                string durum = response.StatusCode == HttpStatusCode.TooManyRequests
                    ? "API günlük ücretsiz kullanım limitine ulaşıldı. Lütfen daha sonra tekrar deneyin."
                    : $"Çeviri servisi beklenmeyen HTTP kodu döndürdü: {(int)response.StatusCode} ({response.ReasonPhrase}).";

                return HataSonucu(metin, kaynakDil, hedefDil, durum);
            }

            string json = await response.Content.ReadAsStringAsync(cancellationToken);
            return JsonYanitiniCozumle(json, metin.Trim(), kaynakDil, hedefDil);
        }
        catch (HttpRequestException ex)
        {
            return HataSonucu(
                metin,
                kaynakDil,
                hedefDil,
                $"İnternet bağlantısı yok veya çeviri sunucusuna erişilemiyor.\nLütfen ağ bağlantınızı kontrol edip tekrar deneyin.\n(Detay: {ex.Message})");
        }
        catch (TaskCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return HataSonucu(metin, kaynakDil, hedefDil, "Çeviri isteği kullanıcı tarafından iptal edildi.");
        }
        catch (TaskCanceledException)
        {
            return HataSonucu(metin, kaynakDil, hedefDil, "Çeviri servisi zaman aşımına uğradı (12 sn). İnternet bağlantınızı kontrol edin.");
        }
        catch (JsonException ex)
        {
            return HataSonucu(metin, kaynakDil, hedefDil, $"Sunucudan gelen JSON cevabı çözümlenemedi: {ex.Message}");
        }
        catch (Exception ex)
        {
            return HataSonucu(metin, kaynakDil, hedefDil, $"Beklenmeyen bir hata oluştu: {ex.Message}");
        }
    }

    private static CeviriSonucu JsonYanitiniCozumle(
        string json,
        string kaynakMetin,
        DilSecenegi kaynakDil,
        DilSecenegi hedefDil)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        int apiStatus = 200;
        if (root.TryGetProperty("responseStatus", out JsonElement statusEl))
        {
            if (statusEl.ValueKind == JsonValueKind.Number && statusEl.TryGetInt32(out int num))
                apiStatus = num;
            else if (statusEl.ValueKind == JsonValueKind.String && int.TryParse(statusEl.GetString(), out int parsed))
                apiStatus = parsed;
        }

        string details = root.TryGetProperty("responseDetails", out JsonElement detEl) && detEl.ValueKind == JsonValueKind.String
            ? detEl.GetString() ?? string.Empty
            : string.Empty;

        if (apiStatus != 200)
        {
            string msg = string.IsNullOrWhiteSpace(details)
                ? $"Çeviri API hata kodu döndürdü ({apiStatus})."
                : $"Çeviri servisi hatası ({apiStatus}): {details}";
            return HataSonucu(kaynakMetin, kaynakDil, hedefDil, msg);
        }

        string translatedText = string.Empty;
        if (root.TryGetProperty("responseData", out JsonElement dataEl) &&
            dataEl.TryGetProperty("translatedText", out JsonElement textEl) &&
            textEl.ValueKind == JsonValueKind.String)
        {
            translatedText = WebUtility.HtmlDecode(textEl.GetString() ?? string.Empty).Trim();
        }

        if (string.IsNullOrWhiteSpace(translatedText))
        {
            return HataSonucu(kaynakMetin, kaynakDil, hedefDil, "Çeviri servisi boş sonuç döndürdü.");
        }

        // Alternatif sözlük eşleşmelerini (matches[]) oku
        var alternatifler = new List<SozlukOnerisi>();
        var gorulenler = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (root.TryGetProperty("matches", out JsonElement matchesEl) && matchesEl.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement match in matchesEl.EnumerateArray())
            {
                string seg = match.TryGetProperty("segment", out JsonElement sEl) && sEl.ValueKind == JsonValueKind.String
                    ? WebUtility.HtmlDecode(sEl.GetString() ?? "").Trim()
                    : "";
                string trans = match.TryGetProperty("translation", out JsonElement tEl) && tEl.ValueKind == JsonValueKind.String
                    ? WebUtility.HtmlDecode(tEl.GetString() ?? "").Trim()
                    : "";

                double score = 0.0;
                if (match.TryGetProperty("match", out JsonElement mEl))
                {
                    if (mEl.ValueKind == JsonValueKind.Number)
                        mEl.TryGetDouble(out score);
                    else if (mEl.ValueKind == JsonValueKind.String)
                        double.TryParse(mEl.GetString(), System.Globalization.CultureInfo.InvariantCulture, out score);
                }

                if (!string.IsNullOrWhiteSpace(trans) && gorulenler.Add(trans))
                {
                    alternatifler.Add(new SozlukOnerisi(seg, trans, score));
                }
            }
        }

        alternatifler = alternatifler
            .OrderByDescending(a => a.EslesmeOrani)
            .Take(8)
            .ToList();

        return new CeviriSonucu
        {
            KaynakMetin = kaynakMetin,
            CevrilenMetin = translatedText,
            KaynakDilKodu = kaynakDil.Kod,
            HedefDilKodu = hedefDil.Kod,
            KaynakDilAdi = kaynakDil.Ad,
            HedefDilAdi = hedefDil.Ad,
            Zaman = DateTime.Now,
            Basarili = true,
            Alternatifler = alternatifler
        };
    }

    private static CeviriSonucu HataSonucu(string metin, DilSecenegi kaynak, DilSecenegi hedef, string hata)
    {
        return new CeviriSonucu
        {
            KaynakMetin = metin ?? string.Empty,
            KaynakDilKodu = kaynak.Kod,
            HedefDilKodu = hedef.Kod,
            KaynakDilAdi = kaynak.Ad,
            HedefDilAdi = hedef.Ad,
            Zaman = DateTime.Now,
            Basarili = false,
            HataMesaji = hata
        };
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
