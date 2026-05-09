using NUnit.Framework;
using NSubstitute;
using System;
using SmartTrafficController;

// Unit tests for TrafficController following TDD principles.
[TestFixture]
public class TrafficControllerTests
{

    // LEVEL ONE REQUIREMENTS (MUST HAVE)

    // L1R1 

    // L1R1 — Single param constructor stores the intersection ID.
    [Test]
    public void Constructor_SingleId_IntersectionIdIsSet()
    {
        // Arrange / Act
        var tc = new TrafficController("jct01");

        // Assert
        Assert.That(tc.GetIntersectionID(), Is.EqualTo("jct01"));
    }

    // L1R2

    // L1R2 — Constructor converts uppercase ID letters to lowercase.
    [TestCase("JCT01",     "jct01")]
    [TestCase("ABC",       "abc")]
    [TestCase("MixedCase", "mixedcase")]
    [TestCase("already",   "already")]
    public void Constructor_UpperCaseId_StoredAsLowerCase(string input, string expected)
    {
        // Arrange / Act
        var tc = new TrafficController(input);

        // Assert
        Assert.That(tc.GetIntersectionID(), Is.EqualTo(expected));
    }

    // L1R3

    // L1R3 — SetIntersectionID stores the new ID in lowercase.
    [TestCase("NewId",      "newid")]
    [TestCase("JUNCTION99", "junction99")]
    [TestCase("j1",         "j1")]
    public void SetIntersectionID_MixedCaseInput_StoredAsLowerCase(string input, string expected)
    {
        // Arrange
        var tc = new TrafficController("original");

        // Act
        tc.SetIntersectionID(input);

        // Assert
        Assert.That(tc.GetIntersectionID(), Is.EqualTo(expected));
    }

    // L1R4

    // L1R4 — Constructor initialises vehicle signal to "amber".
    [Test]
    public void Constructor_Default_VehicleStateIsAmber()
    {
        // Arrange / Act
        var tc = new TrafficController("jct01");

        // Assert
        Assert.That(tc.GetCurrentVehicleSignalState(), Is.EqualTo("amber"));
    }

    // L1R4 — Constructor initialises pedestrian signal to "wait".
    [Test]
    public void Constructor_Default_PedestrianStateIsWait()
    {
        // Arrange / Act
        var tc = new TrafficController("jct01");

        // Assert
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
    }

    // L1R5

    // L1R5 — SetStateDirect accepts valid lowercase states and returns true.
    [TestCase("red",      "wait")]
    [TestCase("red",      "walk")]
    [TestCase("redamber", "wait")]
    [TestCase("green",    "wait")]
    [TestCase("amber",    "wait")]
    [TestCase("oosv",     "oosp")]
    public void SetStateDirect_ValidStates_ReturnsTrue(string vehicle, string pedestrian)
    {
        // Arrange
        var tc = new TrafficController("jct01");

        // Act
        bool result = tc.SetStateDirect(vehicle, pedestrian);

        // Assert
        Assert.That(result, Is.True);
    }

    // L1R5 — SetStateDirect updates stored states when both inputs are valid.
    [TestCase("red",   "walk")]
    [TestCase("green", "wait")]
    [TestCase("amber", "wait")]
    public void SetStateDirect_ValidStates_StateIsUpdated(string vehicle, string pedestrian)
    {
        // Arrange
        var tc = new TrafficController("jct01");

        // Act
        tc.SetStateDirect(vehicle, pedestrian);

        // Assert
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo(vehicle));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo(pedestrian));
    }

    // L1R5 — SetStateDirect is case insensitive and stores lowercase.
    [TestCase("RED",   "WAIT", "red",   "wait")]
    [TestCase("Green", "Wait", "green", "wait")]
    [TestCase("AMBER", "WALK", "amber", "walk")]
    public void SetStateDirect_UpperCaseInput_StoredAsLowerCase(
        string vIn, string pIn, string vExpected, string pExpected)
    {
        // Arrange
        var tc = new TrafficController("jct01");

        // Act
        tc.SetStateDirect(vIn, pIn);

        // Assert
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo(vExpected));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo(pExpected));
    }

    // L1R5 — SetStateDirect returns false for an invalid vehicle state.
    [TestCase("blue",   "wait")]
    [TestCase("yellow", "walk")]
    [TestCase("",       "wait")]
    public void SetStateDirect_InvalidVehicleState_ReturnsFalse(string vehicle, string pedestrian)
    {
        // Arrange
        var tc = new TrafficController("jct01");

        // Act
        bool result = tc.SetStateDirect(vehicle, pedestrian);

        // Assert
        Assert.That(result, Is.False);
    }

    // L1R5 — SetStateDirect returns false for an invalid pedestrian state.
    [TestCase("red",   "stop")]
    [TestCase("green", "go")]
    public void SetStateDirect_InvalidPedestrianState_ReturnsFalse(string vehicle, string pedestrian)
    {
        // Arrange
        var tc = new TrafficController("jct01");

        // Act
        bool result = tc.SetStateDirect(vehicle, pedestrian);

        // Assert
        Assert.That(result, Is.False);
    }

    // L1R5 — SetStateDirect leaves state unchanged when either input is invalid.
    [Test]
    public void SetStateDirect_InvalidState_StateUnchanged()
    {
        // Arrange
        var tc = new TrafficController("jct01");

        // Act
        tc.SetStateDirect("invalid", "stop");

        // Assert — defaults must be preserved
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo("amber"));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
    }

    // LEVEL TWO REQUIREMENTS (SHOULD HAVE)

    // L2R1

    // L2R1 — SetCurrentState rejects transitions.
    [TestCase("green", "wait", "red",      "wait")] // cannot jump green -> red
    [TestCase("amber", "wait", "green",    "wait")] // cannot jump amber -> green
    [TestCase("red",   "walk", "amber",    "wait")] // cannot jump red -> amber
    [TestCase("amber", "wait", "redamber", "wait")] // cannot jump amber -> redamber
    public void SetCurrentState_InvalidTransition_ReturnsFalse(
        string startV, string startP, string targetV, string targetP)
    {
        // Arrange
        var tc = new TrafficController("jct01");
        tc.SetStateDirect(startV, startP);

        // Act
        bool result = tc.SetCurrentState(targetV, targetP);

        // Assert
        Assert.That(result, Is.False);
    }

    // L2R1 — SetCurrentState leaves state unchanged on an invalid transition.
    [Test]
    public void SetCurrentState_InvalidTransition_StateUnchanged()
    {
        // Arrange — start in green/wait
        var tc = new TrafficController("jct01", "green", "wait");

        // Act — attempt illegal jump directly to red
        tc.SetCurrentState("red", "wait");

        // Assert — state must remain green/wait
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo("green"));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
    }

    // L2R1 — SetCurrentState returns false for completely unknown state string parameters
    [TestCase("blue",  "wait")]
    [TestCase("amber", "stop")]
    public void SetCurrentState_UnknownStateString_ReturnsFalseNoFault(string vehicle, string pedestrian)
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        bool result = tc.SetCurrentState(vehicle, pedestrian);

        // Assert — returns false, FaultDetected is never called
        Assert.That(result, Is.False);
        ws.DidNotReceive().FaultDetected(Arg.Any<bool>());
    }

    // L2R2

    // L2R2 — Three param constructor stores intersection ID in lowercase.
    [Test]
    public void Constructor_ThreeParam_IdStoredAsLowerCase()
    {
        // Arrange / Act
        var tc = new TrafficController("JCT99", "red", "wait");

        // Assert
        Assert.That(tc.GetIntersectionID(), Is.EqualTo("jct99"));
    }

    // L2R2 — Three param constructor accepts mixed case valid states.
    [TestCase("RED",      "WAIT", "red",      "wait")]
    [TestCase("Green",    "Walk", "green",    "walk")]
    [TestCase("AMBER",    "Wait", "amber",    "wait")]
    [TestCase("redamber", "WAIT", "redamber", "wait")]
    public void Constructor_ThreeParam_ValidMixedCaseStates_StoredAsLowerCase(
        string vIn, string pIn, string vExpected, string pExpected)
    {
        // Arrange / Act
        var tc = new TrafficController("jct01", vIn, pIn);

        // Assert
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo(vExpected));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo(pExpected));
    }

    // L2R2 — Three param constructor throws ArgumentException for invalid vehicle state.
    [TestCase("oosv",   "wait")]
    [TestCase("blue",   "wait")]
    [TestCase("yellow", "walk")]
    public void Constructor_ThreeParam_InvalidVehicleState_ThrowsArgumentException(
        string vehicle, string pedestrian)
    {
        // Arrange / Act / Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            new TrafficController("jct01", vehicle, pedestrian));

        Assert.That(ex!.Message, Is.EqualTo(
            "Argument Exception: TrafficController can only be initialised to the " +
            "following states: 'green', 'amber', 'red', 'redamber' for the vehicle " +
            "signals and 'wait' or 'walk' for the pedestrian signal"));
    }

    // L2R2 — Three param constructor throws ArgumentException for invalid pedestrian state.
    [TestCase("red",   "oosp")]
    [TestCase("green", "stop")]
    public void Constructor_ThreeParam_InvalidPedestrianState_ThrowsArgumentException(
        string vehicle, string pedestrian)
    {
        // Arrange / Act / Assert
        Assert.Throws<ArgumentException>(() =>
            new TrafficController("jct01", vehicle, pedestrian));
    }

    // L2R2 — ArgumentException message matches the brief exactly character for character.
    [Test]
    public void Constructor_ThreeParam_InvalidState_ExceptionMessageIsExact()
    {
        // Arrange / Act
        var ex = Assert.Throws<ArgumentException>(() =>
            new TrafficController("jct01", "blue", "wait"));

        // Assert
        Assert.That(ex!.Message, Is.EqualTo(
            "Argument Exception: TrafficController can only be initialised to the " +
            "following states: 'green', 'amber', 'red', 'redamber' for the vehicle " +
            "signals and 'wait' or 'walk' for the pedestrian signal"));
    }

    // L2R3 

    // L2R3 — Six param DI constructor stores ID lowercase and sets default states.
    [Test]
    public void Constructor_DependencyInjection_DefaultStatesSet()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        // Act
        var tc = new TrafficController("JCT01", vMgr, pMgr, tMgr, ws, es);

        // Assert
        Assert.That(tc.GetIntersectionID(),               Is.EqualTo("jct01"));
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo("amber"));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
    }

    // L2R4

    // L2R4 — GetStatusReport concatenates all three manager status strings in order.
    [Test]
    public void GetStatusReport_AllManagersOk_ReturnsConcatenatedString()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        vMgr.GetStatus().Returns("VehicleSignal,OK,OK,OK,");
        pMgr.GetStatus().Returns("PedestrianSignal,OK,OK,");
        tMgr.GetStatus().Returns("Timer,OK,OK,");

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        string report = tc.GetStatusReport();

        // Assert — order: vehicle + pedestrian + timer
        Assert.That(report, Is.EqualTo(
            "VehicleSignal,OK,OK,OK,PedestrianSignal,OK,OK,Timer,OK,OK,"));
    }

    // L2R4 — GetStatusReport calls GetStatus on each manager exactly once. 
    [Test]
    public void GetStatusReport_CallsGetStatusOnAllThreeManagers()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        vMgr.GetStatus().Returns("VehicleSignal,OK,");
        pMgr.GetStatus().Returns("PedestrianSignal,OK,");
        tMgr.GetStatus().Returns("Timer,OK,");

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.GetStatusReport();

        // Assert — each called exactly once
        vMgr.Received(1).GetStatus();
        pMgr.Received(1).GetStatus();
        tMgr.Received(1).GetStatus();
    }

    // LEVEL THREE REQUIREMENTS (COULD HAVE)

    // L3R1

    // L3R1 — amber/wait to red/walk: calls Delay(3) before hardware calls.
    [Test]
    public void SetCurrentState_AmberToRed_DelaysThreeSeconds()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        vMgr.SetAllRed(true).Returns(true);
        pMgr.SetWalk(true).Returns(true);
        pMgr.SetAudible(true).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.SetCurrentState("red", "walk");

        // Assert — Delay(int time) : bool confirmed by class diagram
        tMgr.Received(1).Delay(3);
    }

    // L3R1 — amber/wait to red/walk: aborts if Delay(3) returns false (timer fault).
    [Test]
    public void SetCurrentState_AmberToRed_DelayFails_ReturnsFalseAndStateUnchanged()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        // Timer hardware reports a fault
        tMgr.Delay(3).Returns(false);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        bool result = tc.SetCurrentState("red", "walk");

        // Assert
        Assert.That(result, Is.False);
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo("amber"));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
    }

    // L3R1 — amber/wait to red/walk: calls SetAllRed(true) on vehicle manager.
    [Test]
    public void SetCurrentState_AmberToRed_CallsSetAllRedTrue()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        // SetAllRed(bool on) : bool — confirmed by class diagram
        vMgr.SetAllRed(true).Returns(true);
        pMgr.SetWalk(true).Returns(true);
        pMgr.SetAudible(true).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.SetCurrentState("red", "walk");

        // Assert
        vMgr.Received(1).SetAllRed(true);
    }

    // L3R1 — amber/wait to red/walk: calls SetWalk(true) on pedestrian manager
    [Test]
    public void SetCurrentState_AmberToRed_CallsSetWalkTrue()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        vMgr.SetAllRed(true).Returns(true);
        // SetWalk(true) replaces Walk() — confirmed by lecturer
        pMgr.SetWalk(true).Returns(true);
        pMgr.SetAudible(true).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.SetCurrentState("red", "walk");

        // Assert
        pMgr.Received(1).SetWalk(true);
    }

    // L3R1 — amber/wait to red/walk: calls SetAudible(true) to enable audible indicators.
    [Test]
    public void SetCurrentState_AmberToRed_EnablesAudible()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        vMgr.SetAllRed(true).Returns(true);
        pMgr.SetWalk(true).Returns(true);
        pMgr.SetAudible(true).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.SetCurrentState("red", "walk");

        // Assert
        pMgr.Received(1).SetAudible(true);
    }

    // L3R1 — amber/wait to red/walk: returns true and updates state when all calls succeed.
    [Test]
    public void SetCurrentState_AmberToRed_AllCallsSucceed_ReturnsTrueAndUpdatesState()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        vMgr.SetAllRed(true).Returns(true);
        pMgr.SetWalk(true).Returns(true);
        pMgr.SetAudible(true).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        bool result = tc.SetCurrentState("red", "walk");

        // Assert
        Assert.That(result, Is.True);
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo("red"));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo("walk"));
    }

    // L3R1 — amber/wait to red/walk: aborts and stays in amber if SetAllRed(true) returns false.
    [Test]
    public void SetCurrentState_AmberToRed_SetAllRedFails_ReturnsFalseAndStateUnchanged()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        vMgr.SetAllRed(true).Returns(false); // hardware failure
        pMgr.SetWalk(true).Returns(true);
        pMgr.SetAudible(true).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        bool result = tc.SetCurrentState("red", "walk");

        // Assert
        Assert.That(result, Is.False);
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo("amber"));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
    }

    // L3R1 — amber/wait to red/walk: aborts if SetWalk(true) returns false.
    [Test]
    public void SetCurrentState_AmberToRed_SetWalkFails_ReturnsFalseAndStateUnchanged()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        vMgr.SetAllRed(true).Returns(true);
        pMgr.SetWalk(true).Returns(false); // hardware failure
        pMgr.SetAudible(true).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        bool result = tc.SetCurrentState("red", "walk");

        // Assert
        Assert.That(result, Is.False);
        Assert.That(tc.GetCurrentVehicleSignalState(), Is.EqualTo("amber"));
    }

    // L3R1 — red/walk to redamber/wait: calls Delay(60) before transitioning.
    [Test]
    public void SetCurrentState_RedToRedAmber_DelaySixtySeconds()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(60).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("red", "walk");

        // Act
        tc.SetCurrentState("redamber", "wait");

        // Assert
        tMgr.Received(1).Delay(60);
    }

    // L3R1 — red/walk to redamber/wait: aborts if Delay(60) returns false.
    [Test]
    public void SetCurrentState_RedToRedAmber_DelayFails_ReturnsFalseAndStateUnchanged()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(60).Returns(false); // timer fault

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("red", "walk");

        // Act
        bool result = tc.SetCurrentState("redamber", "wait");

        // Assert
        Assert.That(result, Is.False);
        Assert.That(tc.GetCurrentVehicleSignalState(), Is.EqualTo("red"));
    }

    // L3R1 — red/walk to redamber/wait: transitions successfully and returns true.
    [Test]
    public void SetCurrentState_RedToRedAmber_ReturnsTrueAndUpdatesState()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(60).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("red", "walk");

        // Act
        bool result = tc.SetCurrentState("redamber", "wait");

        // Assert
        Assert.That(result, Is.True);
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo("redamber"));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
    }

    // L3R2

    // L3R2 — redamber/wait to green/wait: calls Delay(3) before hardware calls.
    [Test]
    public void SetCurrentState_RedAmberToGreen_DelaysThreeSeconds()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        vMgr.SetAllGreen(true).Returns(true);
        pMgr.SetWalk(false).Returns(true);
        pMgr.SetWait(true).Returns(true);
        pMgr.SetAudible(false).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("redamber", "wait");

        // Act
        tc.SetCurrentState("green", "wait");

        // Assert
        tMgr.Received(1).Delay(3);
    }

    // L3R2 — redamber/wait to green/wait: aborts if Delay(3) returns false.
    [Test]
    public void SetCurrentState_RedAmberToGreen_DelayFails_ReturnsFalseAndStateUnchanged()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(false); // timer fault

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("redamber", "wait");

        // Act
        bool result = tc.SetCurrentState("green", "wait");

        // Assert
        Assert.That(result, Is.False);
        Assert.That(tc.GetCurrentVehicleSignalState(), Is.EqualTo("redamber"));
    }

    // L3R2 — redamber/wait to green/wait: calls SetWalk(false) to disable pedestrian walk.
    [Test]
    public void SetCurrentState_RedAmberToGreen_CallsSetWalkFalse()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        vMgr.SetAllGreen(true).Returns(true);
        pMgr.SetWalk(false).Returns(true);
        pMgr.SetWait(true).Returns(true);
        pMgr.SetAudible(false).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("redamber", "wait");

        // Act
        tc.SetCurrentState("green", "wait");

        // Assert
        pMgr.Received(1).SetWalk(false);
    }

    // L3R2 — redamber/wait to green/wait: calls SetWait(true) to enable pedestrian wait.
    [Test]
    public void SetCurrentState_RedAmberToGreen_CallsSetWaitTrue()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        vMgr.SetAllGreen(true).Returns(true);
        pMgr.SetWalk(false).Returns(true);
        pMgr.SetWait(true).Returns(true);
        pMgr.SetAudible(false).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("redamber", "wait");

        // Act
        tc.SetCurrentState("green", "wait");

        // Assert
        pMgr.Received(1).SetWait(true);
    }

    // L3R2 — redamber/wait to green/wait: calls SetAudible(false) to disable audible.
    [Test]
    public void SetCurrentState_RedAmberToGreen_CallsSetAudibleFalse()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        vMgr.SetAllGreen(true).Returns(true);
        pMgr.SetWalk(false).Returns(true);
        pMgr.SetWait(true).Returns(true);
        pMgr.SetAudible(false).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("redamber", "wait");

        // Act
        tc.SetCurrentState("green", "wait");

        // Assert
        pMgr.Received(1).SetAudible(false);
    }

    // L3R2 — redamber/wait to green/wait: calls SetAllGreen(true) on vehicle manager.
    [Test]
    public void SetCurrentState_RedAmberToGreen_CallsSetAllGreenTrue()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        vMgr.SetAllGreen(true).Returns(true);
        pMgr.SetWalk(false).Returns(true);
        pMgr.SetWait(true).Returns(true);
        pMgr.SetAudible(false).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("redamber", "wait");

        // Act
        tc.SetCurrentState("green", "wait");

        // Assert
        vMgr.Received(1).SetAllGreen(true);
    }

    // L3R2 — redamber/wait to green/wait: aborts if SetAllGreen(true) returns false.
    [Test]
    public void SetCurrentState_RedAmberToGreen_SetAllGreenFails_ReturnsFalseAndStateUnchanged()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(3).Returns(true);
        vMgr.SetAllGreen(true).Returns(false); // hardware failure
        pMgr.SetWalk(false).Returns(true);
        pMgr.SetWait(true).Returns(true);
        pMgr.SetAudible(false).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("redamber", "wait");

        // Act
        bool result = tc.SetCurrentState("green", "wait");

        // Assert
        Assert.That(result, Is.False);
        Assert.That(tc.GetCurrentVehicleSignalState(), Is.EqualTo("redamber"));
    }

    // L3R2 — green/wait to amber/wait: calls Delay(120) before transitioning.
    [Test]
    public void SetCurrentState_GreenToAmber_DelayOneTwentySeconds()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(120).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("green", "wait");

        // Act
        tc.SetCurrentState("amber", "wait");

        // Assert
        tMgr.Received(1).Delay(120);
    }

    // L3R2 — green/wait to amber/wait: aborts if Delay(120) returns false.
    [Test]
    public void SetCurrentState_GreenToAmber_DelayFails_ReturnsFalseAndStateUnchanged()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(120).Returns(false); // timer fault

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("green", "wait");

        // Act
        bool result = tc.SetCurrentState("amber", "wait");

        // Assert
        Assert.That(result, Is.False);
        Assert.That(tc.GetCurrentVehicleSignalState(), Is.EqualTo("green"));
    }

    // L3R2 — green/wait to amber/wait: transitions successfully and returns true.
    [Test]
    public void SetCurrentState_GreenToAmber_ReturnsTrueAndUpdatesState()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        tMgr.Delay(120).Returns(true);

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("green", "wait");

        // Act
        bool result = tc.SetCurrentState("amber", "wait");

        // Assert
        Assert.That(result, Is.True);
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo("amber"));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
    }

    // L3R3

    // L3R3 — Transitioning to oosv/oosp calls FaultDetected(true) on web service.
    [Test]
    public void SetCurrentState_ToOutOfService_CallsFaultDetectedTrue()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.SetCurrentState("oosv", "oosp");

        // Assert — FaultDetected(bool on) : bool confirmed by class diagram
        ws.Received(1).FaultDetected(true);
    }

    // L3R3 — Transitioning to oosv/oosp logs "out of service" to web service.
    [Test]
    public void SetCurrentState_ToOutOfService_LogsEngineerRequired()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.SetCurrentState("oosv", "oosp");

        // Assert — exact string required by L3R3
        ws.Received(1).LogEngineerRequired("out of service");
    }

    // L3R3 — State is correctly set to oosv/oosp and method returns true.
    [Test]
    public void SetCurrentState_ToOutOfService_SetsOosStateAndReturnsTrue()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        bool result = tc.SetCurrentState("oosv", "oosp");

        // Assert
        Assert.That(result, Is.True);
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo("oosv"));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo("oosp"));
    }

    // L3R3 — History state (H): exiting oosv/oosp returns to the previously recorded state.
    [Test]
    public void SetCurrentState_ExitOutOfService_ReturnsToHistoryState()
    {
        // Arrange — controller starts in green/wait
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetStateDirect("green", "wait");
        tc.SetCurrentState("oosv", "oosp"); // enter out-of-service

        // Act — exit back to the recorded history state
        bool result = tc.SetCurrentState("green", "wait");

        // Assert
        Assert.That(result, Is.True);
        Assert.That(tc.GetCurrentVehicleSignalState(),    Is.EqualTo("green"));
        Assert.That(tc.GetCurrentPedestrianSignalState(), Is.EqualTo("wait"));
    }

    // L3R3 — History state (H): exiting oosv to a non-history state is rejected.
    [Test]
    public void SetCurrentState_ExitOutOfService_WrongState_ReturnsFalse()
    {
        // Arrange — history state will be amber/wait (default)
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);
        tc.SetCurrentState("oosv", "oosp");

        // Act — try to return to green (not the history state)
        bool result = tc.SetCurrentState("green", "wait");

        // Assert — must be rejected; amber/wait is the history
        Assert.That(result, Is.False);
    }

    // L3R4

    // L3R4 — GetStatusReport logs faulty vehicle device type to web service.
    [Test]
    public void GetStatusReport_VehicleFault_LogsVehicleSignalToWebService()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        vMgr.GetStatus().Returns("VehicleSignal,OK,FAULT,OK,");
        pMgr.GetStatus().Returns("PedestrianSignal,OK,OK,");
        tMgr.GetStatus().Returns("Timer,OK,OK,");

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.GetStatusReport();

        // Assert — only VehicleSignal is faulty
        ws.Received(1).LogEngineerRequired("VehicleSignal,");
    }

    // L3R4 — GetStatusReport logs multiple faulty types comma separated with trailing comma.
    [Test]
    public void GetStatusReport_VehicleAndPedestrianFault_LogsBothTypes()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        vMgr.GetStatus().Returns("VehicleSignal,FAULT,OK,");
        pMgr.GetStatus().Returns("PedestrianSignal,FAULT,OK,");
        tMgr.GetStatus().Returns("Timer,OK,OK,");

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.GetStatusReport();

        // Assert — comma separated with trailing comma as per L3R4 example
        ws.Received(1).LogEngineerRequired("VehicleSignal,PedestrianSignal,");
    }

    // L3R4 — GetStatusReport does NOT call LogEngineerRequired when there are no faults.
    [Test]
    public void GetStatusReport_NoFaults_DoesNotCallLogEngineerRequired()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        vMgr.GetStatus().Returns("VehicleSignal,OK,OK,");
        pMgr.GetStatus().Returns("PedestrianSignal,OK,OK,");
        tMgr.GetStatus().Returns("Timer,OK,OK,");

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.GetStatusReport();

        // Assert
        ws.DidNotReceive().LogEngineerRequired(Arg.Any<string>());
    }

    // L3R4 — GetStatusReport logs all three device types when all are faulty.
    [Test]
    public void GetStatusReport_AllFaulty_LogsAllThreeTypes()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        vMgr.GetStatus().Returns("VehicleSignal,FAULT,");
        pMgr.GetStatus().Returns("PedestrianSignal,FAULT,");
        tMgr.GetStatus().Returns("Timer,FAULT,");

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.GetStatusReport();

        // Assert
        ws.Received(1).LogEngineerRequired("VehicleSignal,PedestrianSignal,Timer,");
    }

    // L3R5

    // L3R5 — If LogEngineerRequired throws in GetStatusReport, sends email with exception message.
    [Test]
    public void GetStatusReport_LogThrows_SendsEmailToTransportOffice()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        vMgr.GetStatus().Returns("VehicleSignal,FAULT,");
        pMgr.GetStatus().Returns("PedestrianSignal,OK,");
        tMgr.GetStatus().Returns("Timer,OK,");

        ws.When(x => x.LogEngineerRequired(Arg.Any<string>()))
          .Do(_ => throw new Exception("network timeout"));

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.GetStatusReport();

        // Assert
        es.Received(1).SendMail(
            "transportoffice@gmail.com",
            "failed to log out of service",
            "network timeout");
    }

    // L3R5 — If LogEngineerRequired throws during OOS entry, sends email with exception message.
    [Test]
    public void SetCurrentState_ToOos_LogThrows_SendsEmailWithExceptionMessage()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        ws.When(x => x.LogEngineerRequired("out of service"))
          .Do(_ => throw new Exception("connection refused"));

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.SetCurrentState("oosv", "oosp");

        // Assert
        es.Received(1).SendMail(
            "transportoffice@gmail.com",
            "failed to log out of service",
            "connection refused");
    }

    // L3R5 — Email subject is exactly "failed to log out of service".
    [Test]
    public void SetCurrentState_ToOos_LogThrows_EmailSubjectIsExact()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        ws.When(x => x.LogEngineerRequired(Arg.Any<string>()))
          .Do(_ => throw new Exception("timeout"));

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.SetCurrentState("oosv", "oosp");

        // Assert — subject must be exactly as specified in L3R5
        es.Received(1).SendMail(
            Arg.Any<string>(),
            "failed to log out of service",
            Arg.Any<string>());
    }

    // L3R5 — Email recipient is exactly "transportoffice@gmail.com".
    [Test]
    public void SetCurrentState_ToOos_LogThrows_EmailRecipientIsExact()
    {
        // Arrange
        var vMgr = Substitute.For<IVehicleSignalManager>();
        var pMgr = Substitute.For<IPedestrianSignalManager>();
        var tMgr = Substitute.For<ITimeManager>();
        var ws   = Substitute.For<IWebService>();
        var es   = Substitute.For<IEmailService>();

        ws.When(x => x.LogEngineerRequired(Arg.Any<string>()))
          .Do(_ => throw new Exception("timeout"));

        var tc = new TrafficController("jct01", vMgr, pMgr, tMgr, ws, es);

        // Act
        tc.SetCurrentState("oosv", "oosp");

        // Assert
        es.Received(1).SendMail(
            "transportoffice@gmail.com",
            Arg.Any<string>(),
            Arg.Any<string>());
    }
}
