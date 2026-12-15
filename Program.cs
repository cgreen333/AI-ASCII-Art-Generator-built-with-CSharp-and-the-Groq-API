using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Linq;

// Read the key saved on your computer.
string? apiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");

if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.WriteLine("GROQ_API_KEY was not found.");
    return;
}

// Get the subject from the user.
Console.Write("What would you like me to draw? ");
string? subject = Console.ReadLine();

if (string.IsNullOrWhiteSpace(subject))
{
    Console.WriteLine("Please enter something to draw.");
    return;
}

// Create the client that sends requests over the internet.
using HttpClient client = new HttpClient
{
    Timeout = TimeSpan.FromSeconds(45)
};

client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer", apiKey);

// Describe what we want the model to generate.
var request = new
{
    model = "openai/gpt-oss-120b",

    reasoning_effort = "low",
    max_completion_tokens = 4096,

    messages = new[]
{
    new
    {
        role = "system",
        content =
            "You are a professional ASCII drawer." +
            "Draw one recognizable ASCII illustration of the requested subject. " +
            "Choose a view that clearly shows its identifying features. " +
            "For animals, use a full-body side or three-quarter view " +
            "with natural animal proportions, not a human-shaped character. " +
            "Emphasize distinctive ears, snout, limbs, and tail where applicable. " +
            "Prioritize a clear outline over shading or decorative detail. " +
            "Use up to 60 columns and 18 rows. " +
            "Output only ASCII art, without explanations or code fences."
    },
    new
    {
        role = "user",
        content = subject
    }

    }
};

Console.WriteLine("\nGenerating...\n");

try
{
    using HttpResponseMessage response = await client.PostAsJsonAsync(
        "https://api.groq.com/openai/v1/chat/completions",
        request
    );

    string responseText = await response.Content.ReadAsStringAsync();

    if (!response.IsSuccessStatusCode)
    {
        Console.WriteLine($"HTTP status: {(int)response.StatusCode}");
        Console.WriteLine(responseText);
        return;
    }

    using JsonDocument document = JsonDocument.Parse(responseText);

    JsonElement choice = document.RootElement
        .GetProperty("choices")[0];

    string? animationText = choice
        .GetProperty("message")
        .GetProperty("content")
        .GetString();

    if (string.IsNullOrWhiteSpace(animationText))
    {
        Console.WriteLine("Groq returned no drawing text.");

        if (choice.TryGetProperty("finish_reason", out var reason))
        {
            Console.WriteLine($"Finish reason: {reason.GetString()}");
        }

        return;
    }

    string[] rows = animationText
    .Replace("\r", "")
    .Trim('\n')
    .Split('\n');

    int width = rows.Max(row => row.Length);
    int height = rows.Length;

    if (rows.All(string.IsNullOrWhiteSpace) ||
        rows.Any(row => row.Any(c => c < ' ' || c > '~')))
    {
        Console.WriteLine("The response was empty or contained non-ASCII characters.");
        return;
    }

    if (width >= Console.WindowWidth ||
        height > Console.WindowHeight - 2)
    {
        Console.WriteLine("Enlarge the console to reveal this drawing.");
        Console.WriteLine(animationText);
        return;
    }

    Console.Clear();
    Console.CursorVisible = false;

    try
    {
        // Draw each row in its proper position, starting at the bottom.
        for (int row = height - 1; row >= 0; row--)
        {
            Console.SetCursorPosition(0, row);
            Console.Write(rows[row]);

            await Task.Delay(80);
        }
    }
    finally
    {
        Console.CursorVisible = true;
        Console.SetCursorPosition(0, height);
    }
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"Connection failed: {ex.Message}");
}
catch (TaskCanceledException)
{
    Console.WriteLine("The request timed out. Try again.");
}
catch (JsonException)
{
    Console.WriteLine("The model returned invalid animation JSON. Try again.");
}
catch (KeyNotFoundException)
{
    Console.WriteLine("The response was missing animation data. Try again.");
}
Console.WriteLine("\nPress any key to exit.");
Console.ReadKey();

