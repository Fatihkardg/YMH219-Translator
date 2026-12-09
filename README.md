# YMH219-Translator

## Proje Adı ve Kısa Açıklama
**Çok Dilli Sözlük ve Çeviri Uygulaması (API)**, Nesne Tabanlı Programlama (YMH 219) dersi kapsamında C#, Windows Forms, `HttpClient`, `async/await` ve `System.Text.Json` kullanılarak geliştirilmiş bir masaüstü çeviri ve sözlük uygulamasıdır. Uygulama, ücretsiz ve API anahtarı gerektirmeyen **MyMemory Translation API** servisine asenkron istek göndererek arayüzü bloklamadan çeviri ve alternatif sözlük eşleşmeleri sunar.

## Kullanılan Teknoloji / NuGet Paketleri
- **Dil:** C#
- **Platform:** .NET 10 (`net10.0-windows`) / Windows Forms
- **Web API & JSON:** `System.Net.Http.HttpClient`, `async/await`, `CancellationToken`, `System.Text.Json` (`JsonDocument`)
- **Çeviri Servisi Tercihi:** **MyMemory Translated API** (`https://api.mymemory.translated.net/get`) — ücretsizdir ve **API anahtarı gerektirmez** (herhangi bir gizli anahtar koda gömülmemiştir; `.gitignore` içinde yerel gizli ayar dosyaları da ayrıca dışlanmıştır).
- **NuGet Paketi:** `System.Speech` (`9.0.0`) — çevrilen metni sesli okutma (Text-to-Speech) özelliği için.

## Kurulum ve Çalıştırma Adımları
1. Depoyu bilgisayarınıza klonlayın:
   ```bash
   git clone https://github.com/Fatihkardg/YMH219-Translator.git
   cd YMH219-Translator
   ```
2. **Visual Studio ile:** `YMH219-Translator.sln` dosyasını açın, NuGet paketlerinin geri yüklenmesini bekleyin ve `F5` ile çalıştırın.
3. **Komut satırı (.NET CLI) ile:**
   ```bash
   dotnet restore
   dotnet build
   dotnet run
   ```
4. Kaynak ve hedef dili seçin (veya üstteki **Hızlı Dil Çiftleri** menüsünü kullanın), metninizi yazın ve **Çevir** (`Ctrl+Enter`) butonuna tıklayın.

## Uygulamanın Temel Özellikleri
- **Kapsüllenmiş Çeviri Servisi (`CeviriServisi`):** Tüm HTTP çağrıları, URL kodlama, zaman aşımı (12 sn), iptal (`CancellationToken`) ve `System.Text.Json` yanıt çözümleme işlemleri arayüzden bağımsız `Services/CeviriServisi.cs` sınıfında kapsüllenmiştir.
- **Asenkron Çalışma (Donmayan Arayüz):** API isteği sürerken form donmaz, üst çubukta `ÇEVRİLİYOR...` durumu gösterilir ve istenirse **İptal** butonuyla istek kesilebilir.
- **Sözlük / Alternatif Çeviri Önerileri:** MyMemory JSON yanıtındaki `matches[]` dizisi çözümlenerek eşleşme oranlarıyla birlikte alternatif sözlük çevirileri listelenir.
- **Hazır Dil Listesi ve Hızlı Menü (İsteğe Bağlı Geliştirme):** 14 farklı dil (`DilSecenegi`), **⇄ Değiştir** (dil ve metin takası) butonu ve üst menüde tek tıkla seçilebilen hazır dil çiftleri.
- **Çeviri Geçmişi ve Dosyaya Kaydetme (İsteğe Bağlı Geliştirme):** Yapılan tüm çeviriler zaman damgasıyla geçmiş tablosunda saklanır, satıra tıklandığında tekrar görüntülenebilir ve `.txt` veya `.csv` olarak kaydedilebilir (`GecmisDosyaServisi`).
- **Çevrilen Metni Sesli Okutma (İsteğe Bağlı Geliştirme):** `SeslendirmeServisi` (`System.Speech`) aracılığıyla çeviri sonucu hedef dile uygun yüklü ses ile seslendirilebilir.
- **Ağ ve Çevrimdışı Hata Yönetimi:** İnternet bağlantısı olmadığında, zaman aşımında, boş metin veya aynı dil çifti girildiğinde uygulama kapanmadan üst uyarı bandında anlaşılır hata mesajı gösterir.

## Ekran Görüntüleri

### Çok Dilli Çeviri, Sözlük Önerileri ve Çeviri Geçmişi
![Çeviri ve Sözlük Görünümü](screenshots/translation_success.png)

### Çevrimdışı / Ağ Bağlantısı Hatası Durumu
![Çevrimdışı Hata Yönetimi](screenshots/offline_error.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- Uygulama canlı çeviri için aktif internet bağlantısı gerektirir.
- MyMemory API'nin ücretsiz/anahtarsız kullanımında tek istekte en fazla 500 karakter ve günlük belirli bir kelime kotası bulunmaktadır.
- Sesli okuma kalitesi, Windows işletim sisteminde yüklü yerel TTS ses paketlerine bağlıdır.

## Öğrenci Bilgileri
- **Adı Soyadı:** Fatih Karadağ
- **Öğrenci Numarası:** 235541040
