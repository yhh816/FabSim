namespace FabSim.Link;

// Every SECS/GEM number and code this project uses, kept in one file so it
// can be checked and corrected in one place.
//   VERIFY  = from general knowledge of SEMI E5/E30, NOT yet checked
//             against the standard's text. Check these before trusting them.
//   PROJECT = this project's own choice or placeholder, not a SEMI value.
public static class GemConstants
{
    // PROJECT: identity the equipment reports in S1F2 and S1F14.
    public const string ModelName = "FABSIM";
    public const string SoftwareRevision = "1.0.0";

    // VERIFY: acknowledge codes. In each of these, 0 means "accepted".
    public const byte CommAckAccepted = 0;          // COMMACK in S1F14
    public const byte OnlineAckAccepted = 0;        // ONLACK in S1F18
    public const byte OnlineAckNotAllowed = 1;      // ONLACK in S1F18
    public const byte OnlineAckAlreadyOnline = 2;   // ONLACK in S1F18
    public const byte AlarmAckAccepted = 0;         // ACKC5 in S5F2
    public const byte EventAckAccepted = 0;         // ACKC6 in S6F12

    // VERIFY: HCACK values in S2F42 (reply to a remote command).
    public const byte HostCommandOk = 0;
    public const byte HostCommandInvalid = 1;
    public const byte HostCommandCannotPerformNow = 2;
    public const byte HostCommandParameterError = 3;

    // VERIFY: ALCD in S5F1. Bit 8 (0x80) set means the alarm is now set;
    // clear means it was cleared. Bits 1-7 are an alarm category, which
    // this project does not use and leaves at 0.
    public const byte AlarmSetBit = 0x80;

    // PROJECT: remote command names (RCMD) and their parameter names (CPNAME)
    // for S2F41. Real tools define their own; RAISE_TEST_ALARM is only a
    // simulation hook, because a real host cannot make a tool raise an alarm.
    public const string CommandStart = "START";
    public const string CommandAbort = "ABORT";
    public const string CommandClearAlarm = "CLEAR_ALARM";
    public const string CommandRaiseTestAlarm = "RAISE_TEST_ALARM";
    public const string ParameterLotId = "LOTID";
    public const string ParameterRecipe = "RECIPE";

    // PROJECT: collection event ids (CEID) for S6F11 and the one report
    // (RPTID) each event carries. Real GEM hosts define reports and link
    // them to events with S2F33/S2F35/S2F37; here they are fixed.
    public const uint EventStateChanged = 1001;       // report: [STATE]
    public const uint EventProcessCompleted = 1002;   // report: [LOTID]
    public const uint EventProcessStarted = 1003;     // report: [LOTID, RECIPE, PROCESS_TIME_MS]
    public const uint EventProcessAborted = 1004;     // report: [LOTID]
    public const uint ReportIdOffset = 1000;          // RPTID = CEID + 1000

    // PROJECT: status variable ids (SVID) for S1F3/S1F4 and S1F11/S1F12.
    // Each process parameter gets SVID = FirstParameterSvid + its index.
    public const uint SvidState = 1;
    public const uint SvidLotId = 2;
    public const uint SvidRecipe = 3;
    public const uint SvidProcessElapsedMs = 4;
    public const uint SvidProcessDurationMs = 5;
    public const uint SvidAlarmId = 6;
    public const uint SvidAlarmText = 7;
    public const uint FirstParameterSvid = 101;

    // PROJECT: alarm raised by the RAISE_TEST_ALARM command.
    public const int TestAlarmId = 9001;
    public const string TestAlarmText = "Test alarm raised by host command.";
}
