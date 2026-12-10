using RegulatedWorkflow.Core.Domain;

namespace RegulatedWorkflow.Cli;

public enum CliCommand { Help, Demo, Run }

// Error is set when the arguments are unusable; the caller prints usage and exits 2.
public sealed record CliParseResult(CliCommand Command, WorkflowRequest? Request, string? Error);

public static class CliArguments
{
    public const string Usage = """
        Usage:
          demo
          run --tenant <id> --user <id> --role <viewer|analyst|approver|auditor> --vendor <id>
              [--action <name>] [--approved-by <userId>] [--question <text>] [--idempotency-key <key>]
          --help

        Note: --role is a demo convenience, not an auth model. The API takes identity from
        headers and production would take it from validated token claims.
        """;

    private static readonly HashSet<string> Known =
        ["--tenant", "--user", "--role", "--vendor", "--action", "--approved-by", "--question", "--idempotency-key"];

    public static CliParseResult Parse(string[] args)
    {
        if (args.Length == 0) return Fail(CliCommand.Help, "No command given.");
        if (args[0] is "--help" or "-h" or "help") return new(CliCommand.Help, null, null);
        if (args[0] == "demo") return args.Length == 1 ? new(CliCommand.Demo, null, null) : Fail(CliCommand.Demo, "demo takes no arguments.");
        if (args[0] != "run") return Fail(CliCommand.Help, "Unknown command.");

        var values = new Dictionary<string, string>();
        for (var i = 1; i < args.Length; i += 2)
        {
            if (!Known.Contains(args[i]) || i + 1 >= args.Length || values.ContainsKey(args[i]))
                return Fail(CliCommand.Run, "Bad or repeated flag.");
            values[args[i]] = args[i + 1];
        }

        foreach (var required in new[] { "--tenant", "--user", "--role", "--vendor" })
            if (!values.ContainsKey(required)) return Fail(CliCommand.Run, $"Missing {required}.");

        // Names only: Enum.TryParse would also accept numbers such as "2".
        var role = Enum.GetValues<Role>().Cast<Role?>().FirstOrDefault(r =>
            string.Equals(r.ToString(), values["--role"], StringComparison.OrdinalIgnoreCase));
        if (role is null) return Fail(CliCommand.Run, "Unknown role.");

        // Field limits stay in Core (DataAnnotations); the orchestrator rejects bad values.
        var request = new WorkflowRequest(
            values["--tenant"], values["--user"], role.Value,
            values.GetValueOrDefault("--question") ?? "Requested from the CLI.",
            values["--vendor"],
            values.GetValueOrDefault("--action"),
            values.GetValueOrDefault("--approved-by"),
            values.GetValueOrDefault("--idempotency-key"));
        return new(CliCommand.Run, request, null);
    }

    private static CliParseResult Fail(CliCommand command, string error) => new(command, null, error);
}
