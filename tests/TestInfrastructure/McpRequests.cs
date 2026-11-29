namespace Boilerplate.TestInfrastructure;

/// <summary>Raw JSON-RPC requests against <c>/mcp</c>, for tests that look at the wire.</summary>
public static class McpRequests
{
    /// <summary>Posts one JSON-RPC request and returns the <c>result</c> or <c>error</c> object.</summary>
    /// <param name="client">The client.</param>
    /// <param name="method">The JSON-RPC method, for example <c>tools/list</c>.</param>
    /// <param name="parameters">The parameters, or <see langword="null"/>.</param>
    /// <returns>The status code and the parsed JSON-RPC response, if any.</returns>
    public static async Task<(HttpStatusCode Status, JsonObject? Response)> SendAsync(HttpClient client, string method, JsonObject? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(client);

        JsonObject body = new() { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = method };
        if (parameters is not null)
        {
            body["params"] = parameters;
        }

        using HttpRequestMessage request = new(HttpMethod.Post, new Uri("/mcp", UriKind.Relative))
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");

        using HttpResponseMessage response = await client.SendAsync(request);
        string text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            return (response.StatusCode, null);
        }

        // The streamable HTTP transport answers a single message as one SSE event.
        string json = text.Split('\n')
            .Where(static line => line.StartsWith("data:", StringComparison.Ordinal))
            .Select(static line => line["data:".Length..].Trim())
            .DefaultIfEmpty(text)
            .First();
        return (response.StatusCode, JsonNode.Parse(json)!.AsObject());
    }
}
