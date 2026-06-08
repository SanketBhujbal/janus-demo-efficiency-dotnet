# JANUS Demo — .NET Efficiency Mission

> Intentionally inefficient C# payments processor.

## Seeded anti-patterns

| # | Rule | Method | Expected outcome |
|---|---|---|---|
| 0 | `string-concat-in-loop` | `BuildSettlementCsv` | ✅ VERIFIED (~80-120× speedup, StringBuilder) |
| 1 | `linq-count-vs-any` | `HasApprovedPayments` | ✅ VERIFIED (~50-200× speedup, Any() short-circuit) |
| 2 | `dotnet-tolist-before-filter` | `GetLargeTransactions` | ❌ FAILED (no measurable speedup on small collections) |

Finding 2 fails because for small in-memory collections, `.ToList().Where().ToList()` and
`.Where().ToList()` run in identical time — the extra allocation costs < 0.1ms, within
benchmark noise. JANUS measures no improvement and correctly **rejects** the change.

## Demo settings

| Field | Value |
|---|---|
| **Repository path** | `C:\Users\bhujbalsa\janus-demo-efficiency-dotnet` |
| **Mode** | `Efficiency: Full loop — refactor → verify → savings` |
| **Calls / year** | `500000000` |
| **CPU $/hour** | `0.272` |
| **Grid region** | `EU-27 (251 g)` |
