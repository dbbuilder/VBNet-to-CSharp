using System;
using System.ComponentModel;

/// <summary>
/// Address/Phone/Email: makes this reusable across diff types of people!
/// </summary>
public class Contact : CoreModel.Value, IDataErrorInfo
{
    private string _AddressLine1;
    public string AddressLine1
    {
        get => _AddressLine1;
        set
        {
            _AddressLine1 = value;
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(AddressLine1)));
        }
    }

    private string _AddressLine2;
    public string AddressLine2
    {
        get => _AddressLine2;
        set
        {
            _AddressLine2 = value;
            IncludesAddressLine2 = value != null;
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(AddressLine2)));
        }
    }

    private string _AddressLine3;
    public string AddressLine3
    {
        get => _AddressLine3;
        set
        {
            _AddressLine3 = value;
            SetIsTextable();
        }
    }

    /// <summary>
    /// IncludeAddressLine2 provides a bindable boolean, so we can hide the address space when its not needed.
    /// </summary>
    private bool _IncludesAddressLine2;
    public bool IncludesAddressLine2
    {
        get => _IncludesAddressLine2;
        set
        {
            _IncludesAddressLine2 = value;
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(IncludesAddressLine2)));
        }
    }

    private string _City;
    public string City
    {
        get => _City;
        set
        {
            _City = value;
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(City)));
        }
    }

    private int? _StateID;
    public int? StateID
    {
        get => _StateID;
        set
        {
            _StateID = value;
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(StateID)));
        }
    }

    private string _StateName;
    public string StateName
    {
        get => _StateName;
        set
        {
            _StateName = value;
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(StateName)));
        }
    }

    private string _ZipCode;
    public string ZipCode
    {
        get => _ZipCode;
        set
        {
            _ZipCode = value;
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(ZipCode)));
        }
    }

    private double _Latitude;
    public double Latitude
    {
        get => _Latitude;
        set => _Latitude = value;
    }

    private double _Longitude;
    public double Longitude
    {
        get => _Longitude;
        set => _Longitude = value;
    }

    private string _EmailAddress;
    public string EmailAddress
    {
        get => _EmailAddress;
        set
        {
            _EmailAddress = value;
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(EmailAddress)));
        }
    }

    private string _PhoneNumber1;
    public string PhoneNumber1
    {
        get => _PhoneNumber1;
        set
        {
            _PhoneNumber1 = value;
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(PhoneNumber1)));
        }
    }

    private bool _PhoneNumber1_Textable;
    public bool PhoneNumber1_Textable
    {
        get => _PhoneNumber1_Textable;
        set => _PhoneNumber1_Textable = value;
    }

    private string _PhoneNumber2;
    public string PhoneNumber2
    {
        get => _PhoneNumber2;
        set
        {
            _PhoneNumber2 = value;
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(PhoneNumber2)));
        }
    }

    private bool _PhoneNumber2_Textable;
    public bool PhoneNumber2_Textable
    {
        get => _PhoneNumber2_Textable;
        set => _PhoneNumber2_Textable = value;
    }

    public string PhoneNumber1_Formatted => FormatPhone(_PhoneNumber1);
    public string PhoneNumber2_Formatted => FormatPhone(_PhoneNumber2);

    public string PhoneNumber1_UnFormatted => StripNonNumeric(_PhoneNumber1);
    public string PhoneNumber2_UnFormatted => StripNonNumeric(_PhoneNumber2);

    public string PhoneNumber1_Obscured => ObscurePhone(_PhoneNumber1);
    public string PhoneNumber2_Obscured => ObscurePhone(_PhoneNumber2);

    public string Email_Obscured => ObscureEmail(_EmailAddress);

    public string StripNonNumeric(string inString)
    {
        if (inString == null) return "";
        inString = inString.Replace("(", "");
        inString = inString.Replace(")", "");
        inString = inString.Replace(".", "");
        inString = inString.Replace("-", "");
        inString = inString.Replace(" ", "");
        return inString;
    }

    private string FormatPhone(string inString)
    {
        inString = StripNonNumeric(inString);
        return inString.Length switch
        {
            4 => inString,
            7 => inString.Substring(0, 3) + "-" + inString.Substring(inString.Length - 4),
            10 => inString.Substring(0, 3) + "-" + inString.Substring(3, 3) + "-" + inString.Substring(inString.Length - 4),
            _ => ""
        };
    }

    private string ObscurePhone(string instring)
    {
        instring = StripNonNumeric(instring);
        return instring.Length switch
        {
            4 => instring,
            7 => "***-" + instring.Substring(instring.Length - 4),
            10 => "***-***-" + instring.Substring(instring.Length - 4),
            _ => ""
        };
    }

    private string ObscureEmail(string inString)
    {
        string newString = "";
        inString = inString?.Trim() ?? "";
        if (inString == "")
        {
            return inString;
        }

        int atIndex = inString.IndexOf("@");
        if (atIndex <= 0)
        {
            return inString;
        }

        int lengthBeforeAt = atIndex - 1;
        string first = inString.Substring(0, 1);
        newString = first + new string('*', lengthBeforeAt - 1) + inString.Substring(atIndex);

        return newString;
    }

    public bool Phone1IsValid() => FormatPhone(PhoneNumber1) != "";
    public bool Phone2IsValid() => FormatPhone(PhoneNumber2) != "";
    public bool EmailIsValid() => !string.IsNullOrEmpty(EmailAddress) && EmailAddress.Contains("@") && EmailAddress.Contains(".");

    #region Constructor
    public Contact() : this(null, null)
    {
    }

    public Contact(string address1, string address2, string cityName, int stateID, string zip)
        : this(address1, address2, cityName, stateID, zip, null, null, null)
    {
    }

    public Contact(string phone1, string phone2)
        : this(null, null, null, default, null, null, phone1, phone2)
    {
    }

    public Contact(string address1, string address2, string cityName, int state, string zip, string email, string phone1, string phone2)
    {
        AddressLine1 = address1;
        AddressLine2 = address2;
        City = cityName;
        StateID = state == default ? (int?)null : state;
        ZipCode = zip;
        EmailAddress = email;
        PhoneNumber1 = phone1;
        PhoneNumber2 = phone2;
    }
    #endregion

    public string Error => null;

    public string this[string columnName]
    {
        get
        {
            if (columnName == "EmailAddress")
            {
                if (!EmailIsValid())
                {
                    return "Invalid Email";
                }
            }
            return "";
        }
    }

    private void SetIsTextable()
    {
        if (AddressLine3 == null) return;

        if (AddressLine3.Length > 0 && AddressLine3[0] == 'Y')
        {
            PhoneNumber1_Textable = true;
        }

        if (AddressLine3.Length == 2 && AddressLine3[AddressLine3.Length - 1] == 'Y')
        {
            PhoneNumber2_Textable = true;
        }
    }
}