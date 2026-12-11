using System;
using System.Collections.Generic;

namespace IGamingTools
{
    /// <summary>
    /// An error answer from the iGaming Tools API, or a failure to reach it or to read its answer.
    /// </summary>
    /// <remarks>
    /// <see cref="StatusCode"/> is the HTTP status, or 0 when no HTTP error status applies
    /// (no API key, a network failure or timeout, an answer that is not the expected JSON).
    /// The API key is never part of the message.
    /// </remarks>
    public class IGamingToolsException : Exception
    {
        private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> NoFieldErrors =
            new Dictionary<string, IReadOnlyList<string>>();

        /// <summary>Creates an exception that carries no HTTP status.</summary>
        /// <param name="message">The error message.</param>
        /// <param name="innerException">The underlying failure, if any.</param>
        public IGamingToolsException(string message, Exception? innerException = null)
            : base(message, innerException)
        {
            FieldErrors = NoFieldErrors;
        }

        /// <summary>Creates an exception for an HTTP error answer.</summary>
        /// <param name="statusCode">The HTTP status of the answer.</param>
        /// <param name="detail">The API's "detail" message, or field errors joined into one line.</param>
        /// <param name="code">The API's machine-readable "code", when it sends one.</param>
        /// <param name="fieldErrors">The API's per-field validation messages, when it sends them.</param>
        public IGamingToolsException(
            int statusCode,
            string detail,
            string? code = null,
            IReadOnlyDictionary<string, IReadOnlyList<string>>? fieldErrors = null)
            : base($"iGaming Tools API answered HTTP {statusCode}: {detail}")
        {
            StatusCode = statusCode;
            Detail = detail;
            Code = code;
            FieldErrors = fieldErrors ?? NoFieldErrors;
        }

        /// <summary>The HTTP status of the error answer, or 0 when there is none.</summary>
        public int StatusCode { get; }

        /// <summary>
        /// The API's "detail" message, or field errors joined as "field: message; ...",
        /// or the HTTP reason phrase when the body is not JSON. Null when there was no HTTP answer.
        /// </summary>
        public string? Detail { get; }

        /// <summary>Machine-readable error code, such as "not_found" or "validation_error", when the API sends one.</summary>
        public string? Code { get; }

        /// <summary>Per-field validation messages, such as rtp_min: ["Enter a number."]. Empty when there are none.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> FieldErrors { get; }
    }
}
