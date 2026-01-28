// Copyright (c) 2025 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System.Threading.Tasks;
using Com.Reseul.UnityOIDC.OAuth;
using Com.Reseul.UnityOIDC.Storage;
using NUnit.Framework;

namespace Com.Reseul.UnityOIDC.Tests.Editor
{
    [TestFixture]
    public class TokenStorageTests
    {
        private InMemoryTokenStorage storage;

        [SetUp]
        public void SetUp()
        {
            storage = new InMemoryTokenStorage();
        }

        [Test]
        public async Task SaveTokenAsync_SavesToken()
        {
            // Arrange
            var token = OAuthTokenResponse.Success("test_token", 3600, "refresh_token");

            // Act
            var result = await storage.SaveTokenAsync(token);

            // Assert
            Assert.IsTrue(result);
            Assert.IsTrue(await storage.HasTokenAsync());
        }

        [Test]
        public async Task LoadTokenAsync_WithSavedToken_ReturnsToken()
        {
            // Arrange
            var originalToken = OAuthTokenResponse.Success("test_token", 3600, "refresh_token");
            await storage.SaveTokenAsync(originalToken);

            // Act
            var loadedToken = await storage.LoadTokenAsync();

            // Assert
            Assert.IsNotNull(loadedToken);
            Assert.AreEqual("test_token", loadedToken.access_token);
            Assert.AreEqual("refresh_token", loadedToken.refresh_token);
            Assert.AreEqual(3600, loadedToken.expires_in);
        }

        [Test]
        public async Task LoadTokenAsync_WithNoToken_ReturnsNull()
        {
            // Act
            var token = await storage.LoadTokenAsync();

            // Assert
            Assert.IsNull(token);
        }

        [Test]
        public async Task ClearTokenAsync_RemovesToken()
        {
            // Arrange
            var token = OAuthTokenResponse.Success("test_token", 3600);
            await storage.SaveTokenAsync(token);

            // Act
            var clearResult = await storage.ClearTokenAsync();
            var loadedToken = await storage.LoadTokenAsync();

            // Assert
            Assert.IsTrue(clearResult);
            Assert.IsNull(loadedToken);
            Assert.IsFalse(await storage.HasTokenAsync());
        }

        [Test]
        public async Task HasTokenAsync_WithToken_ReturnsTrue()
        {
            // Arrange
            var token = OAuthTokenResponse.Success("test_token", 3600);
            await storage.SaveTokenAsync(token);

            // Act & Assert
            Assert.IsTrue(await storage.HasTokenAsync());
        }

        [Test]
        public async Task HasTokenAsync_WithoutToken_ReturnsFalse()
        {
            // Act & Assert
            Assert.IsFalse(await storage.HasTokenAsync());
        }

        [Test]
        public async Task SaveTokenAsync_OverwritesExistingToken()
        {
            // Arrange
            var token1 = OAuthTokenResponse.Success("token1", 3600);
            var token2 = OAuthTokenResponse.Success("token2", 7200);
            await storage.SaveTokenAsync(token1);

            // Act
            await storage.SaveTokenAsync(token2);
            var loadedToken = await storage.LoadTokenAsync();

            // Assert
            Assert.AreEqual("token2", loadedToken.access_token);
            Assert.AreEqual(7200, loadedToken.expires_in);
        }

        [Test]
        public async Task SaveTokenAsync_WithNullToken_ReturnsFalse()
        {
            // Act
            var result = await storage.SaveTokenAsync(null);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task Token_PreservesReceivedAt()
        {
            // Arrange
            var originalToken = OAuthTokenResponse.Success("test_token", 3600);
            originalToken.MarkAsReceived();
            var originalReceivedAt = originalToken.ReceivedAt;
            await storage.SaveTokenAsync(originalToken);

            // Act
            var loadedToken = await storage.LoadTokenAsync();

            // Assert
            Assert.AreEqual(originalReceivedAt, loadedToken.ReceivedAt);
        }
    }

    /// <summary>
    ///     In-memory token storage for testing purposes
    /// </summary>
    public class InMemoryTokenStorage : ITokenStorage
    {
        private OAuthTokenResponse storedToken;

        public Task<bool> SaveTokenAsync(OAuthTokenResponse token)
        {
            if (token == null)
            {
                return Task.FromResult(false);
            }

            storedToken = token;
            return Task.FromResult(true);
        }

        public Task<OAuthTokenResponse> LoadTokenAsync()
        {
            return Task.FromResult(storedToken);
        }

        public Task<bool> ClearTokenAsync()
        {
            storedToken = null;
            return Task.FromResult(true);
        }

        public Task<bool> HasTokenAsync()
        {
            return Task.FromResult(storedToken != null);
        }
    }
}
