using System;

namespace SmartTrafficController
{
    // Controls vehicle and pedestrian signals at a single intersection.
    public class TrafficController
    {
        // Member variables named as per the brief (not the class diagram).
        private string intersectionID;
        private string currentVehicleSignalState;
        private string currentPedestrianSignalState;

        // Stores the state active just before out of service entry
        private string previousVehicleSignalState;
        private string previousPedestrianSignalState;

        // Five injected dependencies (L2R3)
        private readonly IVehicleSignalManager vehicleSignalManager;
        private readonly IPedestrianSignalManager pedestrianSignalManager;
        private readonly ITimeManager timeManager;
        private readonly IWebService webService;
        private readonly IEmailService emailService;

        // Every state the vehicle signal may hold (including out of service)
        private static readonly string[] ValidVehicleStates =
            { "red", "redamber", "green", "amber", "oosv" };

        // Normal operation vehicle states only (oosv excluded)
        private static readonly string[] NormalVehicleStates =
            { "red", "redamber", "green", "amber" };

        // Every state the pedestrian signal may hold
        private static readonly string[] ValidPedestrianStates =
            { "wait", "walk", "oosp" };

        // Normal operation pedestrian states only (oosp excluded)
        private static readonly string[] NormalPedestrianStates =
            { "wait", "walk" };

        // L1R1 / L1R2 / L1R4 
        // Single parameter constructor. Stores intersectionID in lowercase
        public TrafficController(string id)
        {
            intersectionID = id.ToLower();
            // Sets default signal states: vehicle = "amber", pedestrian = "wait".
            currentVehicleSignalState = "amber";
            currentPedestrianSignalState  = "wait";
            previousVehicleSignalState    = "amber";
            previousPedestrianSignalState = "wait";
        }

        // L2R2
        // Three parameter constructor. Allows a custom start state.
        public TrafficController(string id, string vehicleStartState, string pedestrianStartState)
        {
            string v = vehicleStartState.ToLower();
            string p = pedestrianStartState.ToLower();

            // Only normal operation states are accepted, throws ArgumentException otherwise.
            if (!Array.Exists(NormalVehicleStates, s => s == v) ||
                !Array.Exists(NormalPedestrianStates, s => s == p))
            {
                throw new ArgumentException(
                    "Argument Exception: TrafficController can only be initialised to the " +
                    "following states: 'green', 'amber', 'red', 'redamber' for the vehicle " +
                    "signals and 'wait' or 'walk' for the pedestrian signal");
            }

            intersectionID = id.ToLower();
            currentVehicleSignalState     = v;
            currentPedestrianSignalState  = p;
            previousVehicleSignalState    = v;
            previousPedestrianSignalState = p;
        }

        // L2R3
        // Full dependency injection constructor
        public TrafficController(
            string id,
            IVehicleSignalManager iVehicleSignalManager,
            IPedestrianSignalManager iPedestrianSignalManager,
            ITimeManager iTimeManager,
            IWebService iWebService,
            IEmailService iEmailService)
        {
            intersectionID = id.ToLower();
            currentVehicleSignalState     = "amber";
            currentPedestrianSignalState  = "wait";
            previousVehicleSignalState    = "amber";
            previousPedestrianSignalState = "wait";

            vehicleSignalManager    = iVehicleSignalManager;
            pedestrianSignalManager = iPedestrianSignalManager;
            timeManager             = iTimeManager;
            webService              = iWebService;
            emailService            = iEmailService;
        }

        // Getters 
        public string GetIntersectionID()              => intersectionID;
        public string GetCurrentVehicleSignalState()   => currentVehicleSignalState;
        public string GetCurrentPedestrianSignalState() => currentPedestrianSignalState;

        // L1R3
        // Updates intersectionID, converting uppercase letters to lowercase.
        public void SetIntersectionID(string id)
        {
            intersectionID = id.ToLower();
        }

        // L1R5 
        // Directly sets vehicle and pedestrian states.
        public bool SetStateDirect(string vehicleSignalState, string pedestrianSignalState)
        {
            string v = vehicleSignalState.ToLower();
            string p = pedestrianSignalState.ToLower();

            if (!Array.Exists(ValidVehicleStates, s => s == v) ||
                !Array.Exists(ValidPedestrianStates, s => s == p))
            {
                return false;
            }

            currentVehicleSignalState    = v;
            currentPedestrianSignalState = p;
            return true;
        }

        // L2R1 / L3R1 / L3R2 / L3R3
        // Attempts a validated state transition following the state machine
        public bool SetCurrentState(string vehicleSignal, string pedestrianSignal)
        {
            string v = vehicleSignal.ToLower();
            string p = pedestrianSignal.ToLower();

            // Unknown state strings -> simply return false (no fault)
            if (!Array.Exists(ValidVehicleStates, s => s == v) ||
                !Array.Exists(ValidPedestrianStates, s => s == p))
            {
                return false;
            }

            string cv = currentVehicleSignalState;
            string cp = currentPedestrianSignalState;

            // Out of service entry (L3R3)
            // Transition from any normal state to oosv/oosp.
            if (v == "oosv" && p == "oosp")
            {
                // Record current normal state for the History (H) recovery transition
                if (Array.Exists(NormalVehicleStates, s => s == cv))
                {
                    previousVehicleSignalState    = cv;
                    previousPedestrianSignalState = cp;
                }

                if (webService != null)
                {
                    // FaultDetected(bool on) : bool — confirmed by class diagram
                    webService.FaultDetected(true);
                    try
                    {
                        // LogEngineerRequired(string type) on IWebService
                        webService.LogEngineerRequired("out of service");
                    }
                    catch (Exception ex)
                    {
                        // L3R5 — logging failed; send maintenance email
                        emailService?.SendMail(
                            "transportoffice@gmail.com",
                            "failed to log out of service",
                            ex.Message);
                    }
                }

                currentVehicleSignalState    = "oosv";
                currentPedestrianSignalState = "oosp";
                return true;
            }

            // Out of service exit — History state (H)
            if (cv == "oosv" && cp == "oosp")
            {
                if (v == previousVehicleSignalState && p == previousPedestrianSignalState)
                {
                    currentVehicleSignalState    = previousVehicleSignalState;
                    currentPedestrianSignalState = previousPedestrianSignalState;
                    return true;
                }
                // Valid state names but wrong target for history -> return false, no fault
                return false;
            }

            // amber/wait -> red/walk  (L3R1)
            // 3-second phase delay, then hardware coordination.
            if (cv == "amber" && cp == "wait" && v == "red" && p == "walk")
            {
                // Delay(int time) : bool — false return aborts the transition
                if (timeManager != null && !timeManager.Delay(3))
                    return false;

                // SetAllRed(bool on) : bool — confirmed by class diagram
                if (vehicleSignalManager != null && !vehicleSignalManager.SetAllRed(true))
                    return false;

                // SetWalk(bool on) : bool replaces Walk() — confirmed by lecturer
                if (pedestrianSignalManager != null && !pedestrianSignalManager.SetWalk(true))
                    return false;

                if (pedestrianSignalManager != null && !pedestrianSignalManager.SetAudible(true))
                    return false;

                currentVehicleSignalState    = "red";
                currentPedestrianSignalState = "walk";
                return true;
            }

            // red/walk -> redamber/wait  (L3R1)
            // 60-second phase delay. Delay() return value checked.
            if (cv == "red" && cp == "walk" && v == "redamber" && p == "wait")
            {
                if (timeManager != null && !timeManager.Delay(60))
                    return false;

                currentVehicleSignalState    = "redamber";
                currentPedestrianSignalState = "wait";
                return true;
            }

            // redamber/wait -> green/wait  (L3R2)
            // 3-second phase delay, then hardware coordination.
            if (cv == "redamber" && cp == "wait" && v == "green" && p == "wait")
            {
                if (timeManager != null && !timeManager.Delay(3))
                    return false;

                if (pedestrianSignalManager != null && !pedestrianSignalManager.SetWalk(false))
                    return false;
                if (pedestrianSignalManager != null && !pedestrianSignalManager.SetWait(true))
                    return false;
                if (pedestrianSignalManager != null && !pedestrianSignalManager.SetAudible(false))
                    return false;
                if (vehicleSignalManager != null && !vehicleSignalManager.SetAllGreen(true))
                    return false;

                currentVehicleSignalState    = "green";
                currentPedestrianSignalState = "wait";
                return true;
            }

            // green/wait -> amber/wait  (L3R2)
            // 120-second phase delay. Delay() return value checked.
            if (cv == "green" && cp == "wait" && v == "amber" && p == "wait")
            {
                if (timeManager != null && !timeManager.Delay(120))
                    return false;

                currentVehicleSignalState    = "amber";
                currentPedestrianSignalState = "wait";
                return true;
            }

            // No matching arc in the state diagram — reject, no fault triggered.
            return false;
        }

        // L2R4 / L3R4
        // Queries all three manager dependencies for their status strings and concatenates them: vehicle + pedestrian + timer.
        public string GetStatusReport()
        {
            string vehicleStatus    = vehicleSignalManager?.GetStatus()    ?? string.Empty;
            string pedestrianStatus = pedestrianSignalManager?.GetStatus() ?? string.Empty;
            string timerStatus      = timeManager?.GetStatus()             ?? string.Empty;

            bool vehicleFault    = vehicleStatus.Contains("FAULT");
            bool pedestrianFault = pedestrianStatus.Contains("FAULT");
            bool timerFault      = timerStatus.Contains("FAULT");

            if (vehicleFault || pedestrianFault || timerFault)
            {
                // Build fault message — comma separated device types, trailing comma
                string faultMessage = string.Empty;
                if (vehicleFault)    faultMessage += "VehicleSignal,";
                if (pedestrianFault) faultMessage += "PedestrianSignal,";
                if (timerFault)      faultMessage += "Timer,";

                if (webService != null)
                {
                    try
                    {
                        webService.LogEngineerRequired(faultMessage);
                    }
                    catch (Exception ex)
                    {
                        // L3R5 — logging failed; alert the transport office
                        emailService?.SendMail(
                            "transportoffice@gmail.com",
                            "failed to log out of service",
                            ex.Message);
                    }
                }
            }

            return vehicleStatus + pedestrianStatus + timerStatus;
        }
    }
}
