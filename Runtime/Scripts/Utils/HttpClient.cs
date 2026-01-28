// Copyright (c) 2026 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Com.Reseul.UnityOIDC.Utils
{
    /// <summary>
    ///     Simple HTTP client for Unity using UnityWebRequest
    ///     Provides GET, POST methods with proper error handling and cancellation support
    /// </summary>
    public class HttpClient
    {
        private readonly MonoBehaviour monoBehaviour;
        private readonly float timeoutSeconds;
        private Coroutine currentCoroutine;
        private UnityWebRequest currentRequest;
        private bool isCancelled;

        /// <summary>
        ///     Check if a request is currently in progress
        /// </summary>
        public bool IsRequestInProgress => currentRequest != null;

        /// <summary>
        ///     Create a new HttpClient instance
        /// </summary>
        /// <param name="monoBehaviour">MonoBehaviour to run coroutines on</param>
        /// <param name="timeoutSeconds">Request timeout in seconds (default: 30)</param>
        public HttpClient(MonoBehaviour monoBehaviour, float timeoutSeconds = 30f)
        {
            this.monoBehaviour = monoBehaviour;
            this.timeoutSeconds = timeoutSeconds;
        }

        /// <summary>
        ///     Cancel the current ongoing request
        /// </summary>
        public void CancelCurrentRequest()
        {
            isCancelled = true;

            if (currentRequest != null)
            {
                currentRequest.Abort();
                currentRequest = null;
                Debug.Log("HttpClient: Request cancelled");
            }

            if (currentCoroutine != null)
            {
                monoBehaviour.StopCoroutine(currentCoroutine);
                currentCoroutine = null;
            }
        }

        /// <summary>
        ///     Perform HTTP GET request
        /// </summary>
        /// <param name="url">Request URL</param>
        /// <param name="headers">Optional headers</param>
        /// <param name="callback">Response callback</param>
        public void GetAsync(string url, Dictionary<string, string> headers = null,
            Action<HttpResponse> callback = null)
        {
            isCancelled = false;
            currentCoroutine = monoBehaviour.StartCoroutine(GetCoroutine(url, headers, callback));
        }

        /// <summary>
        ///     Perform HTTP GET request with Task-based async pattern
        /// </summary>
        /// <param name="url">Request URL</param>
        /// <param name="headers">Optional headers</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>HTTP response</returns>
        public Task<HttpResponse> GetAsync(string url, Dictionary<string, string> headers,
            CancellationToken cancellationToken)
        {
            var tcs = new TaskCompletionSource<HttpResponse>();

            if (cancellationToken.IsCancellationRequested)
            {
                tcs.SetCanceled();
                return tcs.Task;
            }

            var registration = cancellationToken.Register(() =>
            {
                CancelCurrentRequest();
                tcs.TrySetCanceled();
            });

            GetAsync(url, headers, response =>
            {
                registration.Dispose();
                if (!cancellationToken.IsCancellationRequested)
                {
                    tcs.TrySetResult(response);
                }
            });

            return tcs.Task;
        }

        /// <summary>
        ///     Perform HTTP POST request
        /// </summary>
        /// <param name="url">Request URL</param>
        /// <param name="body">Request body</param>
        /// <param name="contentType">Content type header</param>
        /// <param name="headers">Optional headers</param>
        /// <param name="callback">Response callback</param>
        public void PostAsync(string url, string body, string contentType = "application/json",
            Dictionary<string, string> headers = null, Action<HttpResponse> callback = null)
        {
            isCancelled = false;
            currentCoroutine = monoBehaviour.StartCoroutine(PostCoroutine(url, body, contentType, headers, callback));
        }

        /// <summary>
        ///     Perform HTTP POST request with Task-based async pattern
        /// </summary>
        /// <param name="url">Request URL</param>
        /// <param name="body">Request body</param>
        /// <param name="contentType">Content type header</param>
        /// <param name="headers">Optional headers</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>HTTP response</returns>
        public Task<HttpResponse> PostAsync(string url, string body, string contentType,
            Dictionary<string, string> headers, CancellationToken cancellationToken)
        {
            var tcs = new TaskCompletionSource<HttpResponse>();

            if (cancellationToken.IsCancellationRequested)
            {
                tcs.SetCanceled();
                return tcs.Task;
            }

            var registration = cancellationToken.Register(() =>
            {
                CancelCurrentRequest();
                tcs.TrySetCanceled();
            });

            PostAsync(url, body, contentType, headers, response =>
            {
                registration.Dispose();
                if (!cancellationToken.IsCancellationRequested)
                {
                    tcs.TrySetResult(response);
                }
            });

            return tcs.Task;
        }

        /// <summary>
        ///     Perform HTTP POST request with form data
        /// </summary>
        /// <param name="url">Request URL</param>
        /// <param name="formData">Form data dictionary</param>
        /// <param name="headers">Optional headers</param>
        /// <param name="callback">Response callback</param>
        public void PostFormAsync(string url, Dictionary<string, string> formData,
            Dictionary<string, string> headers = null, Action<HttpResponse> callback = null)
        {
            isCancelled = false;
            currentCoroutine = monoBehaviour.StartCoroutine(PostFormCoroutine(url, formData, headers, callback));
        }

        /// <summary>
        ///     Perform HTTP POST request with form data and Task-based async pattern
        /// </summary>
        /// <param name="url">Request URL</param>
        /// <param name="formData">Form data dictionary</param>
        /// <param name="headers">Optional headers</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>HTTP response</returns>
        public Task<HttpResponse> PostFormAsync(string url, Dictionary<string, string> formData,
            Dictionary<string, string> headers, CancellationToken cancellationToken)
        {
            var tcs = new TaskCompletionSource<HttpResponse>();

            if (cancellationToken.IsCancellationRequested)
            {
                tcs.SetCanceled();
                return tcs.Task;
            }

            var registration = cancellationToken.Register(() =>
            {
                CancelCurrentRequest();
                tcs.TrySetCanceled();
            });

            PostFormAsync(url, formData, headers, response =>
            {
                registration.Dispose();
                if (!cancellationToken.IsCancellationRequested)
                {
                    tcs.TrySetResult(response);
                }
            });

            return tcs.Task;
        }

        private IEnumerator GetCoroutine(string url, Dictionary<string, string> headers, Action<HttpResponse> callback)
        {
            using (var request = UnityWebRequest.Get(url))
            {
                currentRequest = request;
                request.timeout = (int)timeoutSeconds;

                // Add headers
                if (headers != null)
                {
                    foreach (var header in headers)
                    {
                        request.SetRequestHeader(header.Key, header.Value);
                    }
                }

                yield return request.SendWebRequest();

                currentRequest = null;
                currentCoroutine = null;

                if (isCancelled)
                {
                    callback?.Invoke(HttpResponse.Cancelled());
                    yield break;
                }

                var response = ProcessResponse(request);
                callback?.Invoke(response);
            }
        }

        private IEnumerator PostCoroutine(string url, string body, string contentType,
            Dictionary<string, string> headers,
            Action<HttpResponse> callback)
        {

            var bodyBytes = string.IsNullOrEmpty(body) ? null : Encoding.UTF8.GetBytes(body);

            using (var request = new UnityWebRequest(url, "POST"))
            {
                currentRequest = request;
                request.timeout = (int)timeoutSeconds;

                if (bodyBytes != null)
                {
                    request.uploadHandler = new UploadHandlerRaw(bodyBytes);
                }

                request.downloadHandler = new DownloadHandlerBuffer();

                // Set content type
                if (!string.IsNullOrEmpty(contentType))
                {
                    request.SetRequestHeader("Content-Type", contentType);
                }

                // Add headers
                if (headers != null)
                {
                    foreach (var header in headers)
                    {
                        request.SetRequestHeader(header.Key, header.Value);
                    }
                }

                yield return request.SendWebRequest();

                currentRequest = null;
                currentCoroutine = null;

                if (isCancelled)
                {
                    callback?.Invoke(HttpResponse.Cancelled());
                    yield break;
                }

                var response = ProcessResponse(request);
                callback?.Invoke(response);
            }
        }

        private IEnumerator PostFormCoroutine(string url, Dictionary<string, string> formData,
            Dictionary<string, string> headers, Action<HttpResponse> callback)
        {
            var form = new WWWForm();
            foreach (var field in formData)
            {
                form.AddField(field.Key, field.Value);
            }

            using (var request = UnityWebRequest.Post(url, form))
            {
                currentRequest = request;
                request.timeout = (int)timeoutSeconds;

                // Add headers
                if (headers != null)
                {
                    foreach (var header in headers)
                    {
                        request.SetRequestHeader(header.Key, header.Value);
                    }
                }

                yield return request.SendWebRequest();

                currentRequest = null;
                currentCoroutine = null;

                if (isCancelled)
                {
                    callback?.Invoke(HttpResponse.Cancelled());
                    yield break;
                }

                var response = ProcessResponse(request);
                callback?.Invoke(response);
            }
        }

        private HttpResponse ProcessResponse(UnityWebRequest request)
        {
            var statusCode = (int)request.responseCode;
            var responseText = request.downloadHandler?.text ?? "";

            // Extract headers
            var responseHeaders = new Dictionary<string, string>();
            if (request.GetResponseHeaders() != null)
            {
                foreach (var header in request.GetResponseHeaders())
                {
                    responseHeaders[header.Key] = header.Value;
                }
            }

#if UNITY_2020_1_OR_NEWER
            if (request.result == UnityWebRequest.Result.Success)
#else
        if (!request.isHttpError && !request.isNetworkError)
#endif
            {
                return HttpResponse.Success(statusCode, responseText, responseHeaders);
            }

            var errorMessage = $"HTTP Error: {request.error}";
            Debug.LogError($"HttpClient: {errorMessage} (Status: {statusCode})");
            return HttpResponse.Error(statusCode, errorMessage, responseText);
        }

        /// <summary>
        ///     Build URL with query parameters
        /// </summary>
        /// <param name="baseUrl">Base URL</param>
        /// <param name="parameters">Query parameters</param>
        /// <returns>Complete URL</returns>
        public static string BuildUrl(string baseUrl, Dictionary<string, string> parameters)
        {
            if (parameters == null || parameters.Count == 0)
                return baseUrl;

            var queryString = new StringBuilder();
            var first = true;

            foreach (var param in parameters)
            {
                if (string.IsNullOrEmpty(param.Value))
                    continue;

                if (!first)
                    queryString.Append("&");
                else
                    first = false;

                queryString.Append($"{Uri.EscapeDataString(param.Key)}={Uri.EscapeDataString(param.Value)}");
            }

            if (queryString.Length == 0)
                return baseUrl;

            var separator = baseUrl.Contains("?") ? "&" : "?";
            return $"{baseUrl}{separator}{queryString}";
        }

        /// <summary>
        ///     URL encode form data
        /// </summary>
        /// <param name="formData">Form data dictionary</param>
        /// <returns>URL encoded string</returns>
        public static string EncodeFormData(Dictionary<string, string> formData)
        {
            if (formData == null || formData.Count == 0)
                return "";

            var encoded = new StringBuilder();
            var first = true;

            foreach (var field in formData)
            {
                if (!first)
                    encoded.Append("&");
                else
                    first = false;

                encoded.Append($"{Uri.EscapeDataString(field.Key)}={Uri.EscapeDataString(field.Value)}");
            }

            return encoded.ToString();
        }

        /// <summary>
        ///     HTTP response data
        /// </summary>
        [Serializable]
        public class HttpResponse
        {
            /// <summary>
            ///     Indicates whether the HTTP request completed successfully
            /// </summary>
            public bool IsSuccess { get; set; }

            /// <summary>
            ///     The HTTP status code returned by the server
            /// </summary>
            public int StatusCode { get; set; }

            /// <summary>
            ///     The response body text from the server
            /// </summary>
            public string ResponseText { get; set; }

            /// <summary>
            ///     The error message if the request failed
            /// </summary>
            public string ErrorMessage { get; set; }

            /// <summary>
            ///     The response headers from the server
            /// </summary>
            public Dictionary<string, string> Headers { get; set; } = new();

            /// <summary>
            ///     Indicates if the request was cancelled
            /// </summary>
            public bool IsCancelled { get; set; }

            /// <summary>
            ///     Create a successful HTTP response
            /// </summary>
            /// <param name="statusCode">HTTP status code</param>
            /// <param name="responseText">Response body text</param>
            /// <param name="headers">Response headers</param>
            /// <returns>Success HttpResponse instance</returns>
            public static HttpResponse Success(int statusCode, string responseText,
                Dictionary<string, string> headers = null)
            {
                return new HttpResponse
                {
                    IsSuccess = true,
                    StatusCode = statusCode,
                    ResponseText = responseText,
                    Headers = headers ?? new Dictionary<string, string>()
                };
            }

            /// <summary>
            ///     Create an error HTTP response
            /// </summary>
            /// <param name="statusCode">HTTP status code</param>
            /// <param name="errorMessage">Error description</param>
            /// <param name="responseText">Response body text (if any)</param>
            /// <returns>Error HttpResponse instance</returns>
            public static HttpResponse Error(int statusCode, string errorMessage, string responseText = null)
            {
                return new HttpResponse
                {
                    IsSuccess = false,
                    StatusCode = statusCode,
                    ErrorMessage = errorMessage,
                    ResponseText = responseText ?? ""
                };
            }

            /// <summary>
            ///     Create a cancelled HTTP response
            /// </summary>
            /// <returns>Cancelled HttpResponse instance</returns>
            public static HttpResponse Cancelled()
            {
                return new HttpResponse
                {
                    IsSuccess = false,
                    StatusCode = 0,
                    ErrorMessage = "Request cancelled",
                    IsCancelled = true
                };
            }
        }
    }
}