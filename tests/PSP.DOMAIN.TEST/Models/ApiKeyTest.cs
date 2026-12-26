using PSP.DOMAIN.Exceptions;
using PSP.DOMAIN.Models;

namespace PSP.DOMAIN.TEST.Models
{
    public class ApiKeyTest
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 17, 9, 0, 0, TimeSpan.Zero);

        [Fact]
        public void Generate_PlainKey_StartsWithPrefix()
        {
            var (apiKey, plainKey) = ApiKey.Generate(Guid.NewGuid(), Now);

            Assert.StartsWith("sk_test_", plainKey);
        }

        [Fact]
        public void Generate_TwoCalls_ProduceDifferentKeys()
        {
            var merchantId = Guid.NewGuid();
            var (_, plainKey) = ApiKey.Generate(merchantId, Now);
            var (_, plainKey2) = ApiKey.Generate(merchantId, Now);

            Assert.NotEqual(plainKey, plainKey2);
        }

        [Fact]
        public void Generate_KeyHash_DoesNotContainPlainKey()
        {
            var (apiKey, plainKey) = ApiKey.Generate(Guid.NewGuid(), Now);

            Assert.NotEqual(plainKey, apiKey.KeyHash);

            Assert.DoesNotContain(plainKey, apiKey.KeyHash);
        }

        [Fact]
        public void Generate_Prefix_IsFirst12CharsOfKey()
        {
            var (apiKey, plainKey) = ApiKey.Generate(Guid.NewGuid(), Now);

            Assert.Equal(plainKey.Substring(0, 12), apiKey.Prefix);
        }

        [Fact]
        public void Verify_CorrectKey_ReturnsTrue()
        {
            var (apiKey, plainKey) = ApiKey.Generate(Guid.NewGuid(), Now);

            var result = apiKey.Verify(plainKey);

            Assert.True(result);
        }

        [Fact]
        public void Verify_WrongKey_ReturnsFalse()
        {
            var (apiKey, _) = ApiKey.Generate(Guid.NewGuid(), Now);
            var (_, otherKey) = ApiKey.Generate(Guid.NewGuid(), Now);

            var result = apiKey.Verify(otherKey);

            Assert.False(result);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Verify_EmptyKey_ReturnsFalse(string? candidateKey)
        {
            var (apiKey, _) = ApiKey.Generate(Guid.NewGuid(), Now);

            var result = apiKey.Verify(candidateKey);

            Assert.False(result);
        }


        [Fact]
        public void Revoke_ActiveKey_SetsRevokedAt()
        {
            var (apiKey, _) = ApiKey.Generate(Guid.NewGuid(), Now);

            apiKey.Revoke(Now);

            Assert.Equal(Now, apiKey.RevokedAt);

        }

        [Fact]
        public void Verify_RevokedKey_ReturnsFalse()
        {
            var (apiKey, plainKey) = ApiKey.Generate(Guid.NewGuid(), Now);

            apiKey.Revoke(Now);

            var result = apiKey.Verify(plainKey);

            Assert.False(result);
        }

        [Fact]
        public void Revoke_AlreadyRevoked_Throws()
        {
            var (apiKey, _) = ApiKey.Generate(Guid.NewGuid(), Now);

            apiKey.Revoke(Now);

            var ex = Assert.Throws<DomainConflictException>(() => apiKey.Revoke(Now));
            Assert.Equal(DomainErrorCodes.ApiKeyAlreadyRevoked, ex.Code);
        }

        [Theory]
        [InlineData("+")]
        [InlineData("/")]
        [InlineData("=")]
        public void Generate_PlainKey_IsUrlSafe(string forbiddenChar)
        {
            var (_, plainKey) = ApiKey.Generate(Guid.NewGuid(), Now);

            Assert.DoesNotContain(forbiddenChar, plainKey);
        }
    }
}
