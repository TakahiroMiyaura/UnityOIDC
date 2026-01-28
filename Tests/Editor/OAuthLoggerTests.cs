// Copyright (c) 2025 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System.Collections.Generic;
using Com.Reseul.UnityOIDC.Utils;
using NUnit.Framework;

namespace Com.Reseul.UnityOIDC.Tests.Editor
{
    [TestFixture]
    public class OAuthLoggerTests
    {
        private List<(OAuthLogLevel, string)> capturedLogs;

        [SetUp]
        public void SetUp()
        {
            capturedLogs = new List<(OAuthLogLevel, string)>();
            OAuthLogger.LogLevel = OAuthLogLevel.Verbose;
            OAuthLogger.MaskSensitiveData = true;
            OAuthLogger.SetCustomLogHandler((level, message) => capturedLogs.Add((level, message)));
        }

        [TearDown]
        public void TearDown()
        {
            OAuthLogger.SetCustomLogHandler(null);
            OAuthLogger.LogLevel = OAuthLogLevel.Info;
        }

        [Test]
        public void Verbose_WhenLevelIsVerbose_Logs()
        {
            // Arrange
            OAuthLogger.LogLevel = OAuthLogLevel.Verbose;

            // Act
            OAuthLogger.Verbose("Test message", "TestTag");

            // Assert
            Assert.AreEqual(1, capturedLogs.Count);
            Assert.AreEqual(OAuthLogLevel.Verbose, capturedLogs[0].Item1);
            Assert.IsTrue(capturedLogs[0].Item2.Contains("Test message"));
        }

        [Test]
        public void Verbose_WhenLevelIsInfo_DoesNotLog()
        {
            // Arrange
            OAuthLogger.LogLevel = OAuthLogLevel.Info;

            // Act
            OAuthLogger.Verbose("Test message");

            // Assert
            Assert.AreEqual(0, capturedLogs.Count);
        }

        [Test]
        public void Debug_WhenLevelIsDebug_Logs()
        {
            // Arrange
            OAuthLogger.LogLevel = OAuthLogLevel.Debug;

            // Act
            OAuthLogger.Debug("Debug message");

            // Assert
            Assert.AreEqual(1, capturedLogs.Count);
            Assert.AreEqual(OAuthLogLevel.Debug, capturedLogs[0].Item1);
        }

        [Test]
        public void Info_WhenLevelIsInfo_Logs()
        {
            // Arrange
            OAuthLogger.LogLevel = OAuthLogLevel.Info;

            // Act
            OAuthLogger.Info("Info message");

            // Assert
            Assert.AreEqual(1, capturedLogs.Count);
            Assert.AreEqual(OAuthLogLevel.Info, capturedLogs[0].Item1);
        }

        [Test]
        public void Warning_WhenLevelIsWarning_Logs()
        {
            // Arrange
            OAuthLogger.LogLevel = OAuthLogLevel.Warning;

            // Act
            OAuthLogger.Warning("Warning message");

            // Assert
            Assert.AreEqual(1, capturedLogs.Count);
            Assert.AreEqual(OAuthLogLevel.Warning, capturedLogs[0].Item1);
        }

        [Test]
        public void Error_AlwaysLogs()
        {
            // Arrange
            OAuthLogger.LogLevel = OAuthLogLevel.Error;

            // Act
            OAuthLogger.Error("Error message");

            // Assert
            Assert.AreEqual(1, capturedLogs.Count);
            Assert.AreEqual(OAuthLogLevel.Error, capturedLogs[0].Item1);
        }

        [Test]
        public void MaskValue_MasksLongStrings()
        {
            // Arrange
            var token = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIn0.dozjgNryP4J3jVmNHl0w5N_XgL0n3I9PlFUP0THsR8U";

            // Act
            var masked = OAuthLogger.MaskValue(token);

            // Assert
            Assert.IsTrue(masked.StartsWith("eyJhbGci"));
            Assert.IsTrue(masked.EndsWith("***"));
            Assert.IsTrue(masked.Length < token.Length);
        }

        [Test]
        public void MaskValue_WithShortString_DoesNotMask()
        {
            // Arrange
            var shortValue = "abc";

            // Act
            var masked = OAuthLogger.MaskValue(shortValue);

            // Assert
            Assert.AreEqual("***", masked);
        }

        [Test]
        public void MaskValue_WithCustomVisibleChars_MasksCorrectly()
        {
            // Arrange
            var value = "1234567890abcdef";

            // Act
            var masked = OAuthLogger.MaskValue(value, 4);

            // Assert
            Assert.IsTrue(masked.StartsWith("1234"));
            Assert.IsTrue(masked.EndsWith("***"));
        }

        [Test]
        public void MaskValue_WithNullOrEmpty_ReturnsEmptyOrMasked()
        {
            // Act & Assert
            Assert.AreEqual("", OAuthLogger.MaskValue(null));
            Assert.AreEqual("", OAuthLogger.MaskValue(""));
        }

        [Test]
        public void LogsIncludeTag_WhenProvided()
        {
            // Act
            OAuthLogger.Info("Test message", "MyTag");

            // Assert
            Assert.IsTrue(capturedLogs[0].Item2.Contains("[MyTag]"));
        }

        [Test]
        public void HigherLogLevels_StillLog_WhenLevelIsLower()
        {
            // Arrange
            OAuthLogger.LogLevel = OAuthLogLevel.Warning;

            // Act
            OAuthLogger.Info("Should not log");
            OAuthLogger.Warning("Should log");
            OAuthLogger.Error("Should also log");

            // Assert
            Assert.AreEqual(2, capturedLogs.Count);
            Assert.AreEqual(OAuthLogLevel.Warning, capturedLogs[0].Item1);
            Assert.AreEqual(OAuthLogLevel.Error, capturedLogs[1].Item1);
        }
    }
}
