// Copyright (c) 2025 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using Com.Reseul.UnityOIDC.OAuth;
using NUnit.Framework;

namespace Com.Reseul.UnityOIDC.Tests.Editor
{
    [TestFixture]
    public class OAuthConfigurationTests
    {
        [Test]
        public void CreateDefault_ReturnsValidConfiguration()
        {
            // Arrange & Act
            var config = OAuthConfiguration.CreateDefault();

            // Assert
            Assert.IsNotNull(config);
            Assert.IsNotNull(config.ClientId);
            Assert.IsNotNull(config.RedirectUri);
            Assert.IsNotNull(config.Scopes);
            Assert.IsTrue(config.UsePKCE);
        }

        [Test]
        public void CreateMicrosoftEntraId_SetsCorrectEndpoints()
        {
            // Arrange & Act
            var config = OAuthConfiguration.CreateMicrosoftEntraId(
                clientId: "test-client-id",
                tenantId: "test-tenant"
            );

            // Assert
            Assert.AreEqual("test-client-id", config.ClientId);
            Assert.AreEqual("test-tenant", config.TenantId);
            Assert.AreEqual(OAuthProvider.MicrosoftEntraId, config.Provider);
            Assert.IsTrue(config.AuthorityHost.Contains("login.microsoftonline.com"));
            Assert.IsTrue(config.AuthorizationEndpoint.Contains("authorize"));
            Assert.IsTrue(config.TokenEndpoint.Contains("token"));
        }

        [Test]
        public void CreateGoogle_SetsCorrectEndpoints()
        {
            // Arrange & Act
            var config = OAuthConfiguration.CreateGoogle(clientId: "google-client-id");

            // Assert
            Assert.AreEqual("google-client-id", config.ClientId);
            Assert.AreEqual(OAuthProvider.Google, config.Provider);
            Assert.IsTrue(config.AuthorizationEndpoint.Contains("accounts.google.com"));
            Assert.IsTrue(config.TokenEndpoint.Contains("oauth2.googleapis.com"));
        }

        [Test]
        public void CreateGitHub_SetsCorrectEndpoints()
        {
            // Arrange & Act
            var config = OAuthConfiguration.CreateGitHub(clientId: "github-client-id");

            // Assert
            Assert.AreEqual("github-client-id", config.ClientId);
            Assert.AreEqual(OAuthProvider.GitHub, config.Provider);
            Assert.IsTrue(config.AuthorizationEndpoint.Contains("github.com"));
            Assert.IsTrue(config.TokenEndpoint.Contains("github.com"));
        }

        [Test]
        public void CreateOkta_SetsCorrectEndpoints()
        {
            // Arrange & Act
            var config = OAuthConfiguration.CreateOkta(
                clientId: "okta-client-id",
                oktaDomain: "dev-12345.okta.com"
            );

            // Assert
            Assert.AreEqual("okta-client-id", config.ClientId);
            Assert.AreEqual(OAuthProvider.Okta, config.Provider);
            Assert.IsTrue(config.AuthorizationEndpoint.Contains("dev-12345.okta.com"));
        }

        [Test]
        public void CreateAuth0_SetsCorrectEndpoints()
        {
            // Arrange & Act
            var config = OAuthConfiguration.CreateAuth0(
                clientId: "auth0-client-id",
                auth0Domain: "myapp.auth0.com"
            );

            // Assert
            Assert.AreEqual("auth0-client-id", config.ClientId);
            Assert.AreEqual(OAuthProvider.Auth0, config.Provider);
            Assert.IsTrue(config.AuthorizationEndpoint.Contains("myapp.auth0.com"));
        }

        [Test]
        public void CreateCustom_SetsCustomEndpoints()
        {
            // Arrange & Act
            var config = OAuthConfiguration.CreateCustom(
                clientId: "custom-client-id",
                authorizationEndpoint: "https://custom.example.com/authorize",
                tokenEndpoint: "https://custom.example.com/token"
            );

            // Assert
            Assert.AreEqual("custom-client-id", config.ClientId);
            Assert.AreEqual(OAuthProvider.Custom, config.Provider);
            Assert.AreEqual("https://custom.example.com/authorize", config.CustomAuthorizationEndpoint);
            Assert.AreEqual("https://custom.example.com/token", config.CustomTokenEndpoint);
        }

        [Test]
        public void IsValid_WithValidConfig_ReturnsTrue()
        {
            // Arrange
            var config = OAuthConfiguration.CreateMicrosoftEntraId("valid-client-id");

            // Act & Assert
            Assert.IsTrue(config.IsValid());
        }

        [Test]
        public void IsValid_WithEmptyClientId_ReturnsFalse()
        {
            // Arrange
            var config = OAuthConfiguration.CreateDefault();
            config.ClientId = "";

            // Act & Assert
            Assert.IsFalse(config.IsValid());
        }

        [Test]
        public void ScopesString_ReturnsConcatenatedScopes()
        {
            // Arrange
            var config = OAuthConfiguration.CreateDefault();
            config.Scopes = new[] { "openid", "profile", "email" };

            // Act
            var scopesString = config.ScopesString;

            // Assert
            Assert.AreEqual("openid profile email", scopesString);
        }

        [Test]
        public void AuthorizationEndpoint_WithCustomEndpoint_ReturnsCustom()
        {
            // Arrange
            var config = OAuthConfiguration.CreateCustom(
                "client-id",
                "https://custom.example.com/auth",
                "https://custom.example.com/token"
            );

            // Act & Assert
            Assert.AreEqual("https://custom.example.com/auth", config.AuthorizationEndpoint);
            Assert.AreEqual("https://custom.example.com/token", config.TokenEndpoint);
        }

        [Test]
        public void Provider_DefaultsToMicrosoftEntraId()
        {
            // Arrange & Act
            var config = OAuthConfiguration.CreateDefault();

            // Assert
            Assert.AreEqual(OAuthProvider.MicrosoftEntraId, config.Provider);
        }

        [Test]
        public void UsePKCE_DefaultsToTrue()
        {
            // Arrange & Act
            var config = OAuthConfiguration.CreateDefault();

            // Assert
            Assert.IsTrue(config.UsePKCE);
        }

        [Test]
        public void ResponseType_DefaultsToCode()
        {
            // Arrange & Act
            var config = OAuthConfiguration.CreateDefault();

            // Assert
            Assert.AreEqual("code", config.ResponseType);
        }
    }
}
