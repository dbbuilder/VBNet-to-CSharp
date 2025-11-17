using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.VisualBasic;

public partial class User : Value
{
    public User()
    {
    }

    public User(int vID, string vName)
    {
        ID = vID;
        Name = vName;
    }
}

public partial class Location : Value
{
    public Location(int vID, string vName)
    {
        ID = vID;
        Name = vName;
    }

    public Location(string vName)
    {
        Name = vName;
    }
}

public partial class LocationResponse : Response
{
    public Location location;

    public LocationResponse()
    {
    }

    public LocationResponse(Location loc) : base()
    {
        location = loc;
    }
}

public partial class Terminal : User
{
    public Terminal()
    {
    }

    public Terminal(string vName)
    {
        Name = vName;
    }
}