using System;
using System.Text.Json;
using Watchdog;

const string endpoint = "https://example.org/insights";
using var req = Tracker.Request(endpoint, "wd_demo", "Buy", "/shop");
using var json = JsonDocument.Parse(await req.Content!.ReadAsStringAsync());
if (req.Method.Method != "POST" || json.RootElement.GetProperty("site").GetString() != "wd_demo"
    || json.RootElement.GetProperty("events")[0].GetProperty("name").GetString() != "Buy")
    throw new Exception("Invalid request");
foreach (var name in new[] { " ", new string('é', 41) })
{
    try
    {
        Tracker.Request(endpoint, "wd_demo", name, "/");
        throw new Exception("Invalid name accepted");
    }
    catch (ArgumentException) { }
}
