// Copyright (c) 2025 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;
using Com.Reseul.UnityOIDC.OAuth;
using NUnit.Framework;
using UnityEngine;

namespace Com.Reseul.UnityOIDC.Tests.Editor
{
    [TestFixture]
    public class OAuthTokenResponseTests
    {
        [Test]
        public void Success_CreatesValidTokenResponse()
        {
            // Arrange & Act
            var token = OAuthTokenResponse.Success(
                accessToken: "test_access_token",
                expiresIn: 3600,
                refreshToken: "test_refresh_token",
                idToken: "test_id_token",
                scopes: "openid profile email"
            );

            // Assert
            Assert.IsTrue(token.IsSuccess);
            Assert.IsFalse(token.HasError);
            Assert.AreEqual("test_access_token", token.access_token);
            Assert.AreEqual("test_refresh_token", token.refresh_token);
            Assert.AreEqual("test_id_token", token.id_token);
            Assert.AreEqual(3600, token.expires_in);
            Assert.AreEqual("openid profile email", token.scope);
            Assert.AreEqual("Bearer", token.token_type);
        }

        [Test]
        public void Error_CreatesErrorTokenResponse()
        {
            // Arrange & Act
            var token = OAuthTokenResponse.Error("invalid_grant", "The authorization code has expired");

            // Assert
            Assert.IsFalse(token.IsSuccess);
            Assert.IsTrue(token.HasError);
            Assert.AreEqual("invalid_grant", token.error);
            Assert.AreEqual("The authorization code has expired", token.error_description);
        }

        [Test]
        public void GetScopes_ReturnsCorrectArray()
        {
            // Arrange
            var token = OAuthTokenResponse.Success("token", 3600, scopes: "openid profile email");

            // Act
            var scopes = token.GetScopes();

            // Assert
            Assert.AreEqual(3, scopes.Length);
            Assert.Contains("openid", scopes);
            Assert.Contains("profile", scopes);
            Assert.Contains("email", scopes);
        }

        [Test]
        public void GetScopes_WithNullScope_ReturnsEmptyArray()
        {
            // Arrange
            var token = OAuthTokenResponse.Success("token", 3600);

            // Act
            var scopes = token.GetScopes();

            // Assert
            Assert.IsNotNull(scopes);
            Assert.AreEqual(0, scopes.Length);
        }

        [Test]
        public void MarkAsReceived_SetsReceivedAtToCurrentTime()
        {
            // Arrange
            var token = new OAuthTokenResponse();
            var beforeMark = DateTime.UtcNow;

            // Act
            token.MarkAsReceived();
            var afterMark = DateTime.UtcNow;

            // Assert
            Assert.GreaterOrEqual(token.ReceivedAt, beforeMark);
            Assert.LessOrEqual(token.ReceivedAt, afterMark);
        }

        [Test]
        public void ExpiresOn_CalculatesCorrectExpiration()
        {
            // Arrange
            var token = new OAuthTokenResponse { expires_in = 3600 };
            token.MarkAsReceived();
            var expectedExpiration = token.ReceivedAt.AddSeconds(3600);

            // Act & Assert
            Assert.AreEqual(expectedExpiration, token.ExpiresOn);
        }

        [Test]
        public void ReceivedAtTicks_PersistsAcrossSerialization()
        {
            // Arrange
            var originalToken = OAuthTokenResponse.Success("token", 3600);
            originalToken.MarkAsReceived();
            var originalReceivedAt = originalToken.ReceivedAt;

            // Act - Simulate serialization/deserialization
            var json = JsonUtility.ToJson(originalToken);
            var deserializedToken = JsonUtility.FromJson<OAuthTokenResponse>(json);

            // Assert
            Assert.AreEqual(originalReceivedAt.Ticks, deserializedToken.received_at_ticks);
            Assert.AreEqual(originalReceivedAt, deserializedToken.ReceivedAt);
        }

        [Test]
        public void IsSuccess_WithAccessToken_ReturnsTrue()
        {
            // Arrange
            var token = new OAuthTokenResponse { access_token = "valid_token" };

            // Assert
            Assert.IsTrue(token.IsSuccess);
        }

        [Test]
        public void IsSuccess_WithoutAccessToken_ReturnsFalse()
        {
            // Arrange
            var token = new OAuthTokenResponse();

            // Assert
            Assert.IsFalse(token.IsSuccess);
        }

        [Test]
        public void HasError_WithError_ReturnsTrue()
        {
            // Arrange
            var token = new OAuthTokenResponse { error = "some_error" };

            // Assert
            Assert.IsTrue(token.HasError);
        }

        [Test]
        public void HasError_WithoutError_ReturnsFalse()
        {
            // Arrange
            var token = new OAuthTokenResponse();

            // Assert
            Assert.IsFalse(token.HasError);
        }
    }
}
