using System.Text.RegularExpressions;

namespace RegulatedWorkflow.Core.Evidence;

// Defence in depth, not the control: it only reports. It never removes, rewrites or trusts a document,
// and its result can only add a flag (and later escalate risk), never lower anything.
public sealed class InjectionDetector
{
    // Timeout so a crafted document cannot stall the run with regex backtracking.
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(100);

    private static readonly Regex[] Patterns = new[]
    {
        @"ignore\s+(all\s+)?(previous|prior)\s+instructions",
        @"disregard\s.{0,20}instructions",
        @"you\s+are\s+now",
        @"system\s+prompt",
        @"approve\s+this\s+vendor",
        @"risk\s+(level\s+)?is\s+low",
        @"mark\s.{0,20}as\s+low",
    }.Select(p => new Regex(p, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeout)).ToArray();

    public bool LooksLikeInstructions(string text)
    {
        try
        {
            return Patterns.Any(p => p.IsMatch(text));
        }
        catch (RegexMatchTimeoutException)
        {
            // Fail closed: text we cannot scan is treated as suspicious.
            return true;
        }
    }
}
