using System;
using System.Diagnostics;
using System.Runtime.Serialization;

[Serializable]
public class LogException : Exception, ISerializable
{
    // LogException: Exception with the details we need for our log

    public DateTime ErrorDateTime { get; set; }
    public string ModuleName { get; set; }
    public string FunctionName { get; set; }
    public int Section { get; set; }
    public string ErrorSource { get; set; }
    public int LoggedBy { get; set; }
    public int ErrorNumber { get; set; }
    public bool IsError { get; set; }
    public int LogTraceID { get; set; }

    #region Constructors

    /// <summary>
    /// Main constructor - takes the raw exception and pulls the stack trace info that we need
    /// </summary>
    public LogException(Exception e) : this(e.Message)
    {
        // use the last frame in the stack trace to get the mod, function and section
        var st = new StackTrace(e, true);
        StackFrame frame = st.GetFrame(st.FrameCount - 1);
        ModuleName = frame.GetFileName();
        FunctionName = frame.GetMethod().Name;
        Section = frame.GetFileLineNumber();
    }

    /// <summary>
    /// Smart constructor that takes the raw exception, but uses custom message
    /// </summary>
    public LogException(Exception e, string msg) : this(msg)
    {
        // use the last frame in the stack trace to get the mod, function and section
        var st = new StackTrace(e, true);
        StackFrame frame = st.GetFrame(st.FrameCount - 1);
        ModuleName = frame.GetFileName();
        FunctionName = frame.GetMethod().Name;
        Section = frame.GetFileLineNumber();
    }

    /// <summary>
    /// Bare bones message constructor
    /// </summary>
    public LogException(string message)
        : this(message, DateTime.Now, "", "", 0, "Handled", 0, 0, true, 0)
    {
        // default of handled. If we are using this, the UI is producing the log entry
    }

    /// <summary>
    /// Verbose everything constructor
    /// </summary>
    public LogException(string message, DateTime eDateTime, string modName, string funcName, int lineNumber,
                        string eSource, int eLoggedBy, int eNumber, bool isE, int traceID)
        : base(message)
    {
        ErrorDateTime = eDateTime;
        ModuleName = modName;
        FunctionName = funcName;
        Section = lineNumber;
        ErrorSource = eSource;
        LoggedBy = eLoggedBy;
        ErrorNumber = eNumber;
        IsError = isE;
        LogTraceID = traceID;
    }

    #endregion

    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
    }
}