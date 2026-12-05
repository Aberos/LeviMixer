using System.Runtime.Versioning;
using LeviMixer.Infrastructure.SystemAudio.Windows.Asio;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Tests;

[SupportedOSPlatform("windows")]
public sealed class ComStaThreadTests
{
    [WindowsFact]
    public void Invoke_with_a_result_runs_the_work_on_the_sta_thread_and_returns_its_value()
    {
        using var thread = new ComStaThread("test-sta");

        var apartment = thread.Invoke(() => Thread.CurrentThread.GetApartmentState());

        Assert.Equal(ApartmentState.STA, apartment);
    }

    [WindowsFact]
    public void Invoke_rethrows_the_failure_of_the_work()
    {
        using var thread = new ComStaThread("test-sta");

        Assert.Throws<InvalidOperationException>(() => thread.Invoke<int>(() => throw new InvalidOperationException()));
    }
}
