// Copyright (c) 2026 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;
using System.Collections.Generic;
using System.Web;

namespace Com.Reseul.UnityOIDC.OAuth
{
    /// <summary>
    ///     Represents an OAuth2 authorization request
    /// </summary>
    [Serializable]
    public class OAuthAuthorizationRequest
    {
        public string ClientId { get; set; }
        public string RedirectUri { get; set; }
        public string ResponseType { get; set; }
        public string[] Scopes { get; set; }
        public string State { get; set; }
        public string CodeChallenge { get; set; }
        public string CodeChallengeMethod { get; set; }
        public string Prompt { get; set; }
        public string LoginHint { get; set; }

        public string DomainHint { get; set; }

        public string ResponseMode { get; set; }

        public string Nonce { get; set; }

        /// <summary>
        ///     Build the authorization URL
        /// </summary>
        /// <param name="authorizationEndpoint">The authorization endpoint URL</param>
        /// <returns>Complete authorization URL</returns>
        public string BuildAuthorizationUrl(string authorizationEndpoint)
        {
            var parameters = new Dictionary<string, string>
            {
                ["client_id"] = ClientId,
                ["response_type"] = ResponseType,
                ["redirect_uri"] = RedirectUri,
                ["scope"] = string.Join(" ", Scopes ?? new string[0])
            };

            if (!string.IsNullOrEmpty(ResponseMode))
                parameters["response_mode"] = ResponseMode;

            if (!string.IsNullOrEmpty(Nonce))
                parameters["nonce"] = Nonce;

            if (!string.IsNullOrEmpty(State))
                parameters["state"] = State;

            if (!string.IsNullOrEmpty(Prompt))
                parameters["prompt"] = Prompt;

            if (!string.IsNullOrEmpty(LoginHint))
                parameters["login_hint"] = LoginHint;

            if (!string.IsNullOrEmpty(DomainHint))
                parameters["domain_hint"] = DomainHint;


            if (!string.IsNullOrEmpty(CodeChallenge))
            {
                parameters["code_challenge"] = CodeChallenge;
                parameters["code_challenge_method"] = CodeChallengeMethod;
            }

            return BuildUrl(authorizationEndpoint, parameters);
        }

        /// <summary>
        ///     Build URL with query parameters
        /// </summary>
        /// <param name="baseUrl">Base URL</param>
        /// <param name="parameters">Query parameters</param>
        /// <returns>Complete URL with parameters</returns>
        private string BuildUrl(string baseUrl, Dictionary<string, string> parameters)
        {
            var uriBuilder = new UriBuilder(baseUrl);
            var query = HttpUtility.ParseQueryString(uriBuilder.Query);

            foreach (var param in parameters)
            {
                if (!string.IsNullOrEmpty(param.Value))
                {
                    query[param.Key] = param.Value;
                }
            }

            uriBuilder.Query = query.ToString();
            return uriBuilder.ToString();
        }

        /// <summary>
        ///     Create a standard authorization request
        /// </summary>
        /// <param name="config">OAuth2 configuration</param>
        /// <param name="state">State parameter for CSRF protection</param>
        /// <param name="codeChallenge">PKCE code challenge</param>
        /// <returns>Authorization request</returns>
        public static OAuthAuthorizationRequest Create(OAuthConfiguration config, string state,
            string codeChallenge = null)
        {
            var request = new OAuthAuthorizationRequest
            {
                ClientId = config.ClientId,
                ResponseType = config.ResponseType,
                RedirectUri = config.RedirectUri,
                Scopes = config.Scopes,
                Nonce = config.Nonce,
                ResponseMode = config.ResponseMode,
                State = string.IsNullOrEmpty(config.State) ? state : config.State,
                Prompt = config.Prompt,
                LoginHint = config.LoginHint,
                DomainHint = config.DomainHint,
                CodeChallenge = string.IsNullOrEmpty(config.CodeChallenge) ? codeChallenge : config.CodeChallenge,
                CodeChallengeMethod = config.CodeChallengeMethod
            };

            if (config.UsePKCE && !string.IsNullOrEmpty(codeChallenge))
            {
                request.CodeChallenge = codeChallenge;
                request.CodeChallengeMethod = "S256";
            }

            return request;
        }

        public override string ToString()
        {
            return
                $"OAuthAuthorizationRequest[ClientId={ClientId}, RedirectUri={RedirectUri}, Scopes={string.Join(",", Scopes ?? new string[0])}]";
        }
    }
}