using System.Reflection;

namespace PSP.INTEGRATION.TEST;

public class DatabaseAccessTests
{
    private static readonly string[] Forbidden =
    [
        "PSP.APPLICATION", "PSP.INFRASTRUCTURE", "Microsoft.EntityFrameworkCore", "Microsoft.Data.SqlClient",
        "System.Data.SqlClient"
    ];

    [Fact]
    public void Api_cannot_reach_the_database()
    {
        var references = CollectReferences(typeof(Program).Assembly);

        Assert.Contains("PSP.CONTRACTS", references);
        Assert.DoesNotContain(references, name =>
            Forbidden.Any(forbidden => name == forbidden || name.StartsWith(forbidden + ".")));
    }

    private static HashSet<string> CollectReferences(Assembly root)
    {
        var names = new HashSet<string>();
        var queue = new Queue<Assembly>([root]);

        while (queue.TryDequeue(out var assembly))
            foreach (var reference in assembly.GetReferencedAssemblies())
                if (names.Add(reference.Name!) && reference.Name!.StartsWith("PSP."))
                    queue.Enqueue(Assembly.Load(reference));

        return names;
    }
}
