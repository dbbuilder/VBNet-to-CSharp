using System;
using System.Collections.Generic;

// The application object is passed to new objects to allow for sharing of global information
public class AppState
{
    public StorageSettings LoginServer { get; set; }
    public Location Location { get; set; }
    public User User { get; set; }
    public Terminal Terminal { get; set; }
    public UserSettings Settings { get; set; }
    public Branding Branding { get; set; }

    public AppState()
    {
    }
}