using System;

public abstract class Request
{
    // Request: abstract base class for all requests between Presenter-Service, Service-Broker

    public Request()
    {
    }
}

public class Response
{
    // Response: abstract base class for all Responses Service-Presenter, Broker-Service
    public bool Successful { get; set; }
    public bool RecordsWereReturned { get; set; }
    public Exception RequestException { get; set; }

    // default to successful with records
    public Response() : this(true)
    {
    }

    public Response(bool responseSuccess) : this(responseSuccess, true)
    {
    }

    public Response(bool responseSuccess, bool records) : this(responseSuccess, records, null)
    {
    }

    public Response(bool responseSuccess, bool records, Exception reqException)
    {
        Successful = responseSuccess;
        RecordsWereReturned = records;
        RequestException = reqException;
    }
}

public class StringResponse : Response
{
    public string StringResponse { get; set; }

    public StringResponse() : this(null)
    {
    }

    public StringResponse(string str) : base()
    {
        StringResponse = str;
    }
}

public class ValueResponse : Response
{
    public Value Value;

    public ValueResponse() : this(null)
    {
    }

    public ValueResponse(Value v) : base()
    {
        Value = v;
    }
}

public class ValueListResponse : Response
{
    public ValueList ValueList { get; set; }

    public ValueListResponse() : this(null)
    {
    }

    public ValueListResponse(ValueList vList) : base()
    {
        ValueList = vList;
    }
}

public class CheckedValueListResponse : Response
{
    public CheckedValueList CheckedValueList { get; set; }

    public CheckedValueListResponse() : this(null)
    {
    }

    public CheckedValueListResponse(CheckedValueList vList) : base()
    {
        CheckedValueList = vList;
    }
}

// generic response that returns a 2 dim obj array
public class ObjectArrayResponse : Response
{
    public object[,] ObjectArray;
    public string Headers;

    public ObjectArrayResponse() : this(null)
    {
    }

    public ObjectArrayResponse(object[,] objArray) : this(objArray, null)
    {
    }

    public ObjectArrayResponse(object[,] objArray, string headers) : base()
    {
        ObjectArray = objArray;
        Headers = headers;
    }
}

// generic response that returns an id
public class IntegerResponse : Response
{
    public int ResponseInteger { get; set; }

    public IntegerResponse() : this(0)
    {
    }

    public IntegerResponse(int id) : base()
    {
        ResponseInteger = id;
    }
}

public class LongResponse : Response
{
    public long ResponseInteger { get; set; }

    public LongResponse() : this(0)
    {
    }

    public LongResponse(long id) : base()
    {
        ResponseInteger = id;
    }
}