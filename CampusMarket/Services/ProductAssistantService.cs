using CampusMarket.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text;
using System.Text.Json;

namespace CampusMarket.Services;

public class ProductAssistantService
{
    private const string FallbackMessage = "Momentan nu avem detalii despre acest aspect.";

    private readonly ApplicationDbContext _context;
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;

    public ProductAssistantService(
        ApplicationDbContext context,
        HttpClient httpClient,
        IConfiguration config)
    {
        _context = context;
        _httpClient = httpClient;
        _config = config;
    }

    public async Task<string> AskAsync(int listingId, string question)
    {
        var listing = await _context.Listings
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == listingId);

        if (listing == null || string.IsNullOrWhiteSpace(question))
        {
            return FallbackMessage;
        }

        var faqs = await _context.ListingFaqs
            .AsNoTracking()
            .Where(f => f.ListingId == listingId)
            .OrderByDescending(f => f.CreatedAt)
            .Take(20)
            .ToListAsync();

        var apiKey = _config["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return FallbackMessage;
        }

        var faqSection = faqs.Count == 0
            ? "Nu există întrebări frecvente salvate pentru acest anunț."
            : string.Join("\n", faqs.Select(f => $"- Întrebare: {f.Question}\n  Răspuns: {f.Answer}"));

        var prompt =
            "Ești asistentul de produs «Product Assistant» pentru platforma Campus Market. " +
            "Răspunde în limba română, scurt, clar și politicos, STRICT pe baza informațiilor de mai jos.\n" +
            "Regulă obligatorie: dacă răspunsul nu reiese clar din titlu, descriere, stare, preț, stoc sau FAQ, " +
            $"răspunde EXACT cu fraza: \"{FallbackMessage}\" fără să inventezi nimic.\n\n" +
            $"Date anunț:\n" +
            $"- Titlu: {listing.Title}\n" +
            $"- Preț: {listing.Price:0.00} RON\n" +
            $"- Stoc: {listing.Stock}\n" +
            $"- Stare produs: {listing.Condition}\n" +
            $"- Descriere: {listing.Description}\n\n" +
            $"Întrebări frecvente (FAQ):\n{faqSection}\n\n" +
            $"Întrebarea utilizatorului: {question.Trim()}";

        var model = _config["Gemini:Model"] ?? "gemini-3.5-flash";
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            }
        };

        try
        {
            var jsonPayload = JsonSerializer.Serialize(payload);
            const int maxAttempts = 2;

            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
                using var response = await _httpClient.PostAsync(url, content);

                var isTransientStatus =
                    response.StatusCode == HttpStatusCode.ServiceUnavailable ||
                    response.StatusCode == HttpStatusCode.TooManyRequests;

                if (isTransientStatus && attempt < maxAttempts)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(800 * attempt));
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    return FallbackMessage;
                }

                var responseBody = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(responseBody);

                var text = doc.RootElement
                    .GetProperty("candidates")[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString();

                return string.IsNullOrWhiteSpace(text) ? FallbackMessage : text.Trim();
            }

            return FallbackMessage;
        }
        catch
        {
            return FallbackMessage;
        }
    }
}