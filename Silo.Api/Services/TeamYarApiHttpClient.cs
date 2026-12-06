using System.Net.Http.Headers;
using System.Text;

namespace Silo.Api.Services;

/// <summary>
/// The answer of TeamYar to a message.
/// </summary>
public sealed record TeamYarSendResult(int StatusCode, string Body);

/// <summary>
/// Sends the messages of Docs/teamyar-docs.md to TeamYar.
/// The address and the token come from the settings at call time (nothing here is logged or put in the URL).
/// It is synchronous because WmsBusiness methods are invoked by reflection and must return their result directly.
/// </summary>
public class TeamYarApiHttpClient(HttpClient httpClient)
{
    public TeamYarSendResult Post(string url, string token, string json)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = httpClient.Send(request);

        using var reader = new StreamReader(response.Content.ReadAsStream(), Encoding.UTF8);

        return new TeamYarSendResult((int)response.StatusCode, reader.ReadToEnd());
    }
}
