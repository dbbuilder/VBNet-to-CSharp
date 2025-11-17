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
using Microsoft.VisualBasic; using static Microsoft.VisualBasic.Strings;
using static Microsoft.VisualBasic.Information;
using static Microsoft.VisualBasic.Interaction;
// Install-Package Microsoft.VisualBasic

public partial class Localization
{
    public global::System.String ReplaceText(global::System.String uiText, global::System.String inText)
    {
        try
        {
            global::System.String[] uitextList = Split(uiText, ";");
            global::System.String[] uitextItem;
            foreach (global::System.String u in uitextList)
            {
                uitextItem = Split(u, ":");
                if ((uitextItem[0] ?? "") == (inText ?? ""))
                {
                    return uitextItem[1];
                }
            }
        }
        catch (Exception ex)
        {
            return inText; // we got this far, nothing to replace
        }

        return inText; // we got this far, nothing to replace
    }
}