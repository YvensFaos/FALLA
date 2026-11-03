/*
 * Copyright (c) 2026 Yvens R Serpa [https://github.com/YvensFaos/]
 *
 * This work is licensed under the Creative Commons Attribution 4.0 International License.
 * To view a copy of this license, visit http://creativecommons.org/licenses/by/4.0/
 * or see the LICENSE file in the root directory of this repository.
 */

using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine.Networking;

namespace FALLA.Implementation
{
    [Serializable]
    internal class ClaudeMessage
    {
        public string role;
        public string content;
    }

    [Serializable]
    internal class ClaudeRequest
    {
        public string model;
        [JsonProperty("max_tokens")] public int maxTokens;
        public ClaudeMessage[] messages;
    }

    [Serializable]
    internal class ClaudeContent
    {
        public string type;      // "text" | "thinking" | "redacted_thinking"
        public string text;      // set only when type == "text"
        public string thinking;  // set only when type == "thinking"
        public string signature; // set only when type == "thinking"
    }

    [Serializable]
    internal class ClaudeResponse
    {
        public string id;
        public string type;
        public string role;
        public ClaudeContent[] content;
        public string model;
        [JsonProperty("stop_reason")] public string stopReason;
    }

    public class ClaudeLlm : BaseLlm
    {
        private readonly string _version;

        public ClaudeLlm(string apiKey, LlmConfig config) : base(apiKey, config)
        {
            var defaultConfig = GetDefaultConfig();
            if (string.IsNullOrEmpty(config.apiUrl))
            {
                apiUrl = defaultConfig.apiUrl;
            }

            _version = string.IsNullOrEmpty(config.version) ? defaultConfig.version : config.version;
        }

        public override async Task<LlmGenericResponse> SendRequest(string content)
        {
            var requestBody = new
            {
                model = config.model,
                messages = new[]
                {
                    new { role = "user", content }
                },
                max_tokens = MaxOutputTokens,
                output_config = new { effort = "low" }, 
            };

            var llmGenericResponse = await AttemptRequest(() =>
            {
                var request = new UnityWebRequest(apiUrl, "POST");
                var jsonBody = JsonConvert.SerializeObject(requestBody);
                if (!IsLocal())
                {
                    request.SetRequestHeader("x-api-key", apiKey);
                }

                request.SetRequestHeader("anthropic-version", _version);
                request.SetRequestHeader("Content-Type", "application/json");
                var bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                return request;
            });

            if (!llmGenericResponse.success)
            {
                return llmGenericResponse;
            }

            var result = llmGenericResponse.response;
            var response = JsonConvert.DeserializeObject<ClaudeResponse>(result);

            if (response?.content is not { Length: > 0 })
            {
                return new LlmGenericResponse(result, false);
            }

            string textResult = null;
            if (response.stopReason == "max_tokens")
            {
                return new LlmGenericResponse(result, false);
            }
            foreach (var block in response.content)
            {
                if (block.type != "text" || block.text == null) continue;
                textResult = block.text;
                break;
            }

            if (string.IsNullOrEmpty(textResult))
            {
                return new LlmGenericResponse(result, false);
            }

            ClearThinkingCache();
            return new LlmGenericResponse(textResult, true);
        }

        public static LlmConfig GetDefaultConfig()
        {
            var defaultClaude =
                new LlmConfig("", "", "https://api.anthropic.com/v1/messages", "claude-sonnet-4-5-20250929")
                {
                    version = "2023-06-01",
                };
            return defaultClaude;
        }
    }
}