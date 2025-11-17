using System;
using System.Collections.Generic;
using Microsoft.VisualBasic;
using static Microsoft.VisualBasic.Strings;
using static Microsoft.VisualBasic.Information;

public class UserSettings
{
    public Dictionary<string, string> Settings { get; set; }
    private StorageSettings sSettings { get; set; }

    public UserSettings()
    {
        Settings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    public UserSettings(Dictionary<string, string> inSettings)
    {
        Settings = inSettings;
    }

    // parse from string
    public UserSettings(string inString)
    {
        Settings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        int equalsIndex;
        string setting;
        string value;

        try
        {
            if (!string.IsNullOrEmpty(inString))
            {
                string[] var = inString.Split(new[] { "\r\n" }, StringSplitOptions.None);
                var = TrimForParse(var);
                
                for (int i = 0; i < var.Length; i++)
                {
                    try
                    {
                        equalsIndex = InStr(var[i], "=");
                        if (equalsIndex == 0)
                        {
                            setting = var[i];
                            value = "";
                        }
                        else
                        {
                            setting = Left(var[i], equalsIndex - 1);
                            value = Mid(var[i], equalsIndex + 1);
                        }

                        // add to collection
                        if (!Settings.ContainsKey(setting))
                        {
                            Settings.Add(setting, value);
                        }
                    }
                    catch (Exception)
                    {
                        // Silently ignore parsing errors for individual lines
                    }
                }
            }
        }
        catch (Exception)
        {
            // Silently ignore overall parsing errors
        }
    }

    public void AddSetting(string key, string value)
    {
        Settings.Add(key, value);
    }

    public string GetSetting(string name)
    {
        string rSetting = "";

        if (Settings != null)
        {
            try
            {
                rSetting = Settings[name];
            }
            catch (KeyNotFoundException)
            {
                // ok...just don't return anything
            }
        }
        return rSetting;
    }

    public static bool SettingIsTrue(string settingValue)
    {
        return LCase(settingValue) == "true";
    }

    // helper function for trimming
    public static string[] TrimForParse(string[] inArray)
    {
        for (int i = 0; i < inArray.Length; i++)
        {
            inArray[i] = Trim(inArray[i]);
        }
        return inArray;
    }

    public StorageSettings StorageSettings()
    {
        if (sSettings == null)
        {
            sSettings = new StorageSettings(
                GetSetting("DefaultServerName"),
                GetSetting("DataBaseName_GVDB"),
                GetSetting("UserName"),
                GetSetting("Password")
            );
            sSettings.SecurePassword = GetSetting("SecurePasswords") == "True";
        }

        return sSettings;
    }
}