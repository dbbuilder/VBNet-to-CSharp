using System;
using System.Collections.Generic;
using System.ComponentModel;

// Value: represents generic list of id's and names, allows for checking of isDefault!
public class Value : INotifyPropertyChanged, ICloneable, IComparer<Value>
{
    private int _ID;
    public int ID
    {
        get => _ID;
        set
        {
            _ID = value;
            OnPropertyChanged(new PropertyChangedEventArgs("ID"));
        }
    }

    private string _Name;
    public string Name
    {
        get => _Name;
        set
        {
            _Name = value;
            OnPropertyChanged(new PropertyChangedEventArgs("Name"));
        }
    }

    private bool? _IsDefault;
    public bool? IsDefault
    {
        get => _IsDefault;
        set
        {
            _IsDefault = value;
            OnPropertyChanged(new PropertyChangedEventArgs("IsDefault"));
        }
    }

    private bool? _IsActive;
    public bool? IsActive
    {
        get => _IsActive;
        set
        {
            _IsActive = value;
            OnPropertyChanged(new PropertyChangedEventArgs("IsActive"));
        }
    }

    // something we can bind to if we need to add a flag/alert/etc!
    private string _AlertText;
    public string AlertText
    {
        get => _AlertText;
        set => _AlertText = value;
    }

    // to use for client-side filtering
    private string _Type;
    public string Type
    {
        get => _Type;
        set => _Type = value;
    }

    #region "Constructor"
    public Value() : this(null, null)
    {
    }

    public Value(int valueID, string valueName) : this(valueID, valueName, false)
    {
    }

    public Value(int valueID, string valueName, bool defaultValue) : this(valueID, valueName, defaultValue, true)
    {
        // values created without isactive specified are assumed active
    }

    public Value(int valueID, string valueName, bool defaultValue, bool active)
    {
        ID = valueID;
        Name = valueName;
        IsDefault = defaultValue;
        IsActive = active;
    }
    #endregion

    #region "ChangeNotification"
    public event PropertyChangedEventHandler PropertyChanged;

    public void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (e != null)
        {
            PropertyChanged?.Invoke(this, e);
        }
    }
    #endregion

    #region "Compare"
    public override bool Equals(object obj)
    {
        if (obj is Value value)
        {
            return Compare(this, value) == 0;
        }
        return false;
    }

    public int Compare(Value x, Value y)
    {
        // if x is bigger or there is no y val... return x is bigger
        if (x.ID > y.ID || y == null)
        {
            return 1;
            // if y is bigger or there is no x...return y is bigger
        }
        else if (x.ID < y.ID || x == null)
        {
            return -1;
        }
        else
        {
            return 0;
        }
    }

    public override int GetHashCode() => ID.GetHashCode();
    #endregion

    #region "Cloning"
    // default implementation is memberwise
    // any objects with reference properties must override this to do a real deep copy
    public virtual object Clone() => MemberwiseClone();
    #endregion

    public static string RemoveAppendedParenthetical(string inName)
    {
        int index = inName?.IndexOf("(") ?? -1;
        if (index > 0)
        {
            inName = inName.Substring(0, index).Trim();
        }
        return inName;
    }
}

// placeholder
public class NullValue : Value
{
    public NullValue() : base(0, null)
    {
    }
}

// ValueList: list of values, w/ ability to get default
public class ValueList : List<Value>, INotifyPropertyChanged
{
    public void Add(int valueID, string valueName, bool def)
    {
        Add(new Value(valueID, valueName, def));
    }

    public void Add(int valueID, string valueName)
    {
        Add(new Value(valueID, valueName, false));
    }

    public void Insert(int index, int valueID, string valueName)
    {
        Insert(index, new Value(valueID, valueName));
    }

    // get the first one
    public Value First()
    {
        return Count > 0 ? base[0] : null;
    }

    // get one by id
    public new Value Item(int? valueID)
    {
        if (!valueID.HasValue)
            throw new ArgumentException("valueID cannot be null");

        var rValue = new Value();
        foreach (Value v in this)
        {
            if (v.ID == valueID)
            {
                rValue = v;
                break;
            }
        }
        return rValue;
    }

    // get one by name
    public new Value Item(string valueName)
    {
        var rValue = new Value();
        foreach (Value v in this)
        {
            if (v.Name == valueName)
            {
                rValue = v;
                break;
            }
        }
        return rValue;
    }

    // get me the default!
    public Value GetDefault()
    {
        var rValue = new Value();
        foreach (Value v in this)
        {
            if (v.IsDefault == true)
            {
                rValue = v;
                break;
            }
        }
        // if no default, select the first
        if (string.IsNullOrEmpty(rValue.Name))
        {
            if (Count > 0)
            {
                rValue = First();
            }
        }
        return rValue;
    }

    // sorts out the isactive and returns them
    public ValueList GetActiveValues()
    {
        var list = new ValueList();
        foreach (Value v in this)
        {
            if (v.IsActive == true)
            {
                list.Add(v);
            }
        }
        return list;
    }

    // TranslateIDtoName uses this list, and performs checks to do a good translate
    public string TranslateKeyToName(int IDField)
    {
        string NameField = "";
        // Only translate if we have a list and a value
        if (Count > 0)
        {
            NameField = Item(IDField)?.Name ?? "";
        }
        return NameField;
    }

    #region "ChangeNotification"
    public event PropertyChangedEventHandler PropertyChanged;

    public void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (e != null)
        {
            PropertyChanged?.Invoke(this, e);
        }
    }
    #endregion
}

// Item in a check list - a value + a boolean
public class CheckedValue : Value
{
    private bool _IsChecked;
    public bool IsChecked
    {
        get => _IsChecked;
        set
        {
            _IsChecked = value;
            OnPropertyChanged(new PropertyChangedEventArgs("IsChecked"));
        }
    }

    #region "Constructor"
    // map to the base class constructor
    public CheckedValue() : base()
    {
    }

    public CheckedValue(int valueID, string valueName) : base(valueID, valueName, false)
    {
    }

    public CheckedValue(int valueID, string valueName, bool defaultValue) : base(valueID, valueName, defaultValue)
    {
    }
    #endregion
}

public class CheckedValueList : List<CheckedValue>
{
    public CheckedValueList()
    {
    }

    // take a valuelist and change it to a checked one
    public CheckedValueList(ValueList vList)
    {
        foreach (Value v in vList)
        {
            var c = new CheckedValue((int)v.ID, v.Name);
            Add(c);
        }
    }

    public void Add(int valueID, string valueName, bool def)
    {
        var c = new CheckedValue(valueID, valueName, def);
        Add(c);
    }

    public void Add(int valueID, string valueName)
    {
        var c = new CheckedValue(valueID, valueName, false);
        Add(c);
    }

    public void Insert(int index, int valueID, string valueName)
    {
        var c = new CheckedValue(valueID, valueName);
        Insert(index, c);
    }

    // get text of selected
    public override string ToString()
    {
        string outString = "";
        foreach (CheckedValue c in this)
        {
            if (c.IsChecked)
            {
                if (outString == "")
                {
                    outString = c.Name;
                }
                else
                {
                    outString = outString + ", " + c.Name;
                }
            }
        }
        return outString;
    }

    // get one by id
    public new CheckedValue Item(int valueID)
    {
        var rValue = new CheckedValue();
        foreach (CheckedValue v in this)
        {
            if (v.ID == valueID)
            {
                rValue = v;
                break;
            }
        }
        return rValue;
    }

    // get one by name
    public new CheckedValue Item(string valueName)
    {
        var rValue = new CheckedValue();
        foreach (CheckedValue v in this)
        {
            if (v.Name == valueName)
            {
                rValue = v;
                break;
            }
        }
        return rValue;
    }

    // get me the default!
    public CheckedValue GetDefault()
    {
        var rValue = new CheckedValue();
        foreach (CheckedValue v in this)
        {
            if (v.IsDefault == true)
            {
                rValue = v;
                break;
            }
        }
        // if no default, select the first
        if (string.IsNullOrEmpty(rValue.Name))
        {
            if (Count > 0)
            {
                rValue = this[0];
            }
        }
        return rValue;
    }
}

// Named value: generic holder for parameters to be turned into real Sql parameters, etc
public class NamedValue
{
    public string Name { get; set; }
    public object Value { get; set; }

    public NamedValue()
    {
    }

    public NamedValue(string paramName, object paramValue)
    {
        Name = paramName;
        Value = paramValue;
    }
}