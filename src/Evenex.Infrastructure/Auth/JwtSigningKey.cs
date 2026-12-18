using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;

namespace Evenex.Infrastructure.Auth;

/// <summary>
/// Token'ları imzalayan RSA anahtarını ayarlardan ("Jwt:PrivateKey") okur.
///
/// Neden ayarlardan: anahtar sunucunun "mührü" gibidir. Eskiden her açılışta yeni bir mühür üretiliyordu,
/// bu yüzden API yeniden başlayınca eski mühürlü tüm token'lar geçersiz oluyor ve herkes çıkış yapmış sayılıyordu.
/// Artık mühür bir kere üretilip saklanıyor; her açılışta aynısı kullanılıyor.
///
/// Anahtar koda veya git'e ASLA yazılmaz: ele geçiren kişi kendine "Admin" yazan geçerli bir token imzalayabilir.
/// Geliştirirken user-secrets'ta durur; canlıda sunucunun secret store'undan / ortam değişkeninden gelir.
/// </summary>
public static class JwtSigningKey
{
    private const string ConfigKey = "Jwt:PrivateKey";

    // Ayar eksikse ne yapılacağını hata mesajının içinde söylüyoruz ki projeyi yeni kuran kişi aramak zorunda kalmasın
    private const string HowToCreate =
        "Repo kök klasöründe şu komutla oluşturabilirsiniz: " +
        "dotnet user-secrets set \"Jwt:PrivateKey\" " +
        "\"$(openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -outform DER | base64 -w0)\" " +
        "--project src/Evenex.Api";

    public static RSA Load(IConfiguration configuration)
    {
        var base64 = configuration[ConfigKey];

        // Anahtar yoksa sessizce geçici bir tane üretmiyoruz: o zaman eski sorun fark edilmeden geri gelirdi.
        // Uygulama hiç açılmasın ve sebebi net olsun.
        if (string.IsNullOrWhiteSpace(base64))
            throw new InvalidOperationException($"{ConfigKey} ayarı eksik. {HowToCreate}");

        var rsa = RSA.Create();
        try
        {
            // Anahtar ikili (binary) veridir; ayar dosyasında metin olarak durabilsin diye Base64 ile yazılır.
            // PKCS#8: private key'lerin standart saklama biçimi (openssl'in ürettiği biçim).
            rsa.ImportPkcs8PrivateKey(Convert.FromBase64String(base64), out _);
            return rsa;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            // Yarım kopyalanmış / bozuk anahtar. Anahtarın kendisini mesaja yazmıyoruz, loglara sızmasın.
            rsa.Dispose();
            throw new InvalidOperationException($"{ConfigKey} okunamadı (bozuk veya yanlış biçimde). {HowToCreate}", ex);
        }
    }
}
