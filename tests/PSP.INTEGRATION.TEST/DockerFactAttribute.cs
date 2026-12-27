namespace PSP.INTEGRATION.TEST;

public sealed class DockerFactAttribute : FactAttribute
{
    public DockerFactAttribute()
    {
        if (!IsDockerRunning() && Environment.GetEnvironmentVariable("CI") is null)
            Skip = "Docker kapalı: bu test gerçek SQL Server ister.";
    }

    private static bool IsDockerRunning() => OperatingSystem.IsWindows()
        ? Directory.GetFiles(@"\\.\pipe\").Any(pipe => pipe.EndsWith("docker_engine"))
        : File.Exists("/var/run/docker.sock");
}
