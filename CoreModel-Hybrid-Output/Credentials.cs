using System;

// the settings needed for a sql connection
public class StorageSettings
{
    private const int DefaultTimeout = 30;

    public string Server { get; set; }
    public string DataBase { get; set; }
    public string UserName { get; set; }
    public string Password { get; set; }
    public int TimeOut { get; set; }
    public int ReferenceID { get; set; }
    public bool SecurePassword { get; set; } = false;

    #region Constructor
    public StorageSettings() : this("", "", "", "", DefaultTimeout)
    {
    }

    public StorageSettings(string svr, string db, string user, string pwd) 
        : this(svr, db, user, pwd, DefaultTimeout)
    {
    }

    public StorageSettings(string svr, string db, string user, string pwd, int sqlTimeout)
    {
        Server = svr;
        DataBase = db;
        UserName = user;
        Password = pwd;
        TimeOut = sqlTimeout;
    }
    #endregion

    public override string ToString() => $"S:{Server} D:{DataBase} U:{UserName} P:{Password}";
}

public class EmailSettings : Value
{
    public string Port { get; set; }
    public string Server { get; set; }
    public string UserName { get; set; }
    public string Password { get; set; }
    public bool UseSSL { get; set; }

    public EmailSettings() : this(null, null, null, null)
    {
    }

    public EmailSettings(string ePort, string eServer, string eUserName, string ePassword) : base()
    {
        Port = ePort;
        Server = eServer;
        UserName = eUserName;
        Password = ePassword;
    }

    public EmailSettings(string ePort, string eServer, string eUserName, string ePassword, bool eUseSSL) : base()
    {
        Port = ePort;
        Server = eServer;
        UserName = eUserName;
        Password = ePassword;
        UseSSL = eUseSSL;
    }
}