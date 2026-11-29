using System.Net.Http.Headers;
using System.Net.Http.Json;
using NetPress.Shared.Dtos;

namespace NetPress.Customer.Services;

public class DocumentsClientApi
{
    private readonly HttpClient _http;
    private readonly SessionJeton _jeton;

    public DocumentsClientApi(HttpClient http, SessionJeton jeton)
    {
        _http = http;
        _jeton = jeton;
    }

    private void Auth() =>
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jeton.Jwt);

    public async Task<List<CommandeClientDto>> CommandesAsync()
    {
        Auth();
        return await _http.GetFromJsonAsync<List<CommandeClientDto>>("api/mes-commandes") ?? new();
    }

    public async Task<List<MesFactureDto>> FacturesAsync()
    {
        Auth();
        return await _http.GetFromJsonAsync<List<MesFactureDto>>("api/mes-factures") ?? new();
    }

    public async Task<List<MesPaiementDto>> PaiementsAsync()
    {
        Auth();
        return await _http.GetFromJsonAsync<List<MesPaiementDto>>("api/mes-paiements") ?? new();
    }

    public async Task<byte[]> PdfAsync(string url)
    {
        Auth();
        return await _http.GetByteArrayAsync(url);
    }
}