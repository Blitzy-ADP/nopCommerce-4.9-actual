using FluentAssertions;
using Nop.Core.Domain.Security;
using Nop.Services.Configuration;
using Nop.Services.Security;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Security;

[TestFixture]
public class EncryptionServiceTests : ServiceTest
{
    private IEncryptionService _encryptionService;
    private SecuritySettings _securitySettings;
    private ISettingService _settingService;
    private string _defaultEncryptionKey;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _securitySettings = GetService<SecuritySettings>();
        _settingService = GetService<ISettingService>();

        _defaultEncryptionKey = _securitySettings.EncryptionKey;
        _securitySettings.EncryptionKey = "273ece6f97dd844d";
        await _settingService.SaveSettingAsync(_securitySettings);

        _encryptionService = GetService<IEncryptionService>();
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        _securitySettings.EncryptionKey = _defaultEncryptionKey;
        await _settingService.SaveSettingAsync(_securitySettings);
    }

    [Test]
    public void CanHashSha1()
    {
        var password = "MyLittleSecret";
        var saltKey = "salt1";
        var hashedPassword = _encryptionService.CreatePasswordHash(password, saltKey, "SHA1");
        hashedPassword.Should().Be("A07A9638CCE93E48E3F26B37EF7BDF979B8124D6");
    }

    [Test]
    public void CanHashSha512()
    {
        var password = "MyLittleSecret";
        var saltKey = "salt1";
        var hashedPassword = _encryptionService.CreatePasswordHash(password, saltKey, "SHA512");
        hashedPassword.Should().Be("4506D65FDB6F3A8CF97278AB7C5C62DEC35EADD474BE1E6243776691D56E1B27F71C1D9085B26BD7513BED89822204D6B8FCBD6E665D46558C48F56D21B2A293");
    }

    [Test]
    public void CanEncryptAndDecrypt()
    {
        var password = "MyLittleSecret";
        var encryptedPassword = _encryptionService.EncryptText(password);
        var decryptedPassword = _encryptionService.DecryptText(encryptedPassword);
        decryptedPassword.Should().Be(password);
    }

    private async Task RunWithAlgorithmAsync(bool useAes, Action<IEncryptionService> test)
    {
        var useAesEncryptionAlgorithm = _securitySettings.UseAesEncryptionAlgorithm;

        try
        {
            _securitySettings.UseAesEncryptionAlgorithm = useAes;
            await _settingService.SaveSettingAsync(_securitySettings);

            test(GetService<IEncryptionService>());
        }
        finally
        {
            _securitySettings.UseAesEncryptionAlgorithm = useAesEncryptionAlgorithm;
            await _settingService.SaveSettingAsync(_securitySettings);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task EncryptAndDecryptReturnEmptyAndNullTextUnchanged(bool useAes)
    {
        await RunWithAlgorithmAsync(useAes, encryptionService =>
        {
            encryptionService.EncryptText(string.Empty).Should().BeEmpty();
            encryptionService.DecryptText(string.Empty).Should().BeEmpty();
            encryptionService.EncryptText(null).Should().BeNull();
            encryptionService.DecryptText(null).Should().BeNull();
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task CanEncryptAndDecryptUnicodeAndEmojiText(bool useAes)
    {
        var text = "Ünïcödé ✓ 東京 Ελληνικά 😀👍🏽👨\u200D👩\u200D👧 🔐";

        await RunWithAlgorithmAsync(useAes, encryptionService =>
        {
            var encryptedText = encryptionService.EncryptText(text);

            encryptedText.Should().NotBe(text);
            encryptionService.DecryptText(encryptedText).Should().Be(text);
        });
    }

    [TestCase(true, 26688)]
    [TestCase(false, 26680)]
    public async Task CanEncryptAndDecryptTenThousandCharacterText(bool useAes, int expectedCipherTextLength)
    {
        var text = string.Concat(Enumerable.Repeat("0123456789", 1000));

        await RunWithAlgorithmAsync(useAes, encryptionService =>
        {
            var encryptedText = encryptionService.EncryptText(text);

            encryptedText.Should().HaveLength(expectedCipherTextLength);
            encryptionService.DecryptText(encryptedText).Should().HaveLength(10000).And.Be(text);
        });
    }

    [TestCase(true, "9f2c7a41d06e5b83", "l73DF7SK+hCCSVerq28Zxe5tO4Hzt8chX1t6AgGeGmfyvGfXQrNZb53WMmJDYrdt0bBeLDdl3WH4gHbdlKm0bUOZ/irc1MYMkTIoMucnozU=")]
    [TestCase(false, "9f2c7a41d06e5b83", "ofMoayxFkRC1pCaHoM3jaO83l2M6b6Tbg+epc5Mg6k8dh2X8xGWp1QgUNh5s/IxC7mY8RIlqo7dpVpOOTkt/GNCQGz+Wv9+V2WWQKngUlko=")]
    [TestCase(true, "", "iSeqwcIqdWz4BwNVSo5ggXFYs2EXLM23iIfmDkUOpZnv65JOImHbBT5o7bj2ZSfNJVoc5/OuLG0RE/ZqmlK8kQCXuG+O9prz2HtlYV66abw=")]
    [TestCase(false, "", "lHtaFlKRc8ihc2T75wrM8JVnEwrR/zLo7oFwlSWyZ3BByIuPFapb3To6F1y4h4hLWciXQ3CGIW9V6IRrnwH2R2cO4T752Uib4JnsDN5L3rM=")]
    [TestCase(true, null, "iSeqwcIqdWz4BwNVSo5ggXFYs2EXLM23iIfmDkUOpZnv65JOImHbBT5o7bj2ZSfNJVoc5/OuLG0RE/ZqmlK8kQCXuG+O9prz2HtlYV66abw=")]
    [TestCase(false, null, "lHtaFlKRc8ihc2T75wrM8JVnEwrR/zLo7oFwlSWyZ3BByIuPFapb3To6F1y4h4hLWciXQ3CGIW9V6IRrnwH2R2cO4T752Uib4JnsDN5L3rM=")]
    [TestCase(true, "9f2c7a41d06e5b83ZZZZZZZZ", "PR+Fam6WO1jKuaTZPSszafAA+fNqZEqnXmiTnSe20cDosA8sxV9+ygaLPJq1RCO89KpBqeHvFWHEJuMMy7xBymOGpKsLe6spbBGjgLKXy7I=")]
    [TestCase(false, "9f2c7a41d06e5b83ZZZZZZZZ", "vub0qU84hquvY3NQp17K15LmjRSoMYrNrxOnUphvwtvLgiUinT/FuX7gt1f4xCE8Zyz7wUfFGSLhj4A41uJ+GXqZaruvFVUMSQq69RD5bwk=")]
    [TestCase(true, "9f2c7a41d06e5b83AAAAAAAAc4e8a1f07b3d9265", "Y02IJ1VltrkrKauU2BUUWwn4dhO8fI879Rl6ZcMCZxqA1oNQNdE7+0f5zm/AWcviHqgVj7DdM7FFIlMIIPDQsbQq31WH0cdqn9AJc1u3bOs=")]
    [TestCase(true, "9f2c7a41d06e5b83BBBBBBBBc4e8a1f07b3d9265", "Y02IJ1VltrkrKauU2BUUWwn4dhO8fI879Rl6ZcMCZxqA1oNQNdE7+0f5zm/AWcviHqgVj7DdM7FFIlMIIPDQsbQq31WH0cdqn9AJc1u3bOs=")]
    [TestCase(true, "9f2c7a41d06e5b83AAAAAAAAc4e8a1f07b3d9266", "yeKlemdC3AL0rjsY15OYdZebUi3QLNmtJyBwDUE1BWqdUERYPVXYEx3F+2EvCjCqeZPacOhq17FkvKQUa//BM3OXn+EZ3qZNLFyGI2Qqq9U=")]
    [TestCase(false, "9f2c7a41d06e5b83AAAAAAAAc4e8a1f07b3d9265", "x9xpNLsCSExbB1yEh4RfzFP3rGYwG0/MO+hAggMEPl+fKtuBojwrVJk34hsvcaTme8yYwOZNO+6fiejjzTuP9Y/GTYwuzd2/kyLrE9UbFGs=")]
    [TestCase(false, "9f2c7a41d06e5b83BBBBBBBBc4e8a1f07b3d9265", "x9xpNLsCSExbB1yEh4RfzFP3rGYwG0/MO+hAggMEPl+fKtuBojwrVJk34hsvcaTme8yYwOZNO+6fiejjzTuP9Y/GTYwuzd2/kyLrE9UbFGs=")]
    [TestCase(false, "9f2c7a41d06e5b83AAAAAAAAc4e8a1f07b3d9266", "XDIWKKMX4uSq1QQ3sqRI7D8za54CgH4mjTA4J1WcwxoGsrUzuHVrTL9d08GFZEx5lEaIdCE5aYEoTYzhQP+KukiQNxP0a2qsIVBT1ZB5Shk=")]
    [TestCase(true, "é f2c7a41d06e5b8", "iG0KIvlcX11+fAGZlwKCnhAoKFZk5NzLI7xz7731/LuIq9qWAavA4kAkiut6DowYCPoXfUMIBHLFd+edK4NRNWiTTwz+9g3wVj1a1rrdv6I=")]
    [TestCase(false, "é f2c7a41d06e5b8", "t9UM8rKecWDSAAC3VHSaPy/SnQp3i/IdbQg6n83r6uxq8k+FynMXGQUqr3KMiq+DoZHjIhTauXeG7TG4n9SRJgmXGi+GH1+EMOSsicK//dU=")]
    [TestCase(true, "1234567812345678", "9wtZjcFa4a0WBB7K7xbCr6cVf8pkuH94yA9eFmHHGkSPAD7BCZ64xjzkiUUYU4VgwkUi5kq7qwWdDBR0lXzojywsroAdNwipsb01h6+UbyQ=")]
    public async Task CanDecryptAndReproduceNet9CipherText(bool useAes, string encryptionKey, string cipherText)
    {
        var text = "Cross-runtime continuity: Grüße, 東京, 🔐";

        await RunWithAlgorithmAsync(useAes, encryptionService =>
        {
            encryptionService.DecryptText(cipherText, encryptionKey).Should().Be(text);
            encryptionService.EncryptText(text, encryptionKey).Should().Be(cipherText);
        });
    }

    [TestCase(true, "l73DF7SK+hCCSVerq28Zxe5tO4Hzt8chX1t6AgGeGmfyvGfXQrNZb53WMmJDYrdt0bBeLDdl3WH4gHbdlKm0bUOZ/irc1MYMkTIoMucnozU=", "0123456789abcdef", "Padding is invalid and cannot be removed.")]
    [TestCase(false, "ofMoayxFkRC1pCaHoM3jaO83l2M6b6Tbg+epc5Mg6k8dh2X8xGWp1QgUNh5s/IxC7mY8RIlqo7dpVpOOTkt/GNCQGz+Wv9+V2WWQKngUlko=", "0123456789abcdef", "Padding is invalid and cannot be removed.")]
    [TestCase(true, "ofMoayxFkRC1pCaHoM3jaO83l2M6b6Tbg+epc5Mg6k8dh2X8xGWp1QgUNh5s/IxC7mY8RIlqo7dpVpOOTkt/GNCQGz+Wv9+V2WWQKngUlko=", "9f2c7a41d06e5b83", "Padding is invalid and cannot be removed.")]
    [TestCase(false, "l73DF7SK+hCCSVerq28Zxe5tO4Hzt8chX1t6AgGeGmfyvGfXQrNZb53WMmJDYrdt0bBeLDdl3WH4gHbdlKm0bUOZ/irc1MYMkTIoMucnozU=", "9f2c7a41d06e5b83", "Padding is invalid and cannot be removed.")]
    [TestCase(true, "l73DF7SK+hCCSVerq28Zxe5tO4Hzt8chX1t6AgGeGmfyvGfXQrNZb53WMmJDYrdt0bBeLDdl3WH4gHbdlKm0bUOZ/irc1MYMkTIoMucn", "9f2c7a41d06e5b83", "The input data is not a complete block.")]
    [TestCase(false, "ofMoayxFkRC1pCaHoM3jaO83l2M6b6Tbg+epc5Mg6k8dh2X8xGWp1QgUNh5s/IxC7mY8RIlqo7dpVpOOTkt/GNCQGz+Wv9+V2WWQKngU", "9f2c7a41d06e5b83", "The input data is not a complete block.")]
    public async Task DecryptTextOfMismatchedCipherTextThrowsCryptographicException(bool useAes, string cipherText, string encryptionKey, string expectedMessage)
    {
        await RunWithAlgorithmAsync(useAes, encryptionService =>
        {
            var decrypt = () => encryptionService.DecryptText(cipherText, encryptionKey);

            decrypt.Should().ThrowExactly<System.Security.Cryptography.CryptographicException>().WithMessage(expectedMessage);
        });
    }

    [TestCase(true, "not*base64!")]
    [TestCase(false, "not*base64!")]
    [TestCase(true, "abc")]
    [TestCase(false, "abc")]
    public async Task DecryptTextOfNonBase64InputThrowsFormatException(bool useAes, string cipherText)
    {
        await RunWithAlgorithmAsync(useAes, encryptionService =>
        {
            var decrypt = () => encryptionService.DecryptText(cipherText, "9f2c7a41d06e5b83");

            decrypt.Should().ThrowExactly<FormatException>().WithMessage("The input is not a valid Base-64 string as it contains a non-base 64 character, more than two padding characters, or an illegal character among the padding characters.");
        });
    }

    [TestCase(true, "k")]
    [TestCase(false, "k")]
    [TestCase(true, "0123456789abcde")]
    [TestCase(false, "0123456789abcde")]
    public async Task EncryptAndDecryptTextWithKeyShorterThanSixteenCharactersThrowArgumentOutOfRangeException(bool useAes, string encryptionKey)
    {
        await RunWithAlgorithmAsync(useAes, encryptionService =>
        {
            var encrypt = () => encryptionService.EncryptText("x", encryptionKey);
            var decrypt = () => encryptionService.DecryptText("R6dKRjzK3NAZBRGIELGHOA==", encryptionKey);

            encrypt.Should().ThrowExactly<ArgumentOutOfRangeException>().WithParameterName("length");
            decrypt.Should().ThrowExactly<ArgumentOutOfRangeException>().WithParameterName("length");
        });
    }

    [Test]
    public async Task EncryptTextWithRepeatedHalvesKeyThrowsCryptographicExceptionWithTripleDes()
    {
        await RunWithAlgorithmAsync(false, encryptionService =>
        {
            var encrypt = () => encryptionService.EncryptText("x", "1234567812345678");

            encrypt.Should().ThrowExactly<System.Security.Cryptography.CryptographicException>().WithMessage("Specified key is a known weak key for 'TripleDES' and cannot be used.");
        });
    }

    [TestCase("Edge-Case_Pa55word", "q1Zk3/Q=", "MD5", "9911FBA114DFB9A6F5DB3CC540418CD6")]
    [TestCase("Edge-Case_Pa55word", "q1Zk3/Q=", "SHA1", "511129C5C9108A1EE47294FC94C742478275C5F7")]
    [TestCase("Edge-Case_Pa55word", "q1Zk3/Q=", "SHA256", "1AEC6DDC7FAB2AAFD40C1FD1A8F4BE5EB4FBCD67FDE97C0C00820D8151F0C214")]
    [TestCase("Edge-Case_Pa55word", "q1Zk3/Q=", "SHA384", "E047810C57F85D326422D12BE4C9765173B29BB627AC4FA323947ABD5621BE77E3CF89BB6D41B7E76366668C752BFC4E")]
    [TestCase("Edge-Case_Pa55word", "q1Zk3/Q=", "SHA512", "680F58AB4A1E01A15BA601719DFA0A8400DB02ABA86A89919AA851CADF4E6B0B4B86ECFA81B11573A09C109AE4D9FFC12A5750DC9F7A988525F17F9AB0555DFE")]
    [TestCase("Edge-Case_Pa55word", "q1Zk3/Q=", "sha256", "1AEC6DDC7FAB2AAFD40C1FD1A8F4BE5EB4FBCD67FDE97C0C00820D8151F0C214")]
    [TestCase("Edge-Case_Pa55word", "q1Zk3/Q=", "SHA-256", "1AEC6DDC7FAB2AAFD40C1FD1A8F4BE5EB4FBCD67FDE97C0C00820D8151F0C214")]
    [TestCase("", "q1Zk3/Q=", "SHA512", "653A26C619913EDEDA6D6FF43F4E1E8CD317B30FEDE592298B34A4DDA2C54DC40CF9AF570941DA946D943798E40BA6CDCB2AE82404A308253AFD0739AE337DAE")]
    [TestCase(null, "q1Zk3/Q=", "SHA512", "653A26C619913EDEDA6D6FF43F4E1E8CD317B30FEDE592298B34A4DDA2C54DC40CF9AF570941DA946D943798E40BA6CDCB2AE82404A308253AFD0739AE337DAE")]
    [TestCase("", "", "SHA512", "CF83E1357EEFB8BDF1542850D66D8007D620E4050B5715DC83F4A921D36CE9CE47D0D13C5D85F2B0FF8318D2877EEC2F63B931BD47417A81A538327AF927DA3E")]
    [TestCase("Edge-Case_Pa55word", null, "SHA512", "1BDDE100246B936CBBCA0805719D74C7295EB981860954782CCE2662082613E3803374999F4E7428A63D7B6CB444D59A82618B6910DC7E4230F98E62F38F4B20")]
    [TestCase("P\u00E4ssw\u00F6rd-\u5BC6\u7801-\uD83D\uDD11", "q1Zk3/Q=", "SHA1", "66EEBBFE034C019CB4C91A991067F2568516646F")]
    [TestCase("P\u00E4ssw\u00F6rd-\u5BC6\u7801-\uD83D\uDD11", "q1Zk3/Q=", "SHA512", "93F2526FACC5DDE547F065A666889045C874B7BE740A2ED2DD18275AB2846E385FD81D590ACD6016ABBEF8155C9C22DFD76865F66C6A1397830E8D63D6CE6768")]
    [TestCase("Pa\u0308sswo\u0308rd-\u5BC6\u7801-\uD83D\uDD11", "q1Zk3/Q=", "SHA512", "35D17CC1841DBCFC72124E1DF1CA3ADA9F051B0497CDEA579E5EA7EC912E25502777C7F3456222029CD8A5360A03F7B44A317D69F6C69E6A8CA7F10F090A116C")]
    public void CreatePasswordHashMatchesNet9Hash(string password, string saltKey, string passwordFormat, string expectedHash)
    {
        _encryptionService.CreatePasswordHash(password, saltKey, passwordFormat).Should().Be(expectedHash);
    }

    [TestCase("NotAHashAlgorithm", typeof(ArgumentException), "Unrecognized hash name")]
    [TestCase("SHA3-256", typeof(ArgumentException), "Unrecognized hash name")]
    [TestCase("", typeof(ArgumentException), "The value cannot be an empty string. (Parameter 'hashAlgorithm')")]
    [TestCase(null, typeof(ArgumentNullException), "Value cannot be null. (Parameter 'hashAlgorithm')")]
    public void CreatePasswordHashWithInvalidFormatThrowsArgumentException(string passwordFormat, Type exceptionType, string expectedMessage)
    {
        var createPasswordHash = () => _encryptionService.CreatePasswordHash("Edge-Case_Pa55word", "q1Zk3/Q=", passwordFormat);

        createPasswordHash.Should().Throw<ArgumentException>().WithMessage(expectedMessage).Which.Should().BeOfType(exceptionType);
    }

    [TestCase(0, 0)]
    [TestCase(1, 4)]
    [TestCase(2, 4)]
    [TestCase(3, 4)]
    [TestCase(5, 8)]
    [TestCase(16, 24)]
    [TestCase(1024, 1368)]
    public void CreateSaltKeyReturnsBase64OfRequestedByteCount(int size, int expectedLength)
    {
        var saltKey = _encryptionService.CreateSaltKey(size);

        saltKey.Should().HaveLength(expectedLength);
        Convert.FromBase64String(saltKey).Should().HaveCount(size);
    }

    [Test]
    public void CreateSaltKeyWithNegativeSizeThrowsOverflowException()
    {
        var createSaltKey = () => _encryptionService.CreateSaltKey(-1);

        createSaltKey.Should().ThrowExactly<OverflowException>();
    }

    [TestCase(16)]
    [TestCase(32)]
    [TestCase(64)]
    public void CreateSaltKeyOfAtLeastSixteenBytesReturnsDistinctNonZeroSalts(int size)
    {
        var first = Convert.FromBase64String(_encryptionService.CreateSaltKey(size));
        var second = Convert.FromBase64String(_encryptionService.CreateSaltKey(size));

        first.Should().NotEqual(second);
        first.Should().Contain(b => b != 0);
    }
}