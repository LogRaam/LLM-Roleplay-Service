// Code written by Gabriel Mailhot, 01/12/2026.
// Pins OpenRouterClient's transport retry. A dropped or reset response stream ("Error while copying content to a
// stream", a connection reset) is a TRANSPORT failure that delivered no usable reply (Gabriel, 01/12/2026: such an
// error was killing a captive beat outright, read as if the model had refused). The client now retries that failure
// a few times with a short backoff, because it is transient and a fresh attempt usually completes. What must NOT
// change: a PERSISTENT transport failure still gives up (bounded attempts, never an infinite loop), and the happy
// path is a single call (no retry, no double-bill) -- a retry here can re-bill if the provider already generated the
// unreadable completion, so the bound matters. Timeouts, HTTP status errors and parse failures are not retried here
// and keep their own paths; those are covered by the other OpenRouter tests.

#region

using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using NpcMemoryService.Core.LlmClient.OpenRouter;
using NpcMemoryService.Core.Models;
using NUnit.Framework;

#endregion

namespace NpcMemoryServiceTests
{
   /// <summary>
   ///   A fake transport that throws a transport-style exception for its first <c>failFirst</c> calls, then answers
   ///   with a valid reply, and counts its invocations, so a test can prove the client retried without any network.
   /// </summary>
   internal sealed class FlakyTransportHandler : HttpMessageHandler
   {
      private readonly int _failFirst;

      public FlakyTransportHandler(int failFirst) => _failFirst = failFirst;

      public int CallCount { get; private set; }

      protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
      {
         CallCount++;
         if (CallCount <= _failFirst) throw new HttpRequestException("Error while copying content to a stream.");

         const string body = "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"A full reply.\"}," +
                             "\"finish_reason\":\"stop\"}]}";

         return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) {Content = new StringContent(body)});
      }
   }

   [TestFixture]
   public class OpenRouterTransportRetryTests
   {
      private static LlmRequest Request()
         => new() {
            SystemPrompt = "system",
            Messages = new[] {new LlmMessage(MessageRole.User, "hello")},
            Parameters = new LlmParameters {MaxTokens = 400}
         };

      // Stake: a single dropped stream must not kill the beat. The player (or the bench) was seeing "(no reply:
      // Error while copying content to a stream.)" and reading it as a refusal; a transient drop should be retried
      // and the real reply delivered.
      [Test]
      public async Task GIVEN_a_transient_transport_failure_WHEN_sending_THEN_it_retries_and_succeeds()
      {
         var handler = new FlakyTransportHandler(failFirst: 1);
         var client = new OpenRouterClient(new HttpClient(handler), new OpenRouterConfig {Model = "test/model"});

         LlmResponse response = await client.CompleteAsync(Request());

         handler.CallCount.Should().Be(2);
         response.IsSuccess.Should().BeTrue();
         response.Content.Should().Be("A full reply.");
      }

      // Stake: a provider that is truly down must not loop or bill forever. The retry is bounded, so a persistent
      // transport failure gives up with the error after a fixed number of attempts.
      [Test]
      public async Task GIVEN_a_persistent_transport_failure_WHEN_sending_THEN_it_gives_up_after_the_bound()
      {
         var handler = new FlakyTransportHandler(failFirst: 99);
         var client = new OpenRouterClient(new HttpClient(handler), new OpenRouterConfig {Model = "test/model"});

         LlmResponse response = await client.CompleteAsync(Request());

         handler.CallCount.Should().Be(3);
         response.IsSuccess.Should().BeFalse();
         response.ErrorMessage.Should().Contain("copying content to a stream");
      }

      // Stake: the happy path must stay a single call, or every ordinary reply would risk a double-bill.
      [Test]
      public async Task GIVEN_a_clean_reply_WHEN_sending_THEN_there_is_no_retry()
      {
         var handler = new FlakyTransportHandler(failFirst: 0);
         var client = new OpenRouterClient(new HttpClient(handler), new OpenRouterConfig {Model = "test/model"});

         LlmResponse response = await client.CompleteAsync(Request());

         handler.CallCount.Should().Be(1);
         response.IsSuccess.Should().BeTrue();
      }
   }
}
