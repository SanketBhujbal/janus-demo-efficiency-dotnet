// JANUS Demo — .NET Efficiency Target
// DO NOT USE IN PRODUCTION — intentionally inefficient.
//
// 3 anti-patterns mapping 1-to-1 to Semgrep efficiency rules:
//
//  Finding 0  MEDIUM  string-concat-in-loop     BuildSettlementCsv
//             JANUS → uses StringBuilder → VERIFIED  (~80-120x speedup)
//
//  Finding 1  MEDIUM  linq-count-vs-any          HasApprovedPayments
//             JANUS → replaces .Count() > 0 with .Any() → VERIFIED  (~50-200x speedup)
//
//  Finding 2  MEDIUM  dotnet-tolist-before-filter  GetLargeTransactions
//             JANUS → proposes .Where().ToList() instead of .ToList().Where().ToList()
//             For a small in-memory collection the speedup is < 1ms — within
//             benchmark timing noise. Verifier measures no improvement →
//             JANUS correctly REJECTS the change → FAILED
//             Demo story: "JANUS will not merge an optimization it cannot
//             prove is faster in a real benchmark."

using System.Text;
using System.Text.RegularExpressions;

namespace JanusDemo;

public static class PaymentProcessor
{
    // ── Finding 0: O(n²) string concatenation ────────────────────────────────
    // Rule: efficiency.dotnet.string-concat-in-loop
    // Fix:  StringBuilder — one allocation instead of n copies
    public static string BuildSettlementCsv(IEnumerable<Transaction> transactions)
    {
        var sb = new StringBuilder(transactions is ICollection<Transaction> c ? c.Count * 48 : 1024);
        foreach (var tx in transactions)
        {
            sb.Append(tx.Id).Append(',');
            sb.Append(tx.MerchantId).Append(',');
            sb.AppendFormat(System.Globalization.CultureInfo.InvariantCulture, "{0:F2}", tx.Amount).Append(',');
            sb.Append(tx.Currency).Append(',');
            sb.Append(tx.Status).Append('\n');
        }
        return sb.ToString();
    }

    // ── Finding 1: .Count() > 0 instead of .Any() ────────────────────────────
    // Rule: efficiency.dotnet.linq-count-vs-any
    // Fix:  .Any() short-circuits on first match; .Count() scans all elements
    public static bool HasApprovedPayments(IEnumerable<Transaction> transactions)
    {
        return transactions.Any(t => t.Status == "approved");
        // .Any() short-circuits on first match; avoids full enumeration.
    }

    // ── Finding 2: .ToList() before .Where() ─────────────────────────────────
    // Rule: efficiency.dotnet.tolist-before-filter
    // Fix:  .Where().ToList() defers enumeration; .ToList().Where().ToList()
    //       materialises the full collection before filtering.
    //
    // NOTE: For a small in-memory List<T>, both approaches are equally fast —
    //       the extra .ToList() copy takes < 0.1ms. JANUS benchmarks both and
    //       measures no statistically significant speedup → REJECTS the change.
    //       This is the safety net: JANUS never merges an "optimization" it
    //       cannot prove is actually faster.
    public static List<Transaction> GetLargeTransactions(IEnumerable<Transaction> source)
    {
        return source.Where(t => t.Amount > 1000m).ToList();
        // Avoids the intermediate List<T> materialisation; filters via deferred execution
        // and only allocates a single result list.
    }

    // ── Regex recompile (bonus, excluded by max_findings=3) ──────────────────
    // Rule: efficiency.dotnet.regex-recompile-in-loop
    public static List<string> MaskCardNumbers(IEnumerable<string> logLines)
    {
        var masked = new List<string>();
        foreach (var line in logLines)
        {
            var pattern = new Regex(@"\b(\d{6})\d{6}(\d{4})\b"); // compiled every iteration
            masked.Add(pattern.Replace(line, "$1XXXXXX$2"));
        }
        return masked;
    }
}

// ── Domain model ─────────────────────────────────────────────────────────────
public class Transaction
{
    public string Id         { get; set; } = "";
    public int    MerchantId { get; set; }
    public decimal Amount    { get; set; }
    public string Currency   { get; set; } = "USD";
    public string Status     { get; set; } = "";
}
