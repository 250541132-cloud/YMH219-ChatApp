# YMH219-ChatApp

TCP/IP üzerinden çalışan, sunucu ve istemciden oluşan bir sohbet uygulaması. Nesne Tabanlı Programlama (YMH 219) dersi uygulama ödevidir.

## Kullanılan Teknolojiler

- C#
- .NET (Windows Forms)
- `System.Net.Sockets` (TcpListener, TcpClient)
- StreamReader / StreamWriter
- async / await
- Visual Studio
- Git / GitHub

## Kurulum ve Çalıştırma

1. Depoyu klonlayın:

   ```
   git clone https://github.com/250541132-cloud/YMH219-ChatApp.git
   ```

2. `YMH219-ChatApp.slnx` (veya `.sln`) dosyasını Visual Studio ile açın.
3. Çözüm Gezgini'nde **ChatServer** projesine sağ tıklayıp **Hata Ayıkla > Yeni örnek başlat** deyin ve **Sunucuyu Başlat** düğmesine basın (varsayılan port: 5000).
4. Aynı şekilde **ChatClient** projesini bir veya daha fazla kez başlatın.
5. Kullanıcı adını yazıp **Bağlan** düğmesine basın. Aynı bilgisayarda IP olarak `127.0.0.1`, aynı ağdaki başka bir bilgisayarda sunucunun IP adresi kullanılır.

Gereksinim: Windows ve .NET SDK. Windows Güvenlik Duvarı uyarısı çıkarsa sunucu için erişime izin verin.

## Temel Özellikler

- Sunucu `TcpListener` ile bağlantıları kabul eder, birden fazla istemci aynı odada sohbet edebilir
- İstemci kullanıcı adıyla bağlanır
- Gönderilen ve alınan mesajlar saat bilgisiyle listelenir
- Bağlan, Mesaj Gönder ve Bağlantıyı Kes işlevleri
- Bağlantı hataları uygulamayı kapatmadan kullanıcıya bildirilir
- Sunucu tarafında bağlı istemcilerin kullanıcı adı, adres ve bağlanma saati listelenir
- Sohbete katılma ve ayrılma bildirimleri
- Nesne tabanlı yapı: `ChatMessage`, `ClientHandler`, `ChatServerCore` (sunucu), `ChatConnection` (istemci), `Form1` (arayüzler)

## Ekran Görüntüleri

### Sunucu

![Sunucu](screenshots/sunucu.png)

### İstemci

![İstemci](screenshots/istemci.png)

## Bilinen Sınırlamalar / Geliştirme Notları

- Mesajlar şifrelenmez, yalnızca ders amaçlı yerel ağ kullanımı içindir.
- Özel mesaj ve mesaj geçmişini dosyaya kaydetme henüz yoktur.
- Aynı kullanıcı adıyla birden fazla bağlantı engellenmemiştir.

## Öğrenci

Esmanur Ulu - 250541132
