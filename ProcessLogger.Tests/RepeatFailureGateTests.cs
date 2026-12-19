using ProcessLogger.Core.Logging;

namespace ProcessLogger.Tests;

public class RepeatFailureGateTests
{
    [Test]
    public void SameFailureAgain_IsNotLoggedTwice()
    {
        var gate = new RepeatFailureGate();

        Assert.That(gate.ShouldLog("queryProcesses", "bad regex"), Is.True);
        Assert.That(gate.ShouldLog("queryProcesses", "bad regex"), Is.False);
    }

    [Test]
    public void DifferentMessage_IsLogged()
    {
        var gate = new RepeatFailureGate();
        gate.ShouldLog("queryProcesses", "bad regex");

        Assert.That(gate.ShouldLog("queryProcesses", "other failure"), Is.True);
    }

    [Test]
    public void ActionsAreTrackedSeparately()
    {
        var gate = new RepeatFailureGate();
        gate.ShouldLog("queryProcesses", "bad regex");

        Assert.That(gate.ShouldLog("queryFocus", "bad regex"), Is.True);
    }

    [Test]
    public void AfterSuccess_SameFailureIsLoggedAgain()
    {
        var gate = new RepeatFailureGate();
        gate.ShouldLog("queryProcesses", "bad regex");
        gate.Succeeded("queryProcesses");

        Assert.That(gate.ShouldLog("queryProcesses", "bad regex"), Is.True);
    }
}
