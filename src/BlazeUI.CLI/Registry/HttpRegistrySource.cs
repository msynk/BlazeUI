namespace BlazeUI.Cli.Registry;

/// <summary>
/// Thrown when a remote registry file could not be fetched for a transport
/// reason (timeout, DNS failure, 5xx, or any non-404 HTTP error). This is
/// deliberately distinct from a genuine 404, which is surfaced as a missing
/// source (<c>ReadFile</c> returning <see langword="null"/>).
/// </summary>
public sealed class RegistryFetchException : Exception
{
    /// <summary>Creates the exception with a human-readable <paramref name="message"/>.</summary>
    public RegistryFetchException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// A registry served over HTTP(S): <c>--registry https://host/registry.json</c>.
/// Each item's <c>source</c> path is fetched relative to the registry URL base,
/// carrying the registry URL's own query string (so tokenized URLs keep working)
/// and never allowed to escape that base.
/// </summary>
public sealed class HttpRegistrySource : IRegistrySource
{
    // Refuse to buffer an unbounded response: a hostile or misconfigured server
    // must not be able to exhaust memory. 32 MiB is far above any real source.
    private const long MaxDownloadBytes = 32L * 1024 * 1024;

    // One process-wide client: the CLI is short-lived and this avoids socket
    // churn and disposable-field ceremony. The timeout guards every fetch.
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private readonly Uri _baseUri;
    private readonly string _query;

    private HttpRegistrySource(ComponentRegistry registry, Uri registryUri)
    {
        Registry = registry;
        _baseUri = new Uri(registryUri, ".");
        _query = registryUri.Query; // "" or "?token=..." - reattached to file requests
        Origin = registryUri.AbsoluteUri;
    }

    /// <summary>Whether <paramref name="reference"/> is an absolute http(s) URL.</summary>
    public static bool IsHttpUrl(string reference)
        => Uri.TryCreate(reference, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    /// <summary>Downloads and parses the registry at <paramref name="registryUri"/>.</summary>
    /// <exception cref="HttpRequestException">The registry could not be fetched.</exception>
    /// <exception cref="TaskCanceledException">The request timed out.</exception>
    /// <exception cref="FormatException">The response is not valid registry JSON.</exception>
    public static HttpRegistrySource Download(Uri registryUri)
    {
        ArgumentNullException.ThrowIfNull(registryUri);

        var json = GetStringBounded(registryUri);
        return new HttpRegistrySource(RegistryLoader.Parse(json), registryUri);
    }

    public ComponentRegistry Registry { get; }

    public string Origin { get; }

    public string? ReadFile(string sourcePath)
    {
        var fileUri = ResolveFileUri(sourcePath);

        try
        {
            using var response = Http.GetAsync(fileUri).GetAwaiter().GetResult();

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null; // genuine 404 - reported as a missing source
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new RegistryFetchException(
                    $"fetching '{fileUri}' failed with HTTP {(int)response.StatusCode} {response.ReasonPhrase}.");
            }

            return ReadBounded(response);
        }
        catch (HttpRequestException ex)
        {
            throw new RegistryFetchException($"could not reach '{fileUri}': {ex.Message}", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new RegistryFetchException($"fetching '{fileUri}' timed out.", ex);
        }
    }

    // Resolves a registry-relative source into an absolute URL under the base,
    // rejecting anything that would fetch off-base (absolute, scheme-relative,
    // or "../" escapes). The registry URL's query string is reattached so
    // tokenized registries authorize each file request.
    private Uri ResolveFileUri(string sourcePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);

        var normalized = sourcePath.Replace('\\', '/');

        // An absolute or scheme-relative source is never allowed: it could point
        // at an entirely different host.
        if (Uri.TryCreate(normalized, UriKind.Absolute, out _) || normalized.StartsWith("//", StringComparison.Ordinal))
        {
            throw new UnsafeRegistryPathException(
                $"Refusing off-base registry source '{sourcePath}': only files under the registry base URL "
                + $"'{_baseUri}' may be fetched.");
        }

        if (!Uri.TryCreate(_baseUri, normalized, out var candidate))
        {
            throw new UnsafeRegistryPathException($"Registry source '{sourcePath}' is not a valid relative path.");
        }

        // The resolved URL must stay under the registry base (same host/scheme/
        // port and a path that does not climb above it via "../").
        if (!_baseUri.IsBaseOf(candidate))
        {
            throw new UnsafeRegistryPathException(
                $"Refusing off-base registry source '{sourcePath}': it escapes the registry base URL '{_baseUri}'.");
        }

        return string.IsNullOrEmpty(_query)
            ? candidate
            : new Uri(candidate.GetLeftPart(UriPartial.Path) + _query);
    }

    private static string GetStringBounded(Uri uri)
    {
        using var response = Http.GetAsync(uri).GetAwaiter().GetResult();
        response.EnsureSuccessStatusCode();
        return ReadBounded(response);
    }

    // Reads the response body but refuses to buffer more than MaxDownloadBytes.
    private static string ReadBounded(HttpResponseMessage response)
    {
        if (response.Content.Headers.ContentLength is { } declared && declared > MaxDownloadBytes)
        {
            throw new RegistryFetchException(
                $"registry response is {declared} bytes, exceeding the {MaxDownloadBytes}-byte limit.");
        }

        using var stream = response.Content.ReadAsStreamAsync().GetAwaiter().GetResult();
        using var limited = new MemoryStream();
        var buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            total += read;
            if (total > MaxDownloadBytes)
            {
                throw new RegistryFetchException(
                    $"registry response exceeded the {MaxDownloadBytes}-byte download limit.");
            }

            limited.Write(buffer, 0, read);
        }

        return System.Text.Encoding.UTF8.GetString(limited.GetBuffer(), 0, (int)limited.Length);
    }
}
