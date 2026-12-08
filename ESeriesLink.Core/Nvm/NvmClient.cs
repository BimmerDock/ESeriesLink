using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace ESeriesLink.Core.Nvm;

public enum NvmCommand
{
    Reserve,
    Release,
}

/// <summary>The outcome of a reservation command.</summary>
/// <param name="StatusCode">The HTTP status; null when the ICOM could not be reached.</param>
/// <param name="Body">The start of the ICOM's answer, for the log.</param>
/// <param name="Attempts">1, or 2 when the first attempt failed and was repeated.</param>
public sealed record NvmResult(NvmCommand Command, bool Success, int? StatusCode, string? Body, string? Error, int Attempts);

/// <summary>
/// Reserves and releases an ICOM through its nVM interface, the same way as the ITool Radar: an HTTP POST
/// (multipart/form-data) to <c>http://&lt;ICOM&gt;:5302/nVm</c> with the function name and a WDDX packet as a file part.
/// HTTP 200 means success. The owner is "EXPERT" and the channels are opened for any host and port (no host lock), so
/// EDIABAS on this PC (INPA, Tool32, NCS Expert, WinKFP) can use them. Only an EXPERT reservation can be released.
/// </summary>
public sealed class NvmClient(HttpClient? http = null) : IDisposable
{
    public const string Owner = "EXPERT";
    const string AllocateFunction = "nvmAllocateDevice";
    const string ReleaseFunction = "nvmReleaseDevice";
    const string AllocateFile = "com.nubix.nvm.commands.Allocate";
    const string ReleaseFile = "com.nubix.nvm.commands.Release";

    // No proxy: the ICOM is on the local network, a workshop proxy would only get in the way
    readonly HttpClient http = http ?? new HttpClient(new SocketsHttpHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(15) };
    readonly bool ownsHttp = http == null;

    /// <summary>The ITool Radar waits 5 seconds before its second attempt.</summary>
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(5);

    public int MaxAttempts { get; init; } = 2;

    public Task<NvmResult> ReserveAsync(Uri endpoint, CancellationToken cancel = default) =>
        RunAsync(NvmCommand.Reserve, endpoint, cancel);

    public Task<NvmResult> ReleaseAsync(Uri endpoint, CancellationToken cancel = default) =>
        RunAsync(NvmCommand.Release, endpoint, cancel);

    async Task<NvmResult> RunAsync(NvmCommand command, Uri endpoint, CancellationToken cancel)
    {
        NvmResult? result = null;
        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            if (attempt > 1)
                await Task.Delay(RetryDelay, cancel);
            result = await SendAsync(command, endpoint, attempt, cancel);
            if (result.Success)
                break;
        }
        return result!;
    }

    async Task<NvmResult> SendAsync(NvmCommand command, Uri endpoint, int attempt, CancellationToken cancel)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = BuildContent(command) };
        request.Headers.ExpectContinue = false;
        try
        {
            using var response = await http.SendAsync(request, cancel);
            string body = await response.Content.ReadAsStringAsync(cancel);
            if (body.Length > 2000)
                body = body[..2000];
            bool ok = response.StatusCode == HttpStatusCode.OK;
            return new NvmResult(command, ok, (int)response.StatusCode, body, ok ? null : $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}", attempt);
        }
        catch (HttpRequestException ex)
        {
            return new NvmResult(command, false, null, null, ex.Message, attempt);
        }
        catch (TaskCanceledException) when (!cancel.IsCancellationRequested)
        {
            return new NvmResult(command, false, null, null, "Timeout", attempt);
        }
    }

    /// <summary>
    /// The request body as Apache commons-httpclient 3.1 builds it for the ITool Radar: a text part "FunctionName" and a
    /// file part named after the command file, both with the same headers.
    /// </summary>
    internal static ByteArrayContent BuildContent(NvmCommand command)
    {
        string boundary = "----------------" + Guid.NewGuid().ToString("N")[..24];
        (string function, string file, string xml) = command == NvmCommand.Reserve
            ? (AllocateFunction, AllocateFile, AllocatePacket)
            : (ReleaseFunction, ReleaseFile, ReleasePacket);

        var body = new StringBuilder()
            .Append("--").Append(boundary).Append("\r\n")
            .Append("Content-Disposition: form-data; name=\"FunctionName\"\r\n")
            .Append("Content-Type: text/plain; charset=US-ASCII\r\n")
            .Append("Content-Transfer-Encoding: 8bit\r\n\r\n")
            .Append(function).Append("\r\n")
            .Append("--").Append(boundary).Append("\r\n")
            .Append("Content-Disposition: form-data; name=\"").Append(file).Append("\"; filename=\"").Append(file).Append("\"\r\n")
            .Append("Content-Type: application/octet-stream; charset=ISO-8859-1\r\n")
            .Append("Content-Transfer-Encoding: binary\r\n\r\n")
            .Append(xml).Append("\r\n")
            .Append("--").Append(boundary).Append("--\r\n");

        var content = new ByteArrayContent(Encoding.ASCII.GetBytes(body.ToString()));
        content.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
        return content;
    }

    const string WddxHeader =
        "<?xml version='1.0'?><!DOCTYPE wddxPacket SYSTEM 'http://www.openwddx.org/downloads/dtd/wddx_dtd_10.txt'><wddxPacket version='1.0'><header/><data><struct>";

    const string WddxFooter = "</struct></data></wddxPacket>";

    internal const string AllocatePacket = WddxHeader +
        "<var name='DeviceOwner'><string>" + Owner + "</string></var>" +
        "<var name='IfhClientIpAddr'><string>ANY_HOST</string></var>" +
        "<var name='IfhClientTcpPorts'><string>IP_PORT_ANY</string></var>" +
        WddxFooter;

    internal const string ReleasePacket = WddxHeader +
        "<var name='DeviceOwner'><string>" + Owner + "</string></var>" +
        WddxFooter;

    public void Dispose()
    {
        if (ownsHttp)
            http.Dispose();
    }
}
