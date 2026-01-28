// Copyright (c) 2026 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;

namespace Com.Reseul.UnityOIDC.Utils
{
    /// <summary>
    ///     Centralized logging utility for UnityOIDC
    ///     Provides configurable log levels and output customization
    /// </summary>
    public static class OAuthLogger
    {
        private static Action<OAuthLogLevel, string> _customLogHandler;

        /// <summary>
        ///     Current log level. Messages below this level will not be logged.
        /// </summary>
        public static OAuthLogLevel LogLevel { get; set; } = OAuthLogLevel.Info;

        /// <summary>
        ///     Whether to mask sensitive data (tokens, codes) in log output
        /// </summary>
        public static bool MaskSensitiveData { get; set; } = true;

        /// <summary>
        ///     Set a custom log handler to redirect log output
        /// </summary>
        /// <param name="handler">Custom handler that receives log level and message</param>
        public static void SetCustomLogHandler(Action<OAuthLogLevel, string> handler)
        {
            _customLogHandler = handler;
        }

        /// <summary>
        ///     Clear custom log handler and use default Unity logging
        /// </summary>
        public static void ClearCustomLogHandler()
        {
            _customLogHandler = null;
        }

        /// <summary>
        ///     Log a verbose message (most detailed)
        /// </summary>
        public static void Verbose(string message, string tag = "UnityOIDC")
        {
            Log(OAuthLogLevel.Verbose, message, tag);
        }

        /// <summary>
        ///     Log a debug message
        /// </summary>
        public static void Debug(string message, string tag = "UnityOIDC")
        {
            Log(OAuthLogLevel.Debug, message, tag);
        }

        /// <summary>
        ///     Log an info message
        /// </summary>
        public static void Info(string message, string tag = "UnityOIDC")
        {
            Log(OAuthLogLevel.Info, message, tag);
        }

        /// <summary>
        ///     Log a warning message
        /// </summary>
        public static void Warning(string message, string tag = "UnityOIDC")
        {
            Log(OAuthLogLevel.Warning, message, tag);
        }

        /// <summary>
        ///     Log an error message
        /// </summary>
        public static void Error(string message, string tag = "UnityOIDC")
        {
            Log(OAuthLogLevel.Error, message, tag);
        }

        /// <summary>
        ///     Log an exception
        /// </summary>
        public static void Exception(Exception ex, string context = null, string tag = "UnityOIDC")
        {
            if (LogLevel > OAuthLogLevel.Error) return;

            var message = string.IsNullOrEmpty(context)
                ? $"Exception: {ex.Message}"
                : $"{context}: {ex.Message}";

            if (_customLogHandler != null)
            {
                _customLogHandler(OAuthLogLevel.Error, $"[{tag}] {message}\n{ex.StackTrace}");
            }
            else
            {
                UnityEngine.Debug.LogError($"[{tag}] {message}");
                UnityEngine.Debug.LogException(ex);
            }
        }

        /// <summary>
        ///     Log a message with specified level
        /// </summary>
        private static void Log(OAuthLogLevel level, string message, string tag)
        {
            if (level < LogLevel) return;

            var formattedMessage = $"[{tag}] {message}";

            if (_customLogHandler != null)
            {
                _customLogHandler(level, formattedMessage);
                return;
            }

            switch (level)
            {
                case OAuthLogLevel.Verbose:
                case OAuthLogLevel.Debug:
                    UnityEngine.Debug.Log(formattedMessage);
                    break;
                case OAuthLogLevel.Info:
                    UnityEngine.Debug.Log(formattedMessage);
                    break;
                case OAuthLogLevel.Warning:
                    UnityEngine.Debug.LogWarning(formattedMessage);
                    break;
                case OAuthLogLevel.Error:
                    UnityEngine.Debug.LogError(formattedMessage);
                    break;
            }
        }

        /// <summary>
        ///     Mask sensitive data in a string
        /// </summary>
        /// <param name="value">Value to mask</param>
        /// <param name="visibleChars">Number of characters to show at the beginning</param>
        /// <returns>Masked string</returns>
        public static string MaskValue(string value, int visibleChars = 8)
        {
            if (!MaskSensitiveData || string.IsNullOrEmpty(value))
                return value;

            if (value.Length <= visibleChars)
                return new string('*', value.Length);

            return value.Substring(0, visibleChars) + "..." + new string('*', 8);
        }

        /// <summary>
        ///     Log token information with sensitive data masked
        /// </summary>
        public static void LogToken(string tokenType, string token, string tag = "UnityOIDC")
        {
            if (LogLevel > OAuthLogLevel.Debug) return;

            var maskedToken = MaskValue(token);
            Debug($"{tokenType}: {maskedToken}", tag);
        }
    }

    /// <summary>
    ///     Log levels for OAuth logging
    /// </summary>
    public enum OAuthLogLevel
    {
        /// <summary>
        ///     Most detailed logging - includes all internal operations
        /// </summary>
        Verbose = 0,

        /// <summary>
        ///     Debug information useful for development
        /// </summary>
        Debug = 1,

        /// <summary>
        ///     General information about operations
        /// </summary>
        Info = 2,

        /// <summary>
        ///     Warnings about potential issues
        /// </summary>
        Warning = 3,

        /// <summary>
        ///     Errors that prevent normal operation
        /// </summary>
        Error = 4,

        /// <summary>
        ///     No logging
        /// </summary>
        None = 5
    }
}