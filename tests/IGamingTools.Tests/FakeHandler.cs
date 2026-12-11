using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace IGamingTools.Tests
{
    /// <summary>Answers queued canned responses and records every request; never touches the network.</summary>
    internal sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _answers = new();

        public List<HttpRequestMessage> Requests { get; } = new();

        public HttpRequestMessage Last => Requests[^1];

        public FakeHandler Json(string body, int status = 200, string? reason = null)
        {
            _answers.Enqueue(_ => new HttpResponseMessage((HttpStatusCode)status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
                ReasonPhrase = reason,
            });
            return this;
        }

        public FakeHandler Throw(Exception e)
        {
            _answers.Enqueue(_ => throw e);
            return this;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add(request);
            if (_answers.Count == 0)
            {
                throw new InvalidOperationException("No canned answer queued for " + request.RequestUri);
            }
            return Task.FromResult(_answers.Dequeue()(request));
        }
    }
}
