using System.Speech.Synthesis;

namespace YMH219_Translator.Services;

/// <summary>
/// Çevrilen metni System.Speech.Synthesis aracılığıyla sesli okuyan yardımcı servis.
/// </summary>
public class SeslendirmeServisi : IDisposable
{
    private SpeechSynthesizer? _synthesizer;

    public bool Kullanilabilir => _synthesizer != null;
    public string? BaslatmaHatasi { get; private set; }
    public bool Okuyor => _synthesizer?.State == SynthesizerState.Speaking;

    public event Action<bool>? OkumaDurumuDegisti;

    public SeslendirmeServisi()
    {
        try
        {
            _synthesizer = new SpeechSynthesizer();
            _synthesizer.SetOutputToDefaultAudioDevice();
            _synthesizer.SpeakStarted += (_, _) => OkumaDurumuDegisti?.Invoke(true);
            _synthesizer.SpeakCompleted += (_, _) => OkumaDurumuDegisti?.Invoke(false);
        }
        catch (Exception ex)
        {
            BaslatmaHatasi = $"Sesli okuma motoru başlatılamadı: {ex.Message}";
            try { _synthesizer?.Dispose(); } catch { }
            _synthesizer = null;
        }
    }

    /// <summary>
    /// Verilen metni hedef dil koduna en uygun yüklü ses ile asenkron okutur.
    /// </summary>
    public void SesliOku(string metin, string dilKodu)
    {
        if (_synthesizer == null)
            throw new InvalidOperationException(BaslatmaHatasi ?? "Sesli okuma motoru bu cihazda kullanılamıyor.");

        if (string.IsNullOrWhiteSpace(metin))
            throw new ArgumentException("Seslendirilecek çeviri metni boş.");

        // Hedef dile uygun yüklü ses varsa seç
        try
        {
            string prefix = dilKodu.Split('-')[0];
            InstalledVoice? uygunSes = _synthesizer
                .GetInstalledVoices()
                .FirstOrDefault(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName.Equals(prefix, StringComparison.OrdinalIgnoreCase));

            if (uygunSes != null)
            {
                _synthesizer.SelectVoice(uygunSes.VoiceInfo.Name);
            }
        }
        catch
        {
            // Uygun ses bulunamazsa varsayılan ses kullanılır
        }

        _synthesizer.SpeakAsyncCancelAll();
        _synthesizer.SpeakAsync(metin);
    }

    public void Durdur()
    {
        try
        {
            _synthesizer?.SpeakAsyncCancelAll();
        }
        catch { }
        OkumaDurumuDegisti?.Invoke(false);
    }

    public void Dispose()
    {
        try
        {
            _synthesizer?.SpeakAsyncCancelAll();
            _synthesizer?.Dispose();
        }
        catch { }
    }
}
