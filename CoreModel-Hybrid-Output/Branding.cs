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
using static Microsoft.VisualBasic.Strings;
using static Microsoft.VisualBasic.Information;
using static Microsoft.VisualBasic.Interaction;

public partial class Branding : Value
{
    public ValueList ColorList { get; set; }

    public Branding()
    {
    }

    public Branding(ValueList cList)
    {
        ColorList = cList;
    }
}

public partial class UIColor : Value
{
    public int R { get; set; }
    public int G { get; set; }
    public int B { get; set; }
    public string Hex { get; set; }

    public UIColor()
    {
    }

    public UIColor(string cName, int cR, int cG, int cB)
    {
        R = cR;
        G = cG;
        B = cB;
        Name = cName;
        Hex = RGB(R, G, B);
    }

    public UIColor(string vHex)
    {
    }
}