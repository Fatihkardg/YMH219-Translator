using YMH219_Translator.Models;
using YMH219_Translator.Services;

namespace YMH219_Translator;

/// <summary>
/// Çok Dilli Sözlük ve Çeviri Uygulamasının (MyMemory API) ana Windows Forms arayüzü.
/// </summary>
public class MainForm : Form
{
    private readonly CeviriServisi _ceviriServisi = new();
    private readonly SeslendirmeServisi _seslendirmeServisi = new();
    private readonly List<CeviriSonucu> _gecmis = new();
    private readonly List<DilSecenegi> _diller = DilSecenegi.HazirDiller();

    private CancellationTokenSource? _activeRequestCts;

    private readonly MenuStrip _menuStrip;
    private readonly Label _lblStatusBadge;
    private readonly Label _lblStatusInfo;

    private readonly ComboBox _cmbSourceLang;
    private readonly ComboBox _cmbTargetLang;
    private readonly Button _btnSwap;
    private readonly Button _btnTranslate;
    private readonly Button _btnCancel;

    private readonly Panel _pnlErrorBanner;
    private readonly Label _lblErrorText;

    private readonly RichTextBox _rtbSource;
    private readonly Label _lblCharCount;
    private readonly Button _btnClearSource;

    private readonly RichTextBox _rtbTarget;
    private readonly Button _btnCopyResult;
    private readonly Button _btnSpeak;
    private readonly Button _btnStopSpeak;

    private readonly ListView _lvAlternatives;
    private readonly ListView _lvHistory;
    private readonly Button _btnSaveHistory;
    private readonly Button _btnClearHistory;

    public MainForm()
    {
        Text = "YMH 219 - Çok Dilli Sözlük ve Çeviri Uygulaması (API)";
        ClientSize = new Size(1040, 700);
        MinimumSize = new Size(980, 660);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(244, 246, 250);
        Font = new Font("Segoe UI", 9.5f);

        // 1. Menü Çubuğu (Hazır Dil Çiftleri & Dosya İşlemleri)
        _menuStrip = new MenuStrip();
        var mnuDosya = new ToolStripMenuItem("Dosya");
        mnuDosya.DropDownItems.Add("Geçmişi Kaydet (.txt / .csv)", null, (_, _) => SaveHistoryToFile());
        mnuDosya.DropDownItems.Add("Geçmişi Temizle", null, (_, _) => ClearHistory());
        mnuDosya.DropDownItems.Add(new ToolStripSeparator());
        mnuDosya.DropDownItems.Add("Çıkış", null, (_, _) => Close());

        var mnuHizliDil = new ToolStripMenuItem("Hızlı Dil Çiftleri");
        AddQuickLangPreset(mnuHizliDil, "Türkçe → İngilizce", "tr", "en");
        AddQuickLangPreset(mnuHizliDil, "İngilizce → Türkçe", "en", "tr");
        AddQuickLangPreset(mnuHizliDil, "Türkçe → Almanca", "tr", "de");
        AddQuickLangPreset(mnuHizliDil, "Türkçe → Fransızca", "tr", "fr");
        AddQuickLangPreset(mnuHizliDil, "Türkçe → İspanyolca", "tr", "es");
        AddQuickLangPreset(mnuHizliDil, "İngilizce → Almanca", "en", "de");
        AddQuickLangPreset(mnuHizliDil, "Türkçe → Japonca", "tr", "ja");

        _menuStrip.Items.Add(mnuDosya);
        _menuStrip.Items.Add(mnuHizliDil);
        MainMenuStrip = _menuStrip;

        // 2. Üst Durum Bandı
        var headerPanel = new Panel
        {
            Location = new Point(0, 24),
            Size = new Size(1040, 56),
            BackColor = Color.FromArgb(24, 34, 52),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        _lblStatusBadge = new Label
        {
            Text = "● HAZIR",
            BackColor = Color.FromArgb(39, 174, 96),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(14, 11),
            Size = new Size(225, 34)
        };

        _lblStatusInfo = new Label
        {
            Text = "MyMemory Ücretsiz Çeviri API (Anahtarsız)  |  Asenkron HTTP + System.Text.Json",
            ForeColor = Color.FromArgb(215, 224, 236),
            Font = new Font("Segoe UI", 9.2f),
            AutoSize = false,
            Location = new Point(252, 12),
            Size = new Size(772, 32),
            TextAlign = ContentAlignment.MiddleLeft
        };

        headerPanel.Controls.Add(_lblStatusBadge);
        headerPanel.Controls.Add(_lblStatusInfo);

        // 3. Dil Seçimi ve Çevir Çubuğu
        var langBar = new Panel
        {
            Location = new Point(14, 90),
            Size = new Size(1012, 50),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        var lblSrc = new Label { Text = "Kaynak Dil:", Location = new Point(12, 15), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _cmbSourceLang = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(100, 11),
            Width = 182
        };

        _btnSwap = CreateButton("⇄ Değiştir", new Point(292, 9), new Size(94, 30), Color.FromArgb(52, 73, 94));
        _btnSwap.Click += OnSwapLanguagesClick;

        var lblDst = new Label { Text = "Hedef Dil:", Location = new Point(398, 15), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _cmbTargetLang = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(478, 11),
            Width = 182
        };

        _btnTranslate = CreateButton("Çevir (Ctrl+Enter)", new Point(682, 8), new Size(176, 32), Color.FromArgb(41, 128, 185));
        _btnTranslate.Click += OnTranslateClick;

        _btnCancel = CreateButton("İptal", new Point(868, 8), new Size(80, 32), Color.FromArgb(192, 57, 43));
        _btnCancel.Enabled = false;
        _btnCancel.Click += (_, _) => _activeRequestCts?.Cancel();

        foreach (DilSecenegi dil in _diller)
        {
            _cmbSourceLang.Items.Add(dil);
            _cmbTargetLang.Items.Add(dil);
        }
        SelectLanguageByCode(_cmbSourceLang, "tr");
        SelectLanguageByCode(_cmbTargetLang, "en");

        langBar.Controls.AddRange(new Control[]
        {
            lblSrc, _cmbSourceLang, _btnSwap, lblDst, _cmbTargetLang, _btnTranslate, _btnCancel
        });

        // 4. Çevrimdışı / Hata Bildirim Bandı (Başlangıçta gizli, hata oluşunca görünür)
        _pnlErrorBanner = new Panel
        {
            Location = new Point(14, 148),
            Size = new Size(1012, 42),
            BackColor = Color.FromArgb(253, 237, 236),
            BorderStyle = BorderStyle.FixedSingle,
            Visible = false
        };

        _lblErrorText = new Label
        {
            Location = new Point(12, 3),
            Size = new Size(988, 36),
            ForeColor = Color.FromArgb(169, 50, 38),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };
        _pnlErrorBanner.Controls.Add(_lblErrorText);

        // 5. Sol Metin Kutusu: Kaynak Metin
        var grpSource = new GroupBox
        {
            Text = "Kaynak Metin",
            Location = new Point(14, 198),
            Size = new Size(498, 224),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            BackColor = Color.White
        };

        _rtbSource = new RichTextBox
        {
            Location = new Point(12, 26),
            Size = new Size(474, 152),
            Font = new Font("Segoe UI", 10.5f),
            Text = "Nesne tabanlı programlama dersi kapsamında çok dilli çeviri uygulaması geliştiriyoruz."
        };
        _rtbSource.TextChanged += (_, _) => UpdateCharCount();
        _rtbSource.KeyDown += (s, e) =>
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                OnTranslateClick(s, EventArgs.Empty);
            }
        };

        _lblCharCount = new Label
        {
            Text = "0 / 500 karakter",
            Location = new Point(12, 188),
            AutoSize = true,
            Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
            ForeColor = Color.FromArgb(100, 112, 128)
        };

        _btnClearSource = CreateButton("Temizle", new Point(392, 184), new Size(94, 28), Color.FromArgb(127, 140, 141));

        grpSource.Controls.AddRange(new Control[] { _rtbSource, _lblCharCount, _btnClearSource });

        // 6. Sağ Metin Kutusu: Çeviri Sonucu + Sesli Okuma
        var grpTarget = new GroupBox
        {
            Text = "Çeviri Sonucu",
            Location = new Point(526, 198),
            Size = new Size(500, 224),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            BackColor = Color.White
        };

        _rtbTarget = new RichTextBox
        {
            Location = new Point(12, 26),
            Size = new Size(476, 152),
            Font = new Font("Segoe UI", 10.5f),
            ReadOnly = true,
            BackColor = Color.FromArgb(249, 251, 253)
        };

        _btnCopyResult = CreateButton("Kopyala", new Point(12, 184), new Size(96, 28), Color.FromArgb(52, 73, 94));
        _btnCopyResult.Click += OnCopyResultClick;

        _btnSpeak = CreateButton("Sesli Oku", new Point(276, 184), new Size(106, 28), Color.FromArgb(39, 174, 96));
        _btnSpeak.Click += OnSpeakResultClick;

        _btnStopSpeak = CreateButton("Durdur", new Point(392, 184), new Size(96, 28), Color.FromArgb(192, 57, 43));
        _btnStopSpeak.Enabled = false;
        _btnStopSpeak.Click += (_, _) => _seslendirmeServisi.Durdur();

        grpTarget.Controls.AddRange(new Control[] { _rtbTarget, _btnCopyResult, _btnSpeak, _btnStopSpeak });

        // 7. Alt Sol: Sözlük / Alternatif Çeviriler
        var grpDict = new GroupBox
        {
            Text = "Sözlük / Alternatif Çeviri Önerileri",
            Location = new Point(14, 432),
            Size = new Size(498, 254),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            BackColor = Color.White
        };

        _lvAlternatives = new ListView
        {
            Location = new Point(12, 26),
            Size = new Size(474, 214),
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            Font = new Font("Segoe UI", 9f)
        };
        _lvAlternatives.Columns.Add("Kaynak İfade", 185);
        _lvAlternatives.Columns.Add("Alternatif Çeviri", 205);
        _lvAlternatives.Columns.Add("Eşleşme", 74);
        grpDict.Controls.Add(_lvAlternatives);

        _btnClearSource.Click += (_, _) =>
        {
            _rtbSource.Clear();
            _rtbTarget.Clear();
            _lvAlternatives.Items.Clear();
            HideErrorBanner();
        };

        // 8. Alt Sağ: Çeviri Geçmişi
        var grpHistory = new GroupBox
        {
            Text = "Çeviri Geçmişi (Görüntülemek için satıra tıklayın)",
            Location = new Point(526, 432),
            Size = new Size(500, 254),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            BackColor = Color.White
        };

        _lvHistory = new ListView
        {
            Location = new Point(12, 26),
            Size = new Size(476, 178),
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            Font = new Font("Segoe UI", 9f)
        };
        _lvHistory.Columns.Add("Saat", 68);
        _lvHistory.Columns.Add("Diller", 76);
        _lvHistory.Columns.Add("Kaynak Metin", 155);
        _lvHistory.Columns.Add("Çeviri", 165);
        _lvHistory.SelectedIndexChanged += OnHistorySelectionChanged;

        _btnSaveHistory = CreateButton("Geçmişi Kaydet (.txt / .csv)", new Point(12, 212), new Size(216, 30), Color.FromArgb(22, 160, 133));
        _btnSaveHistory.Click += (_, _) => SaveHistoryToFile();

        _btnClearHistory = CreateButton("Geçmişi Temizle", new Point(352, 212), new Size(136, 30), Color.FromArgb(127, 140, 141));
        _btnClearHistory.Click += (_, _) => ClearHistory();

        grpHistory.Controls.AddRange(new Control[] { _lvHistory, _btnSaveHistory, _btnClearHistory });

        Controls.AddRange(new Control[]
        {
            _menuStrip, headerPanel, langBar, _pnlErrorBanner,
            grpSource, grpTarget, grpDict, grpHistory
        });

        _seslendirmeServisi.OkumaDurumuDegisti += okuyor => SafeInvoke(() =>
        {
            _btnSpeak.Enabled = !okuyor;
            _btnStopSpeak.Enabled = okuyor;
            if (okuyor)
                SetStatus("● SESLİ OKUNUYOR", Color.FromArgb(142, 68, 173), "Çevrilen metin seslendiriliyor...");
            else
                SetStatus("● HAZIR", Color.FromArgb(39, 174, 96), "Sesli okuma tamamlandı.");
        });

        UpdateCharCount();
    }

    private static Button CreateButton(string text, Point loc, Size size, Color color)
    {
        var btn = new Button
        {
            Text = text,
            Location = loc,
            Size = size,
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    private void AddQuickLangPreset(ToolStripMenuItem parent, string title, string srcCode, string dstCode)
    {
        parent.DropDownItems.Add(title, null, (_, _) =>
        {
            SelectLanguageByCode(_cmbSourceLang, srcCode);
            SelectLanguageByCode(_cmbTargetLang, dstCode);
        });
    }

    private void SelectLanguageByCode(ComboBox combo, string code)
    {
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is DilSecenegi d && d.Kod.Equals(code, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedIndex = i;
                return;
            }
        }
    }

    private void OnSwapLanguagesClick(object? sender, EventArgs e)
    {
        int srcIdx = _cmbSourceLang.SelectedIndex;
        int dstIdx = _cmbTargetLang.SelectedIndex;
        _cmbSourceLang.SelectedIndex = dstIdx;
        _cmbTargetLang.SelectedIndex = srcIdx;

        if (!string.IsNullOrWhiteSpace(_rtbTarget.Text))
        {
            string prevTarget = _rtbTarget.Text;
            _rtbTarget.Text = _rtbSource.Text;
            _rtbSource.Text = prevTarget;
        }
    }

    private async void OnTranslateClick(object? sender, EventArgs e)
    {
        if (_cmbSourceLang.SelectedItem is not DilSecenegi kaynak ||
            _cmbTargetLang.SelectedItem is not DilSecenegi hedef)
        {
            return;
        }

        string metin = _rtbSource.Text.Trim();
        if (string.IsNullOrWhiteSpace(metin))
        {
            ShowErrorBanner("Uyarı: Lütfen çevirmek için kaynak metin alanına bir ifade girin.");
            SetStatus("● GİRDİ EKSİK", Color.FromArgb(243, 156, 18), "Kaynak metin boş bırakılamaz.");
            return;
        }

        HideErrorBanner();
        SetBusy(true, $"MyMemory API'ye asenkron istek gönderiliyor ({kaynak.Kod.ToUpperInvariant()} → {hedef.Kod.ToUpperInvariant()})...");

        _activeRequestCts?.Dispose();
        _activeRequestCts = new CancellationTokenSource();

        try
        {
            CeviriSonucu sonuc = await _ceviriServisi.CevirAsync(metin, kaynak, hedef, _activeRequestCts.Token);
            ApplyTranslationResult(sonuc, addToHistory: true);
        }
        finally
        {
            SetBusy(false, null);
        }
    }

    private void ApplyTranslationResult(CeviriSonucu sonuc, bool addToHistory)
    {
        if (!sonuc.Basarili)
        {
            ShowErrorBanner($"Hata: {sonuc.HataMesaji.Replace("\n", " ")}");
            SetStatus("● BAĞLANTI HATASI", Color.FromArgb(192, 57, 43), "Çeviri tamamlanamadı. Uygulama çalışmaya devam ediyor.");
            return;
        }

        HideErrorBanner();
        _rtbTarget.Text = sonuc.CevrilenMetin;
        PopulateAlternatives(sonuc.Alternatifler);
        SetStatus("● ÇEVİRİ TAMAMLANDI", Color.FromArgb(39, 174, 96),
            $"{sonuc.KaynakDilAdi} → {sonuc.HedefDilAdi} çevirisi başarıyla alındı ({sonuc.Alternatifler.Count} sözlük eşleşmesi).");

        if (addToHistory)
        {
            _gecmis.Add(sonuc);
            var item = new ListViewItem(sonuc.Zaman.ToString("HH:mm:ss")) { Tag = sonuc };
            item.SubItems.Add(sonuc.DilCiftiMetni);
            item.SubItems.Add(sonuc.KaynakMetin);
            item.SubItems.Add(sonuc.CevrilenMetin);
            _lvHistory.Items.Add(item);
            item.EnsureVisible();
        }
    }

    private void PopulateAlternatives(List<SozlukOnerisi> alternatifler)
    {
        _lvAlternatives.BeginUpdate();
        _lvAlternatives.Items.Clear();
        foreach (SozlukOnerisi alt in alternatifler)
        {
            var item = new ListViewItem(alt.KaynakIfade);
            item.SubItems.Add(alt.CeviriIfade);
            item.SubItems.Add($"{alt.EslesmeOrani:P0}");
            _lvAlternatives.Items.Add(item);
        }
        _lvAlternatives.EndUpdate();
    }

    private void OnHistorySelectionChanged(object? sender, EventArgs e)
    {
        if (_lvHistory.SelectedItems.Count == 0)
            return;

        if (_lvHistory.SelectedItems[0].Tag is CeviriSonucu secilen)
        {
            SelectLanguageByCode(_cmbSourceLang, secilen.KaynakDilKodu);
            SelectLanguageByCode(_cmbTargetLang, secilen.HedefDilKodu);
            _rtbSource.Text = secilen.KaynakMetin;
            _rtbTarget.Text = secilen.CevrilenMetin;
            PopulateAlternatives(secilen.Alternatifler);
            HideErrorBanner();
        }
    }

    private void OnCopyResultClick(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_rtbTarget.Text))
            return;

        try
        {
            Clipboard.SetText(_rtbTarget.Text);
            SetStatus("● KOPYALANDI", Color.FromArgb(41, 128, 185), "Çeviri metni panoya kopyalandı.");
        }
        catch (Exception ex)
        {
            ShowErrorBanner($"Pano kopyalama hatası: {ex.Message}");
        }
    }

    private void OnSpeakResultClick(object? sender, EventArgs e)
    {
        string text = _rtbTarget.Text.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            MessageBox.Show("Seslendirilecek bir çeviri sonucu bulunmamaktadır.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string targetCode = (_cmbTargetLang.SelectedItem as DilSecenegi)?.Kod ?? "en";
        try
        {
            _seslendirmeServisi.SesliOku(text, targetCode);
        }
        catch (Exception ex)
        {
            ShowErrorBanner($"Sesli okuma hatası: {ex.Message}");
            MessageBox.Show(ex.Message, "Sesli Okuma Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SaveHistoryToFile()
    {
        if (_gecmis.Count == 0)
        {
            MessageBox.Show("Kaydedilecek çeviri geçmişi bulunmamaktadır.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Title = "Çeviri Geçmişini Kaydet",
            Filter = "Metin Dosyası (*.txt)|*.txt|CSV Dosyası (*.csv)|*.csv",
            FileName = $"ceviri_gecmisi_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };

        if (sfd.ShowDialog() != DialogResult.OK)
            return;

        try
        {
            GecmisDosyaServisi.Kaydet(sfd.FileName, _gecmis);
            MessageBox.Show($"Çeviri geçmişi kaydedildi:\n{sfd.FileName}", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Kaydetme hatası:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ClearHistory()
    {
        _gecmis.Clear();
        _lvHistory.Items.Clear();
    }

    private void UpdateCharCount()
    {
        int len = _rtbSource.Text.Length;
        _lblCharCount.Text = $"{len} / 500 karakter";
        _lblCharCount.ForeColor = len > 500 ? Color.FromArgb(192, 57, 43) : Color.FromArgb(100, 112, 128);
    }

    private void SetBusy(bool busy, string? message)
    {
        _btnTranslate.Enabled = !busy;
        _btnSwap.Enabled = !busy;
        _cmbSourceLang.Enabled = !busy;
        _cmbTargetLang.Enabled = !busy;
        _btnCancel.Enabled = busy;
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;

        if (busy && message != null)
        {
            SetStatus("● ÇEVRİLİYOR...", Color.FromArgb(243, 156, 18), message);
        }
    }

    private void SetStatus(string badgeText, Color badgeColor, string detail)
    {
        _lblStatusBadge.Text = badgeText;
        _lblStatusBadge.BackColor = badgeColor;
        _lblStatusInfo.Text = detail;
    }

    private void ShowErrorBanner(string message)
    {
        _lblErrorText.Text = message;
        _pnlErrorBanner.Visible = true;
    }

    private void HideErrorBanner()
    {
        _pnlErrorBanner.Visible = false;
        _lblErrorText.Text = string.Empty;
    }

    private void SafeInvoke(Action action)
    {
        if (IsDisposed) return;
        if (InvokeRequired) BeginInvoke(action);
        else action();
    }

    /// <summary>
    /// README dokümantasyonu için başarılı çeviri + sözlük önerileri ve çevrimdışı hata durumundan ekran görüntüleri üretir.
    /// </summary>
    public void CaptureScreenshots(string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        Show();

        // 1. Başarılı çok dilli çeviri, sözlük alternatifleri ve geçmiş görünümü
        var g1 = new CeviriSonucu
        {
            KaynakMetin = "Merhaba dünya, nasılsın?",
            CevrilenMetin = "Hello world, how are you?",
            KaynakDilKodu = "tr",
            HedefDilKodu = "en",
            KaynakDilAdi = "Türkçe",
            HedefDilAdi = "İngilizce",
            Zaman = DateTime.Now.AddMinutes(-3),
            Basarili = true,
            Alternatifler = new List<SozlukOnerisi>
            {
                new("Merhaba dünya, nasılsın?", "Hello world, how are you?", 1.0)
            }
        };
        var g2 = new CeviriSonucu
        {
            KaynakMetin = "Yapay zeka ve yazılım mühendisliği",
            CevrilenMetin = "Künstliche Intelligenz und Softwaretechnik",
            KaynakDilKodu = "tr",
            HedefDilKodu = "de",
            KaynakDilAdi = "Türkçe",
            HedefDilAdi = "Almanca",
            Zaman = DateTime.Now.AddMinutes(-1),
            Basarili = true,
            Alternatifler = new List<SozlukOnerisi>
            {
                new("Yapay zeka ve yazılım mühendisliği", "Künstliche Intelligenz und Softwaretechnik", 0.96)
            }
        };
        var g3 = new CeviriSonucu
        {
            KaynakMetin = "Nesne tabanlı programlama dersi kapsamında çok dilli çeviri uygulaması geliştiriyoruz.",
            CevrilenMetin = "We are developing a multilingual translation application as part of the object-oriented programming course.",
            KaynakDilKodu = "tr",
            HedefDilKodu = "en",
            KaynakDilAdi = "Türkçe",
            HedefDilAdi = "İngilizce",
            Zaman = DateTime.Now,
            Basarili = true,
            Alternatifler = new List<SozlukOnerisi>
            {
                new("Nesne tabanlı programlama", "Object-oriented programming", 0.99),
                new("çok dilli çeviri uygulaması", "multilingual translation application", 0.95),
                new("çeviri uygulaması geliştiriyoruz", "we are developing a translation app", 0.89),
                new("ders kapsamında", "as part of the course", 0.84)
            }
        };

        ApplyTranslationResult(g1, addToHistory: true);
        ApplyTranslationResult(g2, addToHistory: true);
        SelectLanguageByCode(_cmbSourceLang, "tr");
        SelectLanguageByCode(_cmbTargetLang, "en");
        _rtbSource.Text = g3.KaynakMetin;
        ApplyTranslationResult(g3, addToHistory: true);

        Application.DoEvents();
        SaveFormBitmap(Path.Combine(outputDir, "translation_success.png"));

        // 2. Çevrimdışı / ağ hatası durumu (gerçek HttpClient hata yakalama testi ile)
        SelectLanguageByCode(_cmbSourceLang, "en");
        SelectLanguageByCode(_cmbTargetLang, "tr");
        _rtbSource.Text = "Asynchronous network error handling test.";
        _rtbTarget.Clear();
        _lvAlternatives.Items.Clear();

        var offlineResult = _ceviriServisi
            .CevirAsync(_rtbSource.Text, _diller[1], _diller[0])
            .GetAwaiter()
            .GetResult();

        if (offlineResult.Basarili)
        {
            // İnternet açıksa yine de çevrimdışı hata görünümünü göstermek için simüle edilmiş ağ hatası sonucu
            offlineResult = new CeviriSonucu
            {
                KaynakMetin = _rtbSource.Text,
                KaynakDilKodu = "en",
                HedefDilKodu = "tr",
                KaynakDilAdi = "İngilizce",
                HedefDilAdi = "Türkçe",
                Basarili = false,
                HataMesaji = "İnternet bağlantısı yok veya çeviri sunucusuna erişilemiyor. Lütfen ağ bağlantınızı kontrol edip tekrar deneyin."
            };
        }

        ApplyTranslationResult(offlineResult, addToHistory: false);
        Application.DoEvents();
        SaveFormBitmap(Path.Combine(outputDir, "offline_error.png"));

        Close();
    }

    private void SaveFormBitmap(string path)
    {
        using var bmp = new Bitmap(Width, Height);
        DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
        bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _activeRequestCts?.Cancel();
        _activeRequestCts?.Dispose();
        _ceviriServisi.Dispose();
        _seslendirmeServisi.Dispose();
        base.OnFormClosing(e);
    }
}
