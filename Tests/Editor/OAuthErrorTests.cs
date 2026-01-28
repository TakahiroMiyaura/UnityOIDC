// Copyright (c) 2025 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;
using Com.Reseul.UnityOIDC.Errors;
using NUnit.Framework;

namespace Com.Reseul.UnityOIDC.Tests.Editor
{
    [TestFixture]
    public class OAuthErrorTests
    {
        [Test]
        public void Constructor_SetsPropertiesCorrectly()
        {
            // Arrange & Act
            var error = new OAuthError(OAuthErrorType.Network, "Network error occurred");

            // Assert
            Assert.AreEqual(OAuthErrorType.Network, error.Type);
            Assert.AreEqual("Network error occurred", error.Message);
            Assert.IsNotNull(error.Timestamp);
        }

        [Test]
        public void NetworkError_IsRecoverable()
        {
            // Arrange & Act
            var error = OAuthError.NetworkError("Connection failed");

            // Assert
            Assert.AreEqual(OAuthErrorType.Network, error.Type);
            Assert.IsTrue(error.IsRecoverable);
            Assert.IsFalse(error.RequiresUserAction);
            Assert.AreEqual("Check your internet connection and try again", error.SuggestedAction);
        }

        [Test]
        public void TimeoutError_IsRecoverable()
        {
            // Arrange & Act
            var error = OAuthError.TimeoutError();

            // Assert
            Assert.AreEqual(OAuthErrorType.Timeout, error.Type);
            Assert.IsTrue(error.IsRecoverable);
            Assert.IsFalse(error.RequiresUserAction);
        }

        [Test]
        public void ConfigurationError_IsNotRecoverable()
        {
            // Arrange & Act
            var error = OAuthError.ConfigurationError("Invalid client ID");

            // Assert
            Assert.AreEqual(OAuthErrorType.InvalidConfiguration, error.Type);
            Assert.IsFalse(error.IsRecoverable);
            Assert.IsTrue(error.RequiresUserAction);
            Assert.AreEqual("Please check your OAuth configuration settings", error.SuggestedAction);
        }

        [Test]
        public void TokenExpiredError_RequiresReauthentication()
        {
            // Arrange & Act
            var error = OAuthError.TokenExpiredError();

            // Assert
            Assert.AreEqual(OAuthErrorType.TokenExpired, error.Type);
            Assert.IsFalse(error.IsRecoverable);
            Assert.IsTrue(error.RequiresUserAction);
            Assert.AreEqual("Please sign in again", error.SuggestedAction);
        }

        [Test]
        public void RefreshTokenExpiredError_RequiresReauthentication()
        {
            // Arrange & Act
            var error = OAuthError.RefreshTokenExpiredError();

            // Assert
            Assert.AreEqual(OAuthErrorType.RefreshTokenExpired, error.Type);
            Assert.IsFalse(error.IsRecoverable);
            Assert.IsTrue(error.RequiresUserAction);
        }

        [Test]
        public void UserCancelledError_IsNotRecoverable()
        {
            // Arrange & Act
            var error = OAuthError.UserCancelledError();

            // Assert
            Assert.AreEqual(OAuthErrorType.UserCancelled, error.Type);
            Assert.IsFalse(error.IsRecoverable);
            Assert.IsTrue(error.RequiresUserAction);
        }

        [Test]
        public void StateMismatchError_IsNotRecoverable()
        {
            // Arrange & Act
            var error = OAuthError.StateMismatchError();

            // Assert
            Assert.AreEqual(OAuthErrorType.StateMismatch, error.Type);
            Assert.IsFalse(error.IsRecoverable);
            Assert.IsFalse(error.RequiresUserAction);
        }

        [Test]
        public void FromOAuthErrorCode_InvalidGrant_ReturnsCorrectError()
        {
            // Arrange & Act
            var error = OAuthError.FromOAuthErrorCode("invalid_grant", "The code has expired");

            // Assert
            Assert.AreEqual(OAuthErrorType.InvalidGrant, error.Type);
            Assert.AreEqual("invalid_grant", error.ErrorCode);
            Assert.IsFalse(error.IsRecoverable);
        }

        [Test]
        public void FromOAuthErrorCode_InvalidClient_ReturnsCorrectError()
        {
            // Arrange & Act
            var error = OAuthError.FromOAuthErrorCode("invalid_client", "Client authentication failed");

            // Assert
            Assert.AreEqual(OAuthErrorType.InvalidClient, error.Type);
            Assert.AreEqual("invalid_client", error.ErrorCode);
        }

        [Test]
        public void FromOAuthErrorCode_AccessDenied_ReturnsCorrectError()
        {
            // Arrange & Act
            var error = OAuthError.FromOAuthErrorCode("access_denied", "User denied access");

            // Assert
            Assert.AreEqual(OAuthErrorType.AccessDenied, error.Type);
            Assert.IsTrue(error.RequiresUserAction);
        }

        [Test]
        public void FromOAuthErrorCode_InvalidScope_ReturnsCorrectError()
        {
            // Arrange & Act
            var error = OAuthError.FromOAuthErrorCode("invalid_scope", "Invalid scope requested");

            // Assert
            Assert.AreEqual(OAuthErrorType.InvalidScope, error.Type);
        }

        [Test]
        public void FromOAuthErrorCode_ServerError_ReturnsCorrectError()
        {
            // Arrange & Act
            var error = OAuthError.FromOAuthErrorCode("server_error", "Internal server error");

            // Assert
            Assert.AreEqual(OAuthErrorType.ServerError, error.Type);
            Assert.IsTrue(error.IsRecoverable);
        }

        [Test]
        public void FromOAuthErrorCode_UnknownCode_ReturnsUnknownError()
        {
            // Arrange & Act
            var error = OAuthError.FromOAuthErrorCode("unknown_error_code", "Some description");

            // Assert
            Assert.AreEqual(OAuthErrorType.Unknown, error.Type);
        }

        [Test]
        public void StorageError_IncludesInnerException()
        {
            // Arrange
            var innerException = new Exception("Encryption failed");

            // Act
            var error = OAuthError.StorageError("Failed to save token", innerException);

            // Assert
            Assert.AreEqual(OAuthErrorType.StorageError, error.Type);
            Assert.AreEqual(innerException, error.InnerException);
        }

        [Test]
        public void NotInitializedError_SetsCorrectMessage()
        {
            // Arrange & Act
            var error = OAuthError.NotInitializedError("TestComponent");

            // Assert
            Assert.AreEqual(OAuthErrorType.NotInitialized, error.Type);
            Assert.IsTrue(error.Message.Contains("TestComponent"));
        }

        [Test]
        public void ToString_ReturnsFormattedString()
        {
            // Arrange
            var error = new OAuthError(OAuthErrorType.Network, "Connection failed");

            // Act
            var result = error.ToString();

            // Assert
            Assert.IsTrue(result.Contains("Network"));
            Assert.IsTrue(result.Contains("Connection failed"));
        }
    }
}
