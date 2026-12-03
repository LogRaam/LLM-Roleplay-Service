// Code written by Gabriel Mailhot, 23/06/2026.

#region

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NpcMemoryService.Core.Models;

#endregion

namespace NpcMemoryService.Core.LlmClient.OpenRouter
{
   /// <summary>
   ///   Maps our internal protocol to OpenRouter's OpenAI-compatible API.
   ///   The caller owns the <see cref="HttpClient" /> lifetime.
   ///   Prompt caching: the system message is sent as a content array with a
   ///   <c>cache_control</c> breakpoint, signaling that the system prompt is
   ///   a cacheable prefix. Providers that support caching (Anthropic, partially
   ///   OpenAI) honor this; others ignore it gracefully.
   /// </summary>
   public sealed class OpenRouterClient : ILlmClient
   {
      private readonly OpenRouterConfig _config;
      private readonly HttpClient _httpClient;

      // Set once this endpoint has refused a request that turned reasoning off (LapitaPolata, 19/10/2026): from then
      // on a call that asks for it off is sent at the lowest effort at once, instead of failing first every time.
      private volatile bool _reasoningOffRefused;

      /// <summary>
      ///   The effort a call that wanted reasoning OFF is sent with when the model cannot turn it off. Low, not the
      ///   model's default: cost bench 24/10/2026, Gemini 3.8 Flash as interpreter, left to its default, thought about
      ///   1,000 tokens per reading, overran the interpreter's 900 and was asked twice (561 calls for 302 readings,
      ///   20.5 s and $0.012 each); at "low" it thought about 40 and answered at once. Gabriel (24/10/2026): "sachant
      ///   que Gemini refuse le off, on devrait de toute façon forcer à low avec ce modèle." Low is also the lowest
      ///   effort GLM accepts ("use low, high or max", LapitaPolata).
      /// </summary>
      internal const string LowestAcceptedEffort = "low";

      /// <summary>
      ///   Models known to refuse reasoning off, sent at <see cref="LowestAcceptedEffort" /> from their first call:
      ///   the Gemini 3 family and Gemini 2.5 Pro ("Reasoning is mandatory for this endpoint and cannot be disabled").
      ///   Any other model that refuses is learned on its first refusal.
      /// </summary>
      internal static bool RefusesReasoningOff(string? model)
         => model != null && (model.IndexOf("gemini-3", StringComparison.OrdinalIgnoreCase) >= 0
                              || model.IndexOf("gemini-2.5-pro", StringComparison.OrdinalIgnoreCase) >= 0);

      public OpenRouterClient(HttpClient httpClient, OpenRouterConfig config)
      {
         _httpClient = httpClient;
         _config = config;
      }

      /// <summary>
      ///   Optional seat beside the wire: sees every request as it is sent, including where the cache
      ///   breakpoint fell. Null by default and null in normal play — nothing is built, measured or
      ///   allocated for it unless somebody is listening. See <see cref="ILlmWireObserver" />.
      /// </summary>
      public ILlmWireObserver? WireObserver { get; set; }

      /// <summary>
      ///   Optional seat that sees every attempt with what it cost, retries included. Null in normal play. See
      ///   <see cref="ILlmUsageObserver" />.
      /// </summary>
      public ILlmUsageObserver? UsageObserver { get; set; }

      /// <summary>
      ///   Optional seat that sees each finished exchange, request and response (the host's player report). Null by default.
      ///   See <see cref="ILlmExchangeObserver" />.
      /// </summary>
      public ILlmExchangeObserver? ExchangeObserver { get; set; }

      private string ChatCompletionsUrl =>
         _config.ResolveBaseUrl().TrimEnd(trimChars: '/') + "/chat/completions";

      public async Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken ct = default)
      {
         LlmResponse response = await CompleteCoreAsync(request, ct).ConfigureAwait(false);

         ILlmExchangeObserver? observer = ExchangeObserver;
         if (observer != null)
            try { observer.OnExchange(request, response, ModelFor(request)); }
            catch { /* a diagnostic never fails a player's conversation */ }

         return response;
      }

      private async Task<LlmResponse> CompleteCoreAsync(LlmRequest request, CancellationToken ct)
      {
         bool asksReasoningOff = IsOff(EffectiveReasoning(request));
         if (asksReasoningOff && (_reasoningOffRefused || RefusesReasoningOff(ModelFor(request))))
         {
            request = RebuildAtLowestEffort(request);
            asksReasoningOff = false;
         }

         LlmResponse response = await SendAndReportAsync(request, ct).ConfigureAwait(false);

         // A model whose reasoning cannot be turned off refuses a request that turns it off (Thoragoros1, 06/10/2026,
         // Gemini 3.7 Flash: HTTP 400 "Reasoning is mandatory for this endpoint and cannot be disabled", so no deed was
         // ever recorded). The interpreter and the housekeeping calls send it off on purpose; on that refusal, ask once
         // more at the lowest effort the model accepts (see LowestAcceptedEffort), and carry on from that
         // answer (the truncation retry below included). LapitaPolata (19/10/2026, glm-5.3-flash, OpenAI-Compatible,
         // effort "low"): the refusal came in Chinese (code 1210, "this model always thinks, use low, high or max"), so
         // the English match missed it and every memory compression and summary failed. A refusal is now any HTTP 400
         // answering a request that turned reasoning off, whatever its language. The second ask goes at the lowest
         // effort (see LowestAcceptedEffort), never the model's default, which thinks past a background call's budget.
         if (!response.IsSuccess && asksReasoningOff && IsReasoningOffRefusal(response.ErrorMessage))
         {
            _reasoningOffRefused = true;
            request = RebuildAtLowestEffort(request);
            response = await SendAndReportAsync(request, ct).ConfigureAwait(false);
         }

         // One retry when the provider cut the reply off by output length, by its CONTENT FILTER, or
         // returned an empty reply outright. Some models (notably certain DeepSeek deployments) truncate
         // a reply mid-sentence; a moderated host can stop generation partway with finish_reason
         // "content_filter" (the reply arrives cut mid-act, which players read as the MOD censoring);
         // a fresh generation usually completes (sampling differs roll to roll). Reasoning models
         // (MiMo, GLM, R1...) can also return an empty content with finish_reason "stop" when the
         // template closes on reasoning alone; an empty chat reply is never legitimate, so it earns
         // the same retry. Bounded to a single retry so a model that always truncates cannot loop
         // or double-bill. AllowTruncationRetry=false skips this whole block regardless of the reply, so a
         // caller that wants to fail FAST on the first incomplete reply (the mod's PROSE call, whose own
         // fallback takes over from here) never pays for it.
         if (request.Parameters.AllowTruncationRetry && response.IsSuccess && (IsLengthTruncated(response.FinishReason) || IsContentFiltered(response.FinishReason) || string.IsNullOrWhiteSpace(response.Content)))
         {
            // A reply that hit the completion cap, EMPTY or cut mid-sentence, means the budget ran out before
            // the prose finished: a reasoning model spent it thinking (some, notably certain DeepSeek
            // deployments, reason INTERNALLY even when reasoning is set OFF, so the visible reply is a couple of
            // words or stops mid-act), or the prose genuinely ran long. A fresh roll at the SAME budget just
            // truncates again, so retry with DOUBLE the budget to leave room for the thinking AND the full reply.
            // A content-filter cut is not a budget problem, so it keeps the original budget (the filter trips at
            // a different point each roll).
            bool budgetExhausted = string.IsNullOrWhiteSpace(response.Content) || IsLengthTruncated(response.FinishReason);
            LlmRequest retryRequest = budgetExhausted ? RebuildForBiggerBudget(request) : request;

            LlmResponse retry = await SendAndReportAsync(retryRequest, ct).ConfigureAwait(false);

            if (retry.IsSuccess && !string.IsNullOrEmpty(retry.Content))
            {
               // Prefer the retry even if also truncated, it's no worse. EXCEPT after a content-filter
               // cut: the filter trips at a different point each roll, so keep whichever roll carried
               // FURTHER before being stopped. Stamped WasRetried so the host can log real retry
               // frequency (token counts alone cannot reveal it).
               bool originalCarriedFurther = IsContentFiltered(response.FinishReason)
                                             && response.Content != null
                                             && response.Content.Length > retry.Content.Length;

               return new LlmResponse {
                  Content = originalCarriedFurther ? response.Content! : retry.Content,
                  IsSuccess = true,
                  // Both rolls were billed: the usage is their sum, never the retry's alone (fearente, 24/10/2026).
                  Usage = LlmUsage.Sum(response.Usage, retry.Usage),
                  FinishReason = originalCarriedFurther ? response.FinishReason : retry.FinishReason,
                  WasRetried = true
               };
            }

            // Retry failed: keep any text the ORIGINAL carried (a truncated beat still beats an error); only a
            // truly empty original falls through to the hard failure.
            if (!string.IsNullOrWhiteSpace(response.Content))
               return new LlmResponse {
                  Content = response.Content!, IsSuccess = true, Usage = LlmUsage.Sum(response.Usage, retry.Usage),
                  FinishReason = response.FinishReason, WasRetried = response.WasRetried
               };

            return Failure("The model spent its entire reply budget on internal reasoning twice and produced " +
                           "no text (reasoning models such as MiMo, GLM, or DeepSeek think at length before writing). " +
                           "Lower the Reasoning Effort in Mod Options, or use a model that reasons less." +
                           (retry.ErrorMessage != null ? $" Last error: {retry.ErrorMessage}" : string.Empty));
         }

         return response;
      }

      #region private

      /// <summary>
      ///   Maps a reasoning keyword to OpenRouter's <c>reasoning</c> object, or null to omit it
      ///   entirely (the model's default). <c>off/none/disabled</c> turns reasoning off;
      ///   <c>minimal/low/medium/high</c> sets the effort level.
      /// </summary>
      private static object? BuildReasoning(string? setting)
      {
         if (string.IsNullOrWhiteSpace(setting)) return null;
         string keyword = setting!.Trim().ToLowerInvariant();
         switch (keyword)
         {
            case "off":
            case "none":
            case "disabled":
            case "false":
               return new {enabled = false};
            case "minimal":
            case "low":
            case "medium":
            case "high":
               return new {effort = keyword};
            default: // "default" or anything unrecognized → let the model decide
               return null;
         }
      }

      /// <summary>
      ///   Maps the same reasoning keyword to the TOP-LEVEL OpenAI-style <c>reasoning_effort</c> STRING (what a
      ///   local OpenAI-compatible server such as Ollama honors; it ignores OpenRouter's <c>reasoning</c> object,
      ///   which let a reasoning model like Qwen3.5 Heretic burn the whole reply budget thinking). <c>off/none/
      ///   disabled/false</c> → <c>"none"</c>; <c>minimal/low/medium/high</c> → that word; anything else (incl.
      ///   <c>default</c>) → null to omit the field entirely, so an untouched setup sends nothing.
      /// </summary>
      internal static string? BuildReasoningEffort(string? setting)
      {
         if (string.IsNullOrWhiteSpace(setting)) return null;
         switch (setting!.Trim().ToLowerInvariant())
         {
            case "off":
            case "none":
            case "disabled":
            case "false":
               return "none";
            case "minimal":
            case "low":
            case "medium":
            case "high":
               return setting!.Trim().ToLowerInvariant();
            default:
               return null;
         }
      }

      /// <summary>The message of an error envelope, whether the server wrote it as a string or as an object with a message.</summary>
      internal static string ServerErrorText(JToken? error)
      {
         if (error == null || error.Type == JTokenType.Null) return string.Empty;
         if (error.Type == JTokenType.String) return (error.Value<string>() ?? string.Empty).Trim();
         string? message = error["message"]?.Type == JTokenType.String ? error["message"]!.Value<string>() : null;

         return (message ?? error.ToString(Newtonsoft.Json.Formatting.None)).Trim();
      }

      private static LlmResponse Failure(string message) => new() {Content = string.Empty, IsSuccess = false, ErrorMessage = message};

      private static bool IsLengthTruncated(string? finishReason)
         => string.Equals(finishReason, "length", StringComparison.OrdinalIgnoreCase);

      /// <summary>
      ///   True when the provider stopped generation because ITS content filter tripped: the reply arrives
      ///   cut mid-sentence with a "content_filter" finish reason (providers vary the exact spelling, so
      ///   the check is separator-insensitive; "moderation" is the other reported variant).
      /// </summary>
      internal static bool IsContentFiltered(string? finishReason)
      {
         if (string.IsNullOrEmpty(finishReason)) return false;

         string normalized = finishReason!.Replace("-", "").Replace("_", "").Trim();

         return string.Equals(normalized, "contentfilter", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "moderation", StringComparison.OrdinalIgnoreCase);
      }

      // ── Response parsing ──────────────────────────────────────────────────

      internal static LlmResponse ParseResponse(string json)
      {
         // Some endpoints stream the reply (SSE) even when we ask for a single object; rebuild it into the
         // standard envelope first so the rest of this method is unchanged. A non-streamed body passes through.
         if (ChatResponseTransformer.TryNormalizeStreamedResponse(json, out string normalized))
            json = normalized;

         try
         {
            JObject root = JObject.Parse(json);

            // Preserve the original contract: a body without choices[0].message.content
            // is a failure, not a silent empty success — an unexpected API error body
            // would otherwise read as an empty reply.
            JToken? message = root["choices"]?[0]?["message"];
            JToken? contentToken = message?["content"];

            if (contentToken == null || contentToken.Type == JTokenType.Null)
            {
               // A reasoning model (MiMo, GLM, R1...) can spend the entire completion budget
               // "thinking": the body then carries the reasoning text but a null content, with
               // finish_reason "length". Surface that as an EMPTY length-truncated success so
               // CompleteAsync's bigger-budget retry fires. Only a body with neither content
               // nor reasoning (an API error envelope) stays the original hard failure.
               string reasoningText = message?["reasoning"]?.Value<string>()
                                      ?? message?["reasoning_content"]?.Value<string>()
                                      ?? string.Empty;
               var cutReason = root["choices"]?[0]?["finish_reason"]?.Value<string>();

               if (reasoningText.Length > 0 && IsLengthTruncated(cutReason))
                  return new LlmResponse {Content = string.Empty, IsSuccess = true, FinishReason = cutReason};

               if (reasoningText.Length > 0)
                  return Failure($"The model produced only reasoning text and no reply (finish_reason: {cutReason ?? "unknown"}). " +
                                 "Lower the Reasoning Effort in Mod Options, or use a model that reasons less.");

               // An error envelope sent with HTTP 200 (LM Studio and other local servers do this, LICH.ab 03/12/2026):
               // the server's own words name the cause (a context too small, a model not loaded), so the player
               // sees them instead of a bare "no message content".
               string serverError = ServerErrorText(root["error"]);
               if (serverError.Length > 0) return Failure($"The server answered with an error: {serverError}");

               return Failure("Response contained no message content.");
            }

            // Reasoning models can also leak their chain-of-thought INLINE in the content as
            // <think>...</think> (nemotron and friends) instead of the separate field handled above;
            // strip it here so every consumer (chat replies, memory lines, captive scenes) is covered
            // at once. A trace cut off before its closing tag strips to EMPTY, which routes into
            // CompleteAsync's bigger-budget retry exactly like the separate-field case.
            string content = ReasoningTraceStripper.Strip(contentToken.Value<string>());

            // "length" here means the reply was cut off by the token limit — surfaced so
            // the host can log it and the one-shot retry above can fire.
            var finishReason = root["choices"]?[0]?["finish_reason"]?.Value<string>();

            return new LlmResponse {Content = content, IsSuccess = true, Usage = ReadUsage(root["usage"]), FinishReason = finishReason};
         }
         catch (Exception ex)
         {
            return Failure($"Failed to parse response: {ex.Message}. The endpoint did not return a single JSON " +
                           $"object (a streaming or non-OpenAI response?). Body began with: {Snippet(json)}");
         }
      }

      /// <summary>
      ///   The usage block, or null. LapitaPolata (Discord, 11/11/2026, 2.8.7): an endpoint wrote
      ///   <c>"completion_tokens_details": null</c> on every reply that did not reason; a JSON null is a JValue, not a C#
      ///   null, so indexing into it threw and the whole, valid reply was thrown away as "not a single JSON object" (14 in
      ///   one session). A child is read only from a real object, and the block is read apart from the reply: what a call
      ///   cost is never worth the reply itself.
      /// </summary>
      private static LlmUsage? ReadUsage(JToken? usageToken)
      {
         if (!(usageToken is JObject usageEl)) return null;

         try
         {
            int prompt = ReadIntOrNull(usageEl["prompt_tokens"]) ?? 0;
            int completion = ReadIntOrNull(usageEl["completion_tokens"]) ?? 0;

            // Cached token counts when reported by the provider.
            // OpenRouter normalizes these into the usage block.
            int? cachedRead = ReadIntOrNull(usageEl["cache_read_input_tokens"]) ?? ReadIntOrNull(usageEl["cached_tokens"]) ?? ReadChildIntOrNull(usageEl["prompt_tokens_details"], "cached_tokens");

            // What it cost and what it hid (OpenRouter, when asked with usage.include): the bill itself, the
            // tokens spent thinking, and the prompt written to cache. Read when present, never required.
            return new LlmUsage(prompt, completion) {
               CachedPromptTokens = cachedRead,
               Cost = ReadDoubleOrNull(usageEl["cost"]),
               ReasoningTokens = ReadChildIntOrNull(usageEl["completion_tokens_details"], "reasoning_tokens"),
               CacheWriteTokens = ReadChildIntOrNull(usageEl["prompt_tokens_details"], "cache_write_tokens")
            };
         }
         catch (Exception)
         {
            return null;
         }
      }

      /// <summary>A number under <paramref name="parent" />, read only when the parent is a real object (a JSON null is not).</summary>
      private static int? ReadChildIntOrNull(JToken? parent, string name) => parent is JObject obj ? ReadIntOrNull(obj[name]) : null;

      /// <summary>A short, single-line excerpt of a raw body, for diagnosing a non-JSON response.</summary>
      private static string Snippet(string? body)
      {
         if (string.IsNullOrEmpty(body)) return "(empty)";

         string oneLine = body!.Replace("\r", " ").Replace("\n", " ").Trim();

         // 600, not 160 (LapitaPolata, 11/11/2026): the cause sat past the first 160 characters of a body that WAS JSON.
         return oneLine.Length <= 600 ? oneLine : oneLine.Substring(0, 600) + "…";
      }

      private static double? ReadDoubleOrNull(JToken? token)
         => token != null && (token.Type == JTokenType.Integer || token.Type == JTokenType.Float)
            ? token.Value<double>()
            : null;

      private static int? ReadIntOrNull(JToken? token)
         => token != null && (token.Type == JTokenType.Integer || token.Type == JTokenType.Float)
            ? token.Value<int>()
            : null;

      // ── Request building ──────────────────────────────────────────────────

      private HttpRequestMessage BuildHttpRequest(LlmRequest request)
      {
         string json = JsonConvert.SerializeObject(ToWireFormat(request));

         Observe(request, json);

         var httpRequest = new HttpRequestMessage(HttpMethod.Post, ChatCompletionsUrl);
         httpRequest.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", _config.ResolveApiKey());
         httpRequest.Content = new StringContent(json, Encoding.UTF8, "application/json");

         // OpenRouter's app attribution: the player's activity page then names the mod beside each call.
         if (_config.ResolveIsOpenRouter())
         {
            if (!string.IsNullOrWhiteSpace(_config.AppUrl)) httpRequest.Headers.TryAddWithoutValidation("HTTP-Referer", _config.AppUrl);
            if (!string.IsNullOrWhiteSpace(_config.AppTitle))
            {
               // X-OpenRouter-Title is the current name of the header; X-Title is still read, for compatibility.
               httpRequest.Headers.TryAddWithoutValidation("X-OpenRouter-Title", _config.AppTitle);
               httpRequest.Headers.TryAddWithoutValidation("X-Title", _config.AppTitle);
            }
         }

         return httpRequest;
      }

      /// <summary>
      ///   Hands the outgoing request to the observer, if there is one, describing it the way its COST is
      ///   decided: which part carried the breakpoint, which part is sent fresh, and how much of the body is
      ///   conversation rather than prompt.
      ///
      ///   Guarded absolutely. A diagnostic must never be able to fail a player's conversation, so anything
      ///   the observer raises dies here — including the split computation itself, which reads a prompt this
      ///   client did not build.
      /// </summary>
      private void Observe(LlmRequest request, string json)
      {
         ILlmWireObserver? observer = WireObserver;

         if (observer == null) return;

         try
         {
            bool caching = _config.ResolveUseSystemPromptCaching();
            string? stable = caching ? SplitPrefix(request) : null;

            observer.OnRequest(new LlmWireSnapshot {
               Model = request.ModelOverride ?? _config.ResolveModel(),
               Subject = request.Subject,
               CachingRequested = caching,
               StablePrefix = stable,
               DynamicTail = stable == null
                  ? request.SystemPrompt
                  : request.SystemPrompt.Substring(stable.Length),
               MessageChars = MessageChars(request),
               MessageCount = request.Messages?.Count ?? 0,
               Json = json,
               Request = request
            });
         }
         catch
         {
            // A broken observer is not a broken conversation.
         }
      }

      /// <summary>
      ///   A short stable name for a cacheable prefix (the first 16 hex digits of its SHA-256), or null without one.
      ///   It names the prompt, never its content.
      /// </summary>
      internal static string? PromptCacheKey(string? stablePrefix)
      {
         if (string.IsNullOrEmpty(stablePrefix)) return null;

         using (var sha = System.Security.Cryptography.SHA256.Create())
         {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(stablePrefix));
            var sb = new StringBuilder("cr-", 19);
            for (var i = 0; i < 8; i++) sb.Append(hash[i].ToString("x2"));

            return sb.ToString();
         }
      }

      /// <summary>
      ///   The prefix this request will actually be sent with — the same test BuildSystemMessage applies,
      ///   so the observer reports what goes on the wire rather than what was intended.
      /// </summary>
      private static string? SplitPrefix(LlmRequest request)
      {
         string? stable = request.StableSystemPrompt;

         return !string.IsNullOrEmpty(stable)
             && request.SystemPrompt.Length > stable!.Length
             && request.SystemPrompt.StartsWith(stable, StringComparison.Ordinal)
                   ? stable
                   : null;
      }

      private static int MessageChars(LlmRequest request)
      {
         if (request.Messages == null) return 0;

         var total = 0;

         foreach (LlmMessage message in request.Messages)
            total += message?.Content?.Length ?? 0;

         return total;
      }

      /// <summary>
      ///   Builds the system message. With caching off, a plain OpenAI string (maximally portable). With
      ///   caching on and a stable prefix supplied, two text blocks — the stable prefix carrying the
      ///   <c>cache_control: ephemeral</c> breakpoint, then the per-turn dynamic tail sent fresh — so the
      ///   cache survives the encounter/day changing each turn. Without a split, the whole prompt is the
      ///   cached block (prior behaviour). Anthropic/OpenRouter honour the array form; others ignore it.
      /// </summary>
      private object BuildSystemMessage(LlmRequest request)
      {
         if (!_config.ResolveUseSystemPromptCaching())
            return new {role = "system", content = request.SystemPrompt};

         // The SAME test the observer reports on, deliberately one function: two copies of this rule would
         // let a wire report drift away from the wire it is reporting on, which is the whole failure the
         // prompt-cache guard exists to prevent.
         string? stable = SplitPrefix(request);

         if (stable != null)
            return new {
               role = "system",
               content = new object[] {
                  new {type = "text", text = stable, cache_control = new {type = "ephemeral"}},
                  new {type = "text", text = request.SystemPrompt.Substring(stable.Length)}
               }
            };

         return new {
            role = "system",
            content = new object[] {
               new {type = "text", text = request.SystemPrompt, cache_control = new {type = "ephemeral"}}
            }
         };
      }


      /// <summary>
      ///   The same call, with room to finish. Only the completion budget changes.
      ///
      ///   Named and extracted (17/09/2026) because it is a HAND-REBUILT object, and a hand-rebuilt object is
      ///   a list of things somebody remembered rather than a copy. It has now lost a setting twice: first the
      ///   anti-repetition penalty, on exactly the retries most likely to ramble, and then — under a comment
      ///   promising every other setting was carried across untouched — the reasoning dial, on every
      ///   housekeeping call in the mod, which are the calls most likely to reach here at all.
      ///
      ///   With a name it has a test (TruncationRetryCarriesSettingsTests), and the next field added to
      ///   LlmParameters has somewhere to be noticed.
      /// </summary>
      /// <summary>
      ///   True when a request that turned reasoning off was refused: the English "reasoning is mandatory", or any
      ///   HTTP 400, since providers word it in their own language (GLM answers in Chinese, code 1210). A 400 for
      ///   another cause costs one quick extra refusal, never a wrong answer.
      /// </summary>
      internal static bool IsReasoningOffRefusal(string? error)
         => error != null && (error.IndexOf("reasoning is mandatory", StringComparison.OrdinalIgnoreCase) >= 0
                              || error.StartsWith("HTTP 400", StringComparison.Ordinal));

      /// <summary>The reasoning keyword this request goes out with: its own override, else the player's dial.</summary>
      private string? EffectiveReasoning(LlmRequest request)
         => !string.IsNullOrWhiteSpace(request.Parameters?.ReasoningOverride) ? request.Parameters!.ReasoningOverride : _config.ResolveReasoning();

      private static bool IsOff(string? keyword)
         => keyword != null && (BuildReasoningEffort(keyword) == "none");

      /// <summary>
      ///   The same request at <see cref="LowestAcceptedEffort" />: a call that wanted no reasoning at all gets as
      ///   little as the model allows, whatever the player's dial for the prose.
      /// </summary>
      private static LlmRequest RebuildAtLowestEffort(LlmRequest request)
         => Rebuild(request, request.Parameters.MaxTokens, LowestAcceptedEffort);

      private static LlmRequest RebuildForBiggerBudget(LlmRequest request)
         => Rebuild(request, request.Parameters.MaxTokens * 2, request.Parameters.ReasoningOverride);

      private static LlmRequest Rebuild(LlmRequest request, int maxTokens, string? reasoningOverride)
         => new LlmRequest {
                  Messages = request.Messages,
                  Parameters = new LlmParameters {
                     MaxTokens = maxTokens,
                     Creativity = request.Parameters.Creativity,
                     // Carry every OTHER generation setting across untouched: only the budget is being
                     // changed here. Rebuilding the object silently dropped the anti-repetition penalty on
                     // exactly the retries most likely to ramble.
                     PresencePenalty = request.Parameters.PresencePenalty,

                     // And the reasoning dial, which this comment claimed to carry and did not (audit,
                     // 16/09/2026). ReasoningOverride = "off" is set by every housekeeping call in the mod —
                     // the conversation and letter summarizers, the memory and transcript compressors, the
                     // claim and engagement extractors, the strategic assessment — because none of them wants
                     // chain-of-thought and all of them have a tight structured budget. Which makes them the
                     // calls MOST likely to hit this retry, and they were coming back with the global dial
                     // switched back on: double the budget AND reasoning tokens eating it, on a call whose
                     // whole point was to be cheap and mechanical. The exact failure the override exists to
                     // prevent, reached through the door marked "carried across untouched".
                     ReasoningOverride = reasoningOverride,

                     // Likewise the truncation flag. A caller that asked to fail FAST on an incomplete reply
                     // (the Prose+Interpreter prose call, which has its own fallback) must not have that
                     // decision silently reversed by the very retry it opted out of.
                     AllowTruncationRetry = request.Parameters.AllowTruncationRetry
                  },
                  StableSystemPrompt = request.StableSystemPrompt,
                  SystemPrompt = request.SystemPrompt,
                  Subject = request.Subject,
                  // Carry the per-request model override across the retry too, or the bigger-budget retry
                  // would silently fall back to the resolved model on exactly the extractor calls that set it.
                  ModelOverride = request.ModelOverride,
                  OmitProviderPin = request.OmitProviderPin
         };

      /// <summary>One attempt, handed to the usage observer (if any) once answered. The observer can never fail it.</summary>
      private async Task<LlmResponse> SendAndReportAsync(LlmRequest request, CancellationToken ct)
      {
         LlmResponse response = await SendOnceAsync(request, ct).ConfigureAwait(false);
         ILlmUsageObserver? observer = UsageObserver;
         if (observer == null) return response;

         try { observer.OnAttempt(ModelFor(request), response); }
         catch
         {
            // a diagnostic must never fail a player's conversation
         }

         return response;
      }

      private string ModelFor(LlmRequest request)
         => string.IsNullOrWhiteSpace(request.ModelOverride) ? _config.ResolveModel() ?? string.Empty : request.ModelOverride!.Trim();

      private async Task<LlmResponse> SendOnceAsync(LlmRequest request, CancellationToken ct)
      {
         // A TRANSPORT failure (a dropped or reset response stream: "Error while copying content to a stream", a
         // connection reset) is transient and delivered NO usable reply, so it is retried a few times with a short
         // backoff (Gabriel, 01/12/2026: such an error was killing a captive beat outright). NOT retried here: a
         // caller cancellation (propagated), our own timeout (a slow model just times out again, handled below), an
         // HTTP status error, or a parse failure -- those return at once. A retry may re-bill if the provider had
         // already generated the (unreadable) completion, so it is bounded to a few attempts.
         const int maxTransportAttempts = 3;

         for (var attempt = 1;; attempt++)
         {
            // Enforce the timeout ourselves with a linked source, independent of HttpClient.Timeout (which the
            // host sets high so this governs). A long prompt on a slow/reasoning model is the usual cause of the
            // "A task was canceled" the player sees at the HttpClient default -- now it is configurable + named.
            // A fresh source per attempt, so each retry gets the full timeout.
            int timeoutSeconds = _config.ResolveTimeoutSeconds();
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            try
            {
               using HttpRequestMessage httpRequest = BuildHttpRequest(request);
               using HttpResponseMessage? httpResponse = await _httpClient.SendAsync(httpRequest, timeoutCts.Token)
                                                                          .ConfigureAwait(false);

               string? responseJson = await httpResponse.Content
                                                        .ReadAsStringAsync()
                                                        .ConfigureAwait(false);

               if (!httpResponse.IsSuccessStatusCode) return Failure($"HTTP {(int) httpResponse.StatusCode}: {responseJson}");

               return ParseResponse(responseJson);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
               throw; // the CALLER cancelled (the chat closed or was replaced) -- propagate as before
            }
            catch (OperationCanceledException)
            {
               // OUR timeout fired (or HttpClient's) rather than a caller cancellation -- turn it into a clear,
               // actionable failure instead of the opaque "A task was canceled". Not retried: a slow model times out again.
               return Failure($"The model did not respond within {timeoutSeconds}s. Try a faster model, a shorter " +
                              "message, or raise 'LLM Response Timeout' in Mods -> Mod Options -> Calradia Remembers.");
            }
            catch (Exception ex)
            {
               if (attempt >= maxTransportAttempts) return Failure(ex.Message);

               // Short backoff, then retry the transport failure. Honours caller cancellation during the wait.
               await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt), ct).ConfigureAwait(false);
            }
         }
      }

      /// <summary>
      ///   Translates our <see cref="LlmRequest" /> into the provider's
      ///   OpenAI-compatible format. When system-prompt caching is enabled
      ///   (OpenRouter), the system message is a content array marking a
      ///   cacheable prefix via <c>cache_control: ephemeral</c>. When disabled
      ///   (providers that reject the array form, e.g. NanoGPT), it is sent as a
      ///   plain OpenAI string — the maximally-portable form.
      /// </summary>
      internal object ToWireFormat(LlmRequest request)
      {
         var messages = new List<object> {BuildSystemMessage(request)};

         // A strict chat template refuses a sequence that does not alternate after the system message, and CR
         // legitimately produces one: a room of witnesses writes several user turns in a row, and a chat opened
         // from vanilla dialogue starts with the NPC. The aggregators normalise it silently; a local server
         // applying the model's own Jinja does not, and answers with a 500 nobody can read (Nexus, 2026-09-11).
         // Normalised HERE, at the wire, for every provider alike: one road, so the two cannot drift.
         foreach (LlmMessage msg in MessageAlternationPolicy.Normalize(request.Messages))
            messages.Add(new {
               role = msg.Role == MessageRole.User
                  ? "user"
                  : "assistant",
               content = msg.Content
            });

         // A non-blank per-request override wins for this one call; otherwise the client's normally-resolved
         // model. This is what lets a single extractor call target a cheaper model with no global state change.
         string model = ModelFor(request);

         var payload = new Dictionary<string, object> {
            ["model"] = model,
            ["messages"] = messages,
            // Explicitly non-streaming: we parse one JSON object, not an SSE "data: ..." chunk stream. Some
            // OpenAI-compatible providers (e.g. Chub) stream by default, which would arrive as unparseable text.
            ["stream"] = false
         };

         // Ask OpenRouter for the bill with each answer (usage.cost), so a call can be priced as it happens. Only on
         // OpenRouter itself: another OpenAI-compatible server may refuse a field it does not know.
         if (_config.ResolveIsOpenRouter()) payload["usage"] = new Dictionary<string, object> {["include"] = true};

         // Which server holds this prompt's cache. Grok keeps a prompt cached on one server and finds it again only when
         // told where to look: probed 24/10/2026 on OpenRouter, the first reply after a scene opener (same 16,000-token
         // prefix, a different message list) read 128 cached tokens in 3 tries out of 3 and paid $0.020; with this key,
         // 16,256 in 3 out of 3, for $0.0035. Same prefix, same key: one per character's stable prompt, one for the
         // interpreter. Only on OpenRouter, where every model the cost bench measured accepts it.
         string? cacheKey = _config.ResolveIsOpenRouter() ? PromptCacheKey(SplitPrefix(request)) : null;
         if (cacheKey != null) payload["prompt_cache_key"] = cacheKey;

         // The OpenAI reasoning models (gpt-5*, o1/o3/o4*), reached directly, reject "max_tokens" (they want
         // "max_completion_tokens") and refuse a custom "temperature". The host's policy decides the shape;
         // aggregators (OpenRouter/NanoGPT) normalize, so for them this stays the classic max_tokens+temperature.
         ChatParameterOptions options = _config.ResolveParameterOptions();
         payload[options.UseMaxCompletionTokens ? "max_completion_tokens" : "max_tokens"] = request.Parameters.MaxTokens;
         if (options.IncludeTemperature) payload["temperature"] = (double) request.Parameters.Creativity;

         // Audit M13: the one anti-repetition lever that also reaches weak models, which ignore the prompt's
         // "never repeat a gesture or phrase". Sent only when the host asked for it AND the endpoint accepts
         // custom sampling at all (the same signal temperature rides on: the OpenAI reasoning models reject
         // both). At zero the field is omitted entirely, so every existing provider keeps its exact payload.
         if (options.IncludeTemperature && request.Parameters.PresencePenalty > 0f)
            payload["presence_penalty"] = (double) request.Parameters.PresencePenalty;

         // Reasoning control: lowering or disabling reasoning cuts moralizing refusals on consensual adult
         // fiction, and stops a local reasoning model from spending the whole reply budget thinking. The keyword
         // is the same; only the WIRE SHAPE differs by endpoint. OpenRouter reads its own "reasoning" object; a
         // local OpenAI-compatible server (Ollama) reads the top-level "reasoning_effort" string and ignores the
         // object. Emit exactly ONE of the two so neither backend receives a field it silently drops.
         // A per-request override (LlmParameters.ReasoningOverride) wins over the global dial: a housekeeping
         // call (memory compression, the summarizers) forces reasoning off this way so it never burns its whole
         // reply budget on internal reasoning, regardless of what the player set globally. Only the KEYWORD is
         // overridden here; the wire shape stays whatever the endpoint resolves (that is not a per-request choice).
         string? reasoningKeyword = !string.IsNullOrWhiteSpace(request.Parameters?.ReasoningOverride)
            ? request.Parameters!.ReasoningOverride
            : _config.ResolveReasoning();
         if (_config.ResolveReasoningAsEffortString())
         {
            string? effort = BuildReasoningEffort(reasoningKeyword);
            if (effort != null) payload["reasoning_effort"] = effort;
         }
         else
         {
            object? reasoning = BuildReasoning(reasoningKeyword);
            if (reasoning != null) payload["reasoning"] = reasoning;
         }

         // OpenRouter provider routing: pin the request to specific providers, in the player's chosen order.
         // Several providers moderate their own OUTPUT and cut generation the moment profanity appears, which
         // arrives as a reply chopped mid-sentence. Omitted entirely when nothing is pinned, so every other
         // OpenAI-compatible endpoint keeps receiving exactly the payload it received before.
         //
         // The pin belongs to the model the player configured. VonLemberg (Discord, 17/11/2026) asked that another mod's
         // request reach a model of its own: the player's providers may not host it, and a pin without fallbacks would
         // refuse every such call. Only a request that says so goes unpinned (OmitProviderPin, set by CrLlm); the mod's
         // own overrides (the prose fallback model) keep the pin exactly as before.
         string[] providerSlugs = request.OmitProviderPin ? new string[0] : _config.ResolveProviderSlugs();
         if (providerSlugs.Length > 0)
            payload["provider"] = new Dictionary<string, object> {
               ["order"] = providerSlugs,
               ["allow_fallbacks"] = _config.ResolveAllowProviderFallbacks()
            };

         return payload;
      }

      #endregion
   }
}