using System.Net.Http.Json;

namespace IntegrationTests.Testing;

internal static class CancellationTokenHttpExtensions
{
    public static Task<HttpResponseMessage> GetAsyncCt(this HttpClient client, string? requestUri)
        => client.GetAsync(requestUri, TestContext.Current.CancellationToken);

    public static Task<HttpResponseMessage> DeleteAsyncCt(this HttpClient client, string? requestUri)
        => client.DeleteAsync(requestUri, TestContext.Current.CancellationToken);

    public static Task<HttpResponseMessage> PostAsyncCt(this HttpClient client, string? requestUri, HttpContent? content)
        => client.PostAsync(requestUri, content, TestContext.Current.CancellationToken);

    public static Task<HttpResponseMessage> PutAsyncCt(this HttpClient client, string? requestUri, HttpContent? content)
        => client.PutAsync(requestUri, content, TestContext.Current.CancellationToken);

    public static Task<HttpResponseMessage> SendAsyncCt(this HttpClient client, HttpRequestMessage request)
        => client.SendAsync(request, TestContext.Current.CancellationToken);

    public static Task<HttpResponseMessage> PostAsJsonAsyncCt<TValue>(this HttpClient client, string? requestUri, TValue value)
        => client.PostAsJsonAsync(requestUri, value, TestContext.Current.CancellationToken);

    public static Task<HttpResponseMessage> PutAsJsonAsyncCt<TValue>(this HttpClient client, string? requestUri, TValue value)
        => client.PutAsJsonAsync(requestUri, value, TestContext.Current.CancellationToken);

    public static Task<string> ReadAsStringAsyncCt(this HttpContent content)
        => content.ReadAsStringAsync(TestContext.Current.CancellationToken);
}
