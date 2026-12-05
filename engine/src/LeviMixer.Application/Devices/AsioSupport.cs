namespace LeviMixer.Application.Devices;

public sealed record AsioSupport(string Code)
{
    public static AsioSupport Unavailable { get; } = new("unavailable");

    public static AsioSupport DriverMissing { get; } = new("driverMissing");

    public static AsioSupport Ready { get; } = new("ready");
}
