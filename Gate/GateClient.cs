using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using ESD.Manager.Models;

namespace ESD.Manager.Gate;

public class GateClient
{
    private readonly HttpClient _http;
    private readonly ILogger<GateClient> _logger;

    public GateClient(HttpClient http, ILogger<GateClient> logger)
    {
        _http = http;
        _logger = logger;

        _http.Timeout = TimeSpan.FromSeconds(30);
    }

    // =====================================================
    // STATUS CHECK
    // =====================================================
    public async Task<bool> CheckStatusAsync(string ip)
    {
        try
        {
            var r = await _http.GetAsync($"http://{ip}/edit.htm");
            return r.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    // =====================================================
    // ADD / UPDATE
    // =====================================================
    public async Task<bool> AddOrUpdateUserAsync(string ip, string uid, string first, string last, string personal)
    {
        var form = new List<KeyValuePair<string, string>>
        {
            new("tid0", uid),
            new("trv0", first),
            new("trn0", last),
            new("per0", personal),
            new("abl0", "00.00.0000"),
            new("fri0", "0"),
            new("vol0", "100"),
            new("tet0", "0000")
        };

        var r = await _http.PostAsync($"http://{ip}/lernen.htm", new FormUrlEncodedContent(form));
        return r.IsSuccessStatusCode;
    }

    // =====================================================
    // DELETE
    // =====================================================
    public async Task<bool> DeleteUserAsync(string ip, string uid)
    {
        var form = new List<KeyValuePair<string, string>>
        {
            new("del0", "1"),
            new("tid0", uid)
        };

        var r = await _http.PostAsync($"http://{ip}/edit.htm", new FormUrlEncodedContent(form));
        return r.IsSuccessStatusCode;
    }

    // =====================================================
    // 🔥 GET START INDEX (important!)
    // =====================================================
    private async Task<int> DetectStartIndex(string ip)
    {
        try
        {
            var html = await _http.GetStringAsync($"http://{ip}/edit.htm");

            // găsim maxdat
            var m = Regex.Match(html, @"id=""maxdat"">(\d+)<");

            if (!m.Success)
            {
                _logger.LogWarning("No maxdat found, defaulting to 0");
                return 0;
            }

            int max = int.Parse(m.Groups[1].Value);
            if (max < 10) return 0;

            // ex: 431 → page start = 431 - (431 % 10) = 431 - 1 = 430
            int start = max - (max % 10);

            _logger.LogInformation($"Detected start index: {start} (maxdat={max})");

            return start;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to detect start index");
            return 0;
        }
    }

    // =====================================================
    // 🔥 PULL TAGS – FIXED FOR FIRMWARE
    // =====================================================
    public async Task<List<GateTagDto>> GetTagsAsync(string ip)
    {
        var all = new List<GateTagDto>();

        // începem corect: dinspre sfârșit!
        int index = await DetectStartIndex(ip);

        _logger.LogInformation($"Pull tags from {ip}, starting at {index}");

        while (index >= 0)
        {
            string html;

            try
            {
                html = await GetTagPage(ip, index);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GET TAG PAGE ERROR");
                break;
            }

            if (string.IsNullOrWhiteSpace(html))
            {
                _logger.LogWarning("EMPTY HTML at index {index}");
                break;
            }

            var tags = ParseTags(html);

            if (tags.Count == 0)
            {
                _logger.LogInformation($"PAGE EMPTY index={index}, BREAK.");
                break;
            }

            all.AddRange(tags);

            index -= 10; // mergem înapoi
        }

        _logger.LogInformation($"Pulled TOTAL {all.Count} tag(s)");
        return all;
    }

    private async Task<string> GetTagPage(string ip, int index)
    {
        var form = new FormUrlEncodedContent(
            new[] { new KeyValuePair<string, string>("indx", index.ToString()) });

        var r = await _http.PostAsync($"http://{ip}/edit.htm", form);

        if (!r.IsSuccessStatusCode)
            return "";

        return await r.Content.ReadAsStringAsync();
    }

    // =====================================================
    // ✨ FIXED PARSER – works with value=xxx and value="xxx"
    // =====================================================
    private List<GateTagDto> ParseTags(string html)
    {
        var list = new List<GateTagDto>();

        var matches = Regex.Matches(
            html,
            @"name=""tid(\d+)""[^>]*?value\s*=\s*""?([^""\s>]*)""?",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        foreach (Match m in matches)
        {
            string idx = m.Groups[1].Value;
            string uid = m.Groups[2].Value.Trim();

            if (string.IsNullOrEmpty(uid) || uid == "-----")
                continue;

            list.Add(new GateTagDto
            {
                Uid = uid,
                FirstName = Extract(html, $"trv{idx}"),
                LastName = Extract(html, $"trn{idx}"),
                Personal = Extract(html, $"per{idx}")
            });
        }

        return list;
    }

    private string Extract(string html, string name)
    {
        var m = Regex.Match(
            html,
            $@"name=""{Regex.Escape(name)}""[^>]*?value\s*=\s*""?([^""\s>]*)""?",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        return m.Success ? m.Groups[1].Value.Trim() : "";
    }

    // =====================================================
    // LOGDAT – unchanged
    // =====================================================
    public async Task<List<BadgeScanDto>> GetRecentBadgeScansAsync(string ip)
    {
        var all = new List<BadgeScanDto>();
        int index = 0;

        while (true)
        {
            var html = await GetLogPage(ip, index);
            var scanned = ParseLog(html);

            if (scanned.Count == 0)
                break;

            all.AddRange(scanned);
            index += 10;
        }

        return all;
    }

    private async Task<string> GetLogPage(string ip, int index)
    {
        var form = new FormUrlEncodedContent(
            new[] { new KeyValuePair<string, string>("indx", index.ToString()) });

        var r = await _http.PostAsync($"http://{ip}/logdat.htm", form);
        return await r.Content.ReadAsStringAsync();
    }

    private List<BadgeScanDto> ParseLog(string html)
    {
        var list = new List<BadgeScanDto>();

        var rows = Regex.Matches(
            html,
            @"(\d{2}\.\d{2}\.\d{4}.*?)(L[A-F0-9]+)",
            RegexOptions.Singleline);

        foreach (Match r in rows)
        {
            list.Add(new BadgeScanDto
            {
                TimeRaw = r.Groups[1].Value.Trim(),
                Uid = r.Groups[2].Value.Trim()
            });
        }

        return list;
    }
}